import { formatDate } from '@angular/common';
import { LOCALE_ID, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { NEVER } from 'rxjs';
import { App } from './app';
import { appConfig } from './app.config';
import { routes } from './app.routes';
import { SessionService, SessionState } from './auth/session.service';
import { HealthService } from './health/health.service';

const signedIn: SessionState = {
  kind: 'signed-in',
  user: { id: '1', login: 'octocat', name: null, avatarUrl: 'https://a/1.png' },
};

function fakeSession(initial: SessionState) {
  const state = signal(initial);
  return {
    state,
    load: vi.fn(() => Promise.resolve(state())),
    retry: vi.fn(() => {
      state.set(signedIn);
      return Promise.resolve(signedIn);
    }),
    logout: vi.fn(),
  };
}

describe('App routes', () => {
  async function navigate(url: string, session: SessionState) {
    TestBed.configureTestingModule({
      providers: [
        provideRouter(routes),
        { provide: SessionService, useValue: fakeSession(session) },
        { provide: HealthService, useValue: { watch: () => NEVER } },
      ],
    });
    const harness = await RouterTestingHarness.create(url);
    return {
      url: TestBed.inject(Router).url,
      page: harness.routeNativeElement?.tagName.toLowerCase(),
    };
  }

  it('routes /status to the health page, signed in or not', async () => {
    await expect(navigate('/status', { kind: 'signed-out' })).resolves.toEqual({
      url: '/status',
      page: 'app-health-page',
    });
  });

  it('shows home to a signed-in person', async () => {
    await expect(navigate('/', signedIn)).resolves.toEqual({ url: '/', page: 'app-home-page' });
  });

  it('sends a signed-out person from / to the login page', async () => {
    await expect(navigate('/', { kind: 'signed-out' })).resolves.toEqual({
      url: '/login',
      page: 'app-login-page',
    });
  });

  it('sends a signed-in person away from the login page', async () => {
    await expect(navigate('/login', signedIn)).resolves.toEqual({
      url: '/',
      page: 'app-home-page',
    });
  });

  it('redirects unknown paths home', async () => {
    await expect(navigate('/nope', signedIn)).resolves.toEqual({
      url: '/',
      page: 'app-home-page',
    });
  });
});

describe('App shell', () => {
  async function render(initial: SessionState) {
    const session = fakeSession(initial);
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: SessionService, useValue: session }],
    });
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    return { session, fixture, shell: fixture.nativeElement as HTMLElement };
  }

  it('loads the session on start', async () => {
    const { session } = await render({ kind: 'signed-out' });

    expect(session.load).toHaveBeenCalled();
  });

  it('says the server is waking while the session loads', async () => {
    const { shell } = await render({ kind: 'loading', attempt: 1 });

    expect(shell.textContent).toContain('Despertando el servidor…');
    expect(shell.querySelector('mat-spinner')).not.toBeNull();
    expect(shell.querySelector('app-top-bar')).toBeNull();
    expect(shell.querySelector('router-outlet')).not.toBeNull();
  });

  it('shows the top bar once signed in', async () => {
    const { shell } = await render(signedIn);

    expect(shell.querySelector('app-top-bar')).not.toBeNull();
    expect(shell.textContent).not.toContain('Despertando');
  });

  it('shows neither bar nor spinner when signed out', async () => {
    const { shell } = await render({ kind: 'signed-out' });

    expect(shell.querySelector('app-top-bar')).toBeNull();
    expect(shell.querySelector('mat-spinner')).toBeNull();
  });

  it('retries when unreachable and leaves the login page once signed in', async () => {
    const { session, fixture, shell } = await render({ kind: 'unreachable' });
    const router = TestBed.inject(Router);
    Object.defineProperty(router, 'url', { get: () => '/login' });
    const navigate = vi.fn().mockResolvedValue(true);
    router.navigateByUrl = navigate as Router['navigateByUrl'];
    expect(shell.textContent).toContain('No pudimos conectar con el servidor.');
    const button = shell.querySelector('button')!;
    expect(button.textContent!.trim()).toBe('Reintentar');

    button.click();
    await new Promise((resolve) => setTimeout(resolve));
    await fixture.whenStable();

    expect(session.retry).toHaveBeenCalledOnce();
    expect(navigate).toHaveBeenCalledWith('/');
  });
});

describe('App config', () => {
  it('uses the Spanish locale', () => {
    TestBed.configureTestingModule({ providers: appConfig.providers });

    const locale = TestBed.inject(LOCALE_ID);

    expect(locale).toBe('es');
    expect(formatDate(new Date(2026, 10, 29), 'MMMM', locale)).toBe('noviembre');
  });
});
