import { Injectable, signal } from '@angular/core';
import { ManagedUserSummary } from '../models/user.models';
import { SystemRole } from '../models/role.models';

@Injectable({ providedIn: 'root' })
export class SelectedUserStateService {
  readonly user = signal<ManagedUserSummary | null>(null);
  readonly roles = signal<SystemRole[]>([]);

  setUser(user: ManagedUserSummary | null): void {
    this.user.set(user);
    if (!user) {
      this.roles.set([]);
    }
  }

  setRoles(roles: SystemRole[] | null | undefined): void {
    this.roles.set(roles ?? []);
  }
}
