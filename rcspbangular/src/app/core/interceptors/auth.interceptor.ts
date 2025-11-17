import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, switchMap, throwError } from 'rxjs';
import { AuthService } from '../services/auth.service';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const isRefreshCall = req.url.includes('/auth/refresh');
  const token = auth.accessToken;

  const authorizedRequest =
    token && !isRefreshCall
      ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
      : req;

  return next(authorizedRequest).pipe(
    catchError((error) => {
      if (error.status === 401 && auth.refreshToken && !isRefreshCall) {
        return auth.refresh().pipe(
          switchMap(() => {
            const refreshedToken = auth.accessToken;
            if (!refreshedToken) {
              auth.clearSession();
              return throwError(() => error);
            }
            const retryRequest = req.clone({
              setHeaders: { Authorization: `Bearer ${refreshedToken}` },
            });
            return next(retryRequest);
          }),
          catchError((refreshError) => {
            auth.clearSession();
            return throwError(() => refreshError);
          })
        );
      }
      return throwError(() => error);
    })
  );
};
