import { Injectable } from '@angular/core';
import { AuthService } from './auth.service';
import { UserPermission, UserProfile } from '../models/user.models';

@Injectable({ providedIn: 'root' })
export class PermissionService {
  constructor(private readonly authService: AuthService) {}

  get currentUser(): UserProfile | null {
    return this.authService.currentUser;
  }

  /** Exposes the current user stream so other helpers can react to profile changes. */
  get currentUser$() {
    return this.authService.currentUser$;
  }

  hasPermission(permissionKey: string, subject?: UserProfile | null): boolean {
    const normalized = this.normalize(permissionKey);
    if (!normalized) {
      return false;
    }
    const keys = this.extractPermissionKeys(subject ?? this.currentUser);
    return keys.has(normalized);
  }

  hasAnyPermission(
    permissionKeys: string[],
    subject?: UserProfile | null
  ): boolean {
    if (!permissionKeys?.length) {
      return false;
    }
    const normalizedKeys = permissionKeys
      .map((key) => this.normalize(key))
      .filter((value): value is string => Boolean(value));
    if (!normalizedKeys.length) {
      return false;
    }
    const keys = this.extractPermissionKeys(subject ?? this.currentUser);
    return normalizedKeys.some((key) => keys.has(key));
  }

  hasRole(roleName: string, subject?: UserProfile | null): boolean {
    const target = this.normalize(roleName);
    if (!target) {
      return false;
    }
    const roles = subject?.roles ?? this.currentUser?.roles ?? [];
    for (const role of roles ?? []) {
      if (!role) {
        continue;
      }
      const candidates = [
        role.roleName,
        role.roleKey,
        role.scopeLevel,
        role.category,
      ];
      if (
        candidates.some(
          (value) => this.normalize(value) === target
        )
      ) {
        return true;
      }
    }

    const userType = subject?.userType ?? this.currentUser?.userType;
    if (userType?.toLowerCase().includes(target)) {
      return true;
    }

    return false;
  }

  hasAnyRole(roleNames: string[], subject?: UserProfile | null): boolean {
    if (!roleNames?.length) {
      return false;
    }
    return roleNames.some((role) => this.hasRole(role, subject));
  }

  private normalize(value?: string | null): string {
    return value?.toLowerCase().trim() ?? '';
  }

  private extractPermissionKeys(
    subject?: UserProfile | null
  ): Set<string> {
    const permissions = subject?.permissions ?? this.currentUser?.permissions;
    const set = new Set<string>();
    if (!permissions?.length) {
      return set;
    }

    for (const permission of permissions) {
      const key =
        typeof permission === 'string'
          ? permission
          : permission?.permissionKey ?? permission?.id ?? '';
      if (key) {
        set.add(key.toLowerCase());
      }
    }
    return set;
  }
}
