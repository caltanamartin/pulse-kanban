import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import { firstValueFrom, timeout } from 'rxjs';
import { MAX_ATTEMPTS, REQUEST_TIMEOUT_MS, RETRY_DELAY_MS } from '../health/health.service';
import { CurrentUser } from './current-user';

export type SessionState =
  | { kind: 'loading'; attempt: number }
  | { kind: 'signed-in'; user: CurrentUser }
  | { kind: 'signed-out' }
  | { kind: 'unreachable' };

// What the proxy answers while the backend wakes up. 200 covers a proxy's own placeholder page.
const WAKING_STATUSES = [0, 200, 502, 503, 504];

@Injectable({ providedIn: 'root' })
export class SessionService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly current = signal<SessionState>({ kind: 'loading', attempt: 1 });
  private pending: Promise<SessionState> | undefined;

  readonly state = this.current.asReadonly();

  /** Asks the server who is signed in. Answers from memory once it knows. */
  load(): Promise<SessionState> {
    const state = this.current();
    if (state.kind !== 'loading') {
      return Promise.resolve(state);
    }
    this.pending ??= this.fetch().finally(() => (this.pending = undefined));
    return this.pending;
  }

  /** Asks again, forgetting the previous answer. */
  retry(): Promise<SessionState> {
    if (!this.pending) {
      this.current.set({ kind: 'loading', attempt: 1 });
    }
    return this.load();
  }

  async logout(): Promise<void> {
    await firstValueFrom(this.http.post('/api/auth/logout', null));
    this.markSignedOut();
    await this.router.navigateByUrl('/login');
  }

  markSignedOut(): void {
    this.current.set({ kind: 'signed-out' });
  }

  private async fetch(): Promise<SessionState> {
    for (let attempt = 1; ; attempt++) {
      this.current.set({ kind: 'loading', attempt });
      try {
        const body = await firstValueFrom(
          this.http.get<unknown>('/api/me').pipe(timeout(REQUEST_TIMEOUT_MS)),
        );
        if (isCurrentUser(body)) {
          return this.settle({ kind: 'signed-in', user: body });
        }
      } catch (error) {
        if (error instanceof HttpErrorResponse) {
          if (error.status === 401) {
            return this.settle({ kind: 'signed-out' });
          }
          // Any other answer means the server is up and broken: waiting will not help.
          if (!WAKING_STATUSES.includes(error.status)) {
            return this.settle({ kind: 'unreachable' });
          }
        }
      }
      if (attempt >= MAX_ATTEMPTS) {
        return this.settle({ kind: 'unreachable' });
      }
      await new Promise((resolve) => setTimeout(resolve, RETRY_DELAY_MS));
    }
  }

  private settle(state: SessionState): SessionState {
    this.current.set(state);
    return state;
  }
}

function isCurrentUser(body: unknown): body is CurrentUser {
  const candidate = body as Partial<CurrentUser> | null;
  return typeof candidate?.id === 'string' && typeof candidate.login === 'string';
}
