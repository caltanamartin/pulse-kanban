import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Subject } from 'rxjs';
import { HealthPageComponent } from './health-page.component';
import { BackendState, HealthResponse, HealthService } from './health.service';
import { SignalRProbe, SignalRTransport } from './signalr-probe.service';

const healthy: HealthResponse = { status: 'Healthy', checks: { database: 'Healthy' } };
const unhealthy: HealthResponse = { status: 'Unhealthy', checks: { database: 'Unhealthy' } };

describe('HealthPageComponent', () => {
  let watches: Subject<BackendState>[];
  let probe: ReturnType<typeof vi.fn<() => Promise<SignalRTransport>>>;
  let fixture: ComponentFixture<HealthPageComponent>;

  beforeEach(async () => {
    watches = [];
    probe = vi.fn<() => Promise<SignalRTransport>>().mockResolvedValue('WebSockets');
    TestBed.configureTestingModule({
      providers: [
        {
          provide: HealthService,
          useValue: {
            watch: () => {
              const watch = new Subject<BackendState>();
              watches.push(watch);
              return watch;
            },
          },
        },
        { provide: SignalRProbe, useValue: { probe: () => probe() } },
      ],
    });
    fixture = TestBed.createComponent(HealthPageComponent);
    await fixture.whenStable();
  });

  async function emit(state: BackendState) {
    watches.at(-1)!.next(state);
    await fixture.whenStable();
    // Let the probe promise settle and render its result.
    await new Promise((resolve) => setTimeout(resolve));
    await fixture.whenStable();
  }

  const element = (selector: string) =>
    (fixture.nativeElement as HTMLElement).querySelector<HTMLElement>(selector);
  // Joins the section's blocks, so the result does not depend on whitespace between template nodes.
  const row = (name: 'backend' | 'database' | 'signalr') =>
    Array.from(element(`[data-testid="${name}"]`)!.children)
      .map((child) => child.textContent!.replace(/\s+/g, ' ').trim())
      .filter(Boolean)
      .join(' ');

  it('shows waking message with attempt number', async () => {
    await emit({ kind: 'waking', attempt: 3 });

    expect(row('backend')).toContain('Despertando… (intento 3 de 12)');
    expect(element('mat-spinner')).not.toBeNull();
    expect(row('database')).toBe('Base —');
    expect(row('signalr')).toBe('SignalR —');
    expect(probe).not.toHaveBeenCalled();
  });

  // Material's list item meta slot clips the spinner and distorts buttons.
  it('keeps the spinner and the retry button out of Material list items', async () => {
    await emit({ kind: 'waking', attempt: 1 });
    expect(element('mat-spinner')!.closest('mat-list-item')).toBeNull();

    await emit({ kind: 'down' });
    expect(element('button')!.closest('mat-list-item')).toBeNull();
  });

  it('shows backend OK and database Error when health is Unhealthy', async () => {
    await emit({ kind: 'up', health: unhealthy });

    expect(row('backend')).toBe('Backend OK');
    expect(row('database')).toBe('Base Error');
  });

  it('shows Sin conexión for SignalR when probe returns none and keeps backend row', async () => {
    probe.mockResolvedValue('none');

    await emit({ kind: 'up', health: healthy });

    expect(row('signalr')).toBe('SignalR Sin conexión');
    expect(row('backend')).toBe('Backend OK');
    expect(row('database')).toBe('Base OK');
  });

  it('shows the transport name returned by the probe', async () => {
    probe.mockResolvedValue('ServerSentEvents');

    await emit({ kind: 'up', health: healthy });

    expect(row('signalr')).toBe('SignalR ServerSentEvents');
  });

  it('Reintentar restarts the watch after down', async () => {
    await emit({ kind: 'down' });
    expect(row('backend')).toContain('Caído');

    element('button')!.click();
    await emit({ kind: 'waking', attempt: 1 });

    expect(watches).toHaveLength(2);
    expect(row('backend')).toContain('Despertando… (intento 1 de 12)');
    expect(element('button')).toBeNull();
  });
});
