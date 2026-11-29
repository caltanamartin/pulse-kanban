import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SessionService } from './session.service';

export const requireSession: CanActivateFn = async () => {
  const session = inject(SessionService);
  const router = inject(Router);

  const state = await session.load();

  return state.kind === 'signed-in' || router.createUrlTree(['/login']);
};

export const redirectIfSignedIn: CanActivateFn = async () => {
  const session = inject(SessionService);
  const router = inject(Router);

  const state = await session.load();

  return state.kind === 'signed-in' ? router.createUrlTree(['/']) : true;
};
