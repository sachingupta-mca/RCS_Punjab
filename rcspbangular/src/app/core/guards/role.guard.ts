import { CanActivateFn, Router } from '@angular/router';
import { inject } from '@angular/core';
import { of } from 'rxjs';
import { catchError, map } from 'rxjs/operators';
import { AuthService } from '../services/auth.service';
import { resolveWorkspaceRoute } from '../utils/workspace-route';

export const roleGuard: CanActivateFn = (route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  const allowedRoles = (
    (route.data?.['roles'] as string[] | undefined) ?? []
  ).map((role) => role.toLowerCase());
  const requiresRole = allowedRoles.length > 0;
  const ensureUser$ = auth.currentUser
    ? of(auth.currentUser)
    : auth.loadCurrentUser();

  return ensureUser$.pipe(
    map((user) => {
      if (!auth.accessToken || !user) {
        return router.createUrlTree(['/login'], {
          queryParams: { returnUrl: state.url },
        });
      }

      if (!requiresRole) {
        return true;
      }

      const normalizedRole = user.userType?.toLowerCase() ?? '';
      if (allowedRoles.includes(normalizedRole)) {
        return true;
      }

      const fallback = resolveWorkspaceRoute(user.userType);
      return router.parseUrl(fallback);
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
