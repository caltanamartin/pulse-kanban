import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { SessionService } from './session.service';

/** A 401 means the session ended: forget the user and go to the login page. */
export const unauthorizedInterceptor: HttpInterceptorFn = (request, next) => {
  const session = inject(SessionService);
  const router = inject(Router);

  return next(request).pipe(
    catchError((error: unknown) => {
      // `/api/me` is how the session service finds out; it handles its own 401.
      if (error instanceof HttpErrorResponse && error.status === 401 && request.url !== '/api/me') {
        session.markSignedOut();
        void router.navigateByUrl('/login');
      }
      return throwError(() => error);
    }),
  );
};
