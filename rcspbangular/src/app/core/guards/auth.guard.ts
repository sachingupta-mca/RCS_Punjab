import { CanActivateFn, Router } from '@angular/router';
import { inject } from '@angular/core';
import { of } from 'rxjs';
import { catchError, map } from 'rxjs/operators';
import { AuthService } from '../services/auth.service';
import { resolveWorkspaceRoute } from '../utils/workspace-route';

export const authGuard: CanActivateFn = (_route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  if (auth.accessToken) {
    return true;
  }

  return router.createUrlTree(['/login'], {
    queryParams: { returnUrl: state.url },
  });
};

export const redirectIfAuthenticatedGuard: CanActivateFn = (route) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  if (auth.accessToken) {
    const returnUrl = route.queryParams?.['returnUrl'];
    const target = returnUrl || resolveWorkspaceRoute(auth.currentUser);
    return router.parseUrl(target);
  }

  return true;
};

export const workspaceRedirectGuard: CanActivateFn = (_route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  if (!auth.accessToken) {
    return router.createUrlTree(['/login'], {
      queryParams: { returnUrl: state.url },
    });
  }

  const ensureUser$ = auth.currentUser
    ? of(auth.currentUser)
    : auth.loadCurrentUser();

  return ensureUser$.pipe(
    map((user) => {
      const target = resolveWorkspaceRoute(user);
      return router.parseUrl(target);
    }),
    catchError(() =>
      of(
        router.createUrlTree(['/login'], {
          queryParams: { returnUrl: state.url },
        })
      )
    )
  );
};
