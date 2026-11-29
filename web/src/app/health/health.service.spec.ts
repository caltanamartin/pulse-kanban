import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { BackendState, HealthResponse, HealthService } from './health.service';

const healthy: HealthResponse = { status: 'Healthy', checks: { database: 'Healthy' } };
const unhealthy: HealthResponse = { status: 'Unhealthy', checks: { database: 'Unhealthy' } };

describe('HealthService', () => {
  let http: HttpTestingController;
  let states: BackendState[];

  beforeEach(() => {
    vi.useFakeTimers();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    states = [];
    TestBed.inject(HealthService)
      .watch()
      .subscribe((state) => states.push(state));
  });

  afterEach(() => {
    http.verify();
    vi.useRealTimers();
  });

  const failWithNetworkError = () => http.expectOne('/health').error(new ProgressEvent('error'));

  it('emits up with healthy database on 200', () => {
    http.expectOne('/health').flush(healthy);

    expect(states).toEqual([
      { kind: 'waking', attempt: 1 },
      { kind: 'up', health: healthy },
    ]);
  });

  it('emits up with unhealthy database on 503 with JSON body', () => {
    http.expectOne('/health').flush(unhealthy, { status: 503, statusText: 'Service Unavailable' });

    expect(states.at(-1)).toEqual({ kind: 'up', health: unhealthy });
  });

  it('emits waking with increasing attempt and retries every 5 s on network error', () => {
    failWithNetworkError();
    vi.advanceTimersByTime(4999);
    http.expectNone('/health');
    vi.advanceTimersByTime(1);
    failWithNetworkError();
    vi.advanceTimersByTime(5000);
    http.expectOne('/health');

    expect(states).toEqual([
      { kind: 'waking', attempt: 1 },
      { kind: 'waking', attempt: 2 },
      { kind: 'waking', attempt: 3 },
    ]);
  });

  it.each([
    { name: '502', status: 502, body: 'Bad Gateway' },
    { name: '504', status: 504, body: 'Gateway Timeout' },
    { name: '503 without JSON', status: 503, body: '<html>waking up</html>' },
    { name: '200 without a health payload', status: 200, body: {} },
  ])('keeps waking on $name', ({ status, body }) => {
    http.expectOne('/health').flush(body, { status, statusText: 'x' });
    vi.advanceTimersByTime(5000);
    http.expectOne('/health');

    expect(states.at(-1)).toEqual({ kind: 'waking', attempt: 2 });
  });

  it('emits down after 12 failed attempts and stops retrying', () => {
    for (let attempt = 1; attempt <= 12; attempt++) {
      failWithNetworkError();
      vi.advanceTimersByTime(5000);
    }
    vi.advanceTimersByTime(60_000);
    http.expectNone('/health');

    expect(states).toHaveLength(13);
    expect(states.at(-2)).toEqual({ kind: 'waking', attempt: 12 });
    expect(states.at(-1)).toEqual({ kind: 'down' });
  });
});
