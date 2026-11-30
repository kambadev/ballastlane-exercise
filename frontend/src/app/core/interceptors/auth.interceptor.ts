import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { AuthService } from '../services/auth.service';

const PUBLIC_URL_SEGMENTS = [
  '/auth/login',
  '/auth/register',
  '/tasks/public-stats',
  '/health',
];

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const authService = inject(AuthService);
  const isPublicEndpoint = PUBLIC_URL_SEGMENTS.some((segment) => req.url.includes(segment));

  if (isPublicEndpoint) {
    return next(req);
  }

  const token = authService.getToken();
  const outgoingReq = token
    ? req.clone({
        setHeaders: {
          Authorization: `Bearer ${token}`,
        },
      })
    : req;

  return next(outgoingReq).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse && error.status === 401) {
        authService.handleUnauthorized();
      }
      return throwError(() => error);
    }),
  );
};
