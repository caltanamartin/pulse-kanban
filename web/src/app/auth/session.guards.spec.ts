import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  CanActivateFn,
  provideRouter,
  Router,
  RouterStateSnapshot,
  UrlTree,
} from '@angular/router';
import { redirectIfSignedIn, requireSession } from './session.guards';
import { SessionService, SessionState } from './session.service';

const signedIn: SessionState = {
  kind: 'signed-in',
  user: { id: '1', login: 'octocat', name: null, avatarUrl: 'https://a/1.png' },
};

describe('session guards', () => {
  async function run(guard: CanActivateFn, state: SessionState) {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: SessionService, useValue: { load: () => Promise.resolve(state) } },
      ],
    });
    const result = await TestBed.runInInjectionContext(() =>
      guard({} as ActivatedRouteSnapshot, {} as RouterStateSnapshot),
    );
    return result instanceof UrlTree ? TestBed.inject(Router).serializeUrl(result) : result;
  }

  it('requireSession allows a signed-in person', async () => {
    await expect(run(requireSession, signedIn)).resolves.toBe(true);
  });

  it.each<SessionState>([{ kind: 'signed-out' }, { kind: 'unreachable' }])(
    'requireSession sends $kind to /login',
    async (state) => {
      await expect(run(requireSession, state)).resolves.toBe('/login');
    },
  );

  it('redirectIfSignedIn sends a signed-in person home', async () => {
    await expect(run(redirectIfSignedIn, signedIn)).resolves.toBe('/');
  });

  it.each<SessionState>([{ kind: 'signed-out' }, { kind: 'unreachable' }])(
    'redirectIfSignedIn lets $kind through',
    async (state) => {
      await expect(run(redirectIfSignedIn, state)).resolves.toBe(true);
    },
  );
});
