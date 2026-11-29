import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { catchError, map, Observable, of, startWith, switchMap, timeout, timer } from 'rxjs';

export type HealthStatus = 'Healthy' | 'Degraded' | 'Unhealthy';

export type HealthResponse = { status: HealthStatus; checks: { database: HealthStatus } };

export type BackendState =
  { kind: 'waking'; attempt: number } | { kind: 'up'; health: HealthResponse } | { kind: 'down' };

export const MAX_ATTEMPTS = 12;
export const RETRY_DELAY_MS = 5000;
/** A request that hangs counts as a failed attempt instead of blocking the retries. */
export const REQUEST_TIMEOUT_MS = 10_000;

@Injectable({ providedIn: 'root' })
export class HealthService {
  private readonly http = inject(HttpClient);

  /** Polls `/health` until the backend answers, giving up after `MAX_ATTEMPTS`. */
  watch(): Observable<BackendState> {
    return this.attempt(1);
  }

  private attempt(attempt: number): Observable<BackendState> {
    return this.http.get<unknown>('/health').pipe(
      timeout(REQUEST_TIMEOUT_MS),
      map((body): BackendState => {
        // A proxy can answer 200 with something that is not the backend.
        if (!isHealthResponse(body)) {
          throw new Error('Unexpected health payload');
        }
        return { kind: 'up', health: body };
      }),
      catchError((error: unknown) => {
        // The backend answers 503 with the health payload when a dependency is down.
        if (
          error instanceof HttpErrorResponse &&
          error.status === 503 &&
          isHealthResponse(error.error)
        ) {
          return of<BackendState>({ kind: 'up', health: error.error });
        }
        if (attempt >= MAX_ATTEMPTS) {
          return of<BackendState>({ kind: 'down' });
        }
        return timer(RETRY_DELAY_MS).pipe(switchMap(() => this.attempt(attempt + 1)));
      }),
      startWith<BackendState>({ kind: 'waking', attempt }),
    );
  }
}

function isHealthResponse(body: unknown): body is HealthResponse {
  const candidate = body as Partial<HealthResponse> | null;
  return typeof candidate?.status === 'string' && typeof candidate.checks?.database === 'string';
}
