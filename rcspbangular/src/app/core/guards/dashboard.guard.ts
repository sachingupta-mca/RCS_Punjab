import { CanActivateFn, Router } from '@angular/router';
import { inject } from '@angular/core';
import { catchError, map, of } from 'rxjs';
import { AuthService } from '../services/auth.service';
import {
  resolveWorkspaceRoute,
  canAccessDashboard,
} from '../utils/workspace-route';
export const dashboardGuard: CanActivateFn = (_route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  if (!auth.accessToken) {
    return router.createUrlTree(['/login'], {
      queryParams: { returnUrl: state.url },
    });
  }

  const user$ = auth.currentUser
    ? of(auth.currentUser)
    : auth.loadCurrentUser();

  return user$.pipe(
    map((user) => {
      if (!user) {
        return router.createUrlTree(['/login'], {
          queryParams: { returnUrl: state.url },
        });
      }

      const hasAccess = canAccessDashboard(user);
      if (hasAccess) {
        return true;
      }

      return router.parseUrl(resolveWorkspaceRoute(user));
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

export const dashboardRedirectGuard: CanActivateFn = (route) => {
  const router = inject(Router);
  const role = route.data?.['role'] as string | undefined;
  const queryParams = role ? { role } : undefined;
  return router.createUrlTree(['/dashboard'], {
    queryParams,
  });
};
