import { CanActivateFn, Router } from '@angular/router';
import { inject } from '@angular/core';
import { of } from 'rxjs';
import { catchError, map } from 'rxjs/operators';
import { AuthService } from '../services/auth.service';
import { resolveWorkspaceRoute } from '../utils/workspace-route';
import { UserPermission } from '../models/user.models';
import { hasSystemWideAccess } from '../utils/user-access';

export const roleGuard: CanActivateFn = (route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  const requiredPermissions = (
    (route.data?.['permissions'] as string[] | undefined) ?? []
  ).map((permission) => permission.toLowerCase());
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

      if (hasSystemWideAccess(user)) {
        return true;
      }

      if (!requiredPermissions.length) {
        return true;
      }

      const permissionKeys = extractPermissionKeys(user.permissions);
      const hasPermission = requiredPermissions.some((permission) =>
        permissionKeys.has(permission)
      );
      if (hasPermission) {
        return true;
      }

      const fallback = resolveWorkspaceRoute(user);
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

function extractPermissionKeys(
  permissions?: UserPermission[] | null
): Set<string> {
  const keys = new Set<string>();
  if (!permissions?.length) {
    return keys;
  }
  for (const permission of permissions) {
    const key =
      typeof permission === 'string'
        ? permission
        : permission?.permissionKey ?? permission?.id ?? '';
    if (key) {
      keys.add(key.toLowerCase());
    }
  }
  return keys;
}
