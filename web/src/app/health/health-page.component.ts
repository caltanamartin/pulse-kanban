import { Component, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { startWith, Subject, switchMap, tap } from 'rxjs';
import { HealthService, MAX_ATTEMPTS } from './health.service';
import { SignalRProbe, SignalRTransport } from './signalr-probe.service';

@Component({
  selector: 'app-health-page',
  imports: [MatButtonModule, MatCardModule, MatProgressSpinnerModule],
  templateUrl: './health-page.component.html',
})
export class HealthPageComponent {
  private readonly health = inject(HealthService);
  private readonly signalR = inject(SignalRProbe);
  private readonly retries = new Subject<void>();

  protected readonly maxAttempts = MAX_ATTEMPTS;
  /** `undefined` until the probe finishes. */
  protected readonly transport = signal<SignalRTransport | undefined>(undefined);
  protected readonly backend = toSignal(
    this.retries.pipe(
      startWith(undefined),
      switchMap(() => this.health.watch()),
      // SignalR is only worth probing once the backend answers.
      tap((state) => {
        if (state.kind === 'up') {
          void this.signalR
            .probe()
            .catch((): SignalRTransport => 'none')
            .then((transport) => this.transport.set(transport));
        }
      }),
    ),
  );

  protected retry(): void {
    this.transport.set(undefined);
    this.retries.next();
  }
}
