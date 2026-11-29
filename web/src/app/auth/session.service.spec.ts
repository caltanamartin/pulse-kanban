import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { MAX_ATTEMPTS, REQUEST_TIMEOUT_MS, RETRY_DELAY_MS } from '../health/health.service';
import { CurrentUser } from './current-user';
import { SessionService } from './session.service';

const user: CurrentUser = {
  id: '0193-id',
  login: 'octocat',
  name: null,
  avatarUrl: 'https://a/1.png',
};

describe('SessionService', () => {
  let http: HttpTestingController;
  let session: SessionService;
  let navigate: ReturnType<typeof vi.fn>;

  beforeEach(() => {
    vi.useFakeTimers();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
    session = TestBed.inject(SessionService);
    navigate = vi.fn().mockResolvedValue(true);
    TestBed.inject(Router).navigateByUrl = navigate as Router['navigateByUrl'];
  });

  afterEach(() => {
    http.verify();
    vi.useRealTimers();
    document.cookie = 'XSRF-TOKEN=; expires=Thu, 01 Jan 1970 00:00:00 GMT';
  });

  const me = () => http.expectOne('/api/me');
  const flushMicrotasks = () => vi.advanceTimersByTimeAsync(0);
  const wait = () => vi.advanceTimersByTimeAsync(RETRY_DELAY_MS);

  async function signIn() {
    const loading = session.load();
    me().flush(user);
    await loading;
  }

  it('signs_in_when_me_returns_200', async () => {
    const loading = session.load();
    me().flush(user);

    await expect(loading).resolves.toEqual({ kind: 'signed-in', user });
    expect(session.state()).toEqual({ kind: 'signed-in', user });
  });

  it('signs_out_when_me_returns_401', async () => {
    const loading = session.load();
    me().flush(null, { status: 401, statusText: 'Unauthorized' });

    await expect(loading).resolves.toEqual({ kind: 'signed-out' });
    expect(session.state()).toEqual({ kind: 'signed-out' });
  });

  it('retries_while_backend_is_waking', async () => {
    const loading = session.load();
    expect(session.state()).toEqual({ kind: 'loading', attempt: 1 });

    me().flush('waking', { status: 503, statusText: 'Service Unavailable' });
    await vi.advanceTimersByTimeAsync(RETRY_DELAY_MS - 1);
    http.expectNone('/api/me');
    await vi.advanceTimersByTimeAsync(1);

    expect(session.state()).toEqual({ kind: 'loading', attempt: 2 });
    me().flush(user);
    await expect(loading).resolves.toEqual({ kind: 'signed-in', user });
  });

  it.each([
    { name: 'a network error', status: 0, body: '' },
    { name: '502', status: 502, body: 'Bad Gateway' },
    { name: '504', status: 504, body: 'Gateway Timeout' },
    { name: 'a 200 that is not a user', status: 200, body: {} },
  ])('keeps waking on $name', async ({ status, body }) => {
    void session.load();
    me().flush(body, { status, statusText: 'x' });
    await wait();

    expect(session.state()).toEqual({ kind: 'loading', attempt: 2 });
    me().flush(user);
  });

  it('treats a request that hangs as a failed attempt', async () => {
    void session.load();
    const hanging = me();
    await vi.advanceTimersByTimeAsync(REQUEST_TIMEOUT_MS);
    expect(hanging.cancelled).toBe(true);
    await wait();

    expect(session.state()).toEqual({ kind: 'loading', attempt: 2 });
    me().flush(user);
  });

  it('becomes_unreachable_after_max_attempts', async () => {
    const loading = session.load();
    for (let attempt = 1; attempt <= MAX_ATTEMPTS; attempt++) {
      me().error(new ProgressEvent('error'));
      await wait();
    }

    await expect(loading).resolves.toEqual({ kind: 'unreachable' });
    await vi.advanceTimersByTimeAsync(60_000);
    http.expectNone('/api/me');
  });

  it('reports unreachable at once on an unexpected server error', async () => {
    const loading = session.load();
    me().flush('boom', { status: 500, statusText: 'Internal Server Error' });

    await expect(loading).resolves.toEqual({ kind: 'unreachable' });
  });

  it('shares_one_request_between_concurrent_loads', async () => {
    const first = session.load();
    const second = session.load();
    me().flush(user);

    expect(await first).toEqual(await second);
  });

  it('answers a later load from memory', async () => {
    await signIn();

    await expect(session.load()).resolves.toEqual({ kind: 'signed-in', user });
    http.expectNone('/api/me');
  });

  it('retry asks the server again', async () => {
    const loading = session.load();
    me().flush('boom', { status: 500, statusText: 'x' });
    await loading;

    const retrying = session.retry();
    expect(session.state()).toEqual({ kind: 'loading', attempt: 1 });
    me().flush(user);

    await expect(retrying).resolves.toEqual({ kind: 'signed-in', user });
  });

  it('logout_posts_and_navigates_to_login', async () => {
    await signIn();
    document.cookie = 'XSRF-TOKEN=token-from-me';

    const leaving = session.logout();
    const request = http.expectOne({ method: 'POST', url: '/api/auth/logout' });
    expect(request.request.headers.get('X-XSRF-TOKEN')).toBe('token-from-me');
    request.flush(null, { status: 204, statusText: 'No Content' });
    await leaving;

    expect(session.state()).toEqual({ kind: 'signed-out' });
    expect(navigate).toHaveBeenCalledWith('/login');
  });

  it('stays signed in when logout fails', async () => {
    await signIn();

    const leaving = session.logout();
    http.expectOne('/api/auth/logout').flush(null, { status: 502, statusText: 'Bad Gateway' });

    await expect(leaving).rejects.toThrow();
    await flushMicrotasks();
    expect(session.state()).toEqual({ kind: 'signed-in', user });
    expect(navigate).not.toHaveBeenCalled();
  });

  it('markSignedOut forgets the user', async () => {
    await signIn();

    session.markSignedOut();

    expect(session.state()).toEqual({ kind: 'signed-out' });
  });
});
