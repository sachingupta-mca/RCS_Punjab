import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { map } from 'rxjs';
import { SystemRole } from '../models/role.models';
import { environment } from '../../../environments/environment';

@Injectable({ providedIn: 'root' })
export class RoleService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = environment.apiBaseUrl.replace(/\/$/, '');

  getAllRoles() {
    return this.http
      .get<SystemRole[]>(this.buildUrl('/roles'))
      .pipe(map((roles) => this.normalizeRoles(roles)));
  }

  getRoleById(id: number) {
    const url = this.buildUrl(`/roles/${id}`);
    return this.http
      .get<SystemRole>(url)
      .pipe(map((role) => this.normalizeRole(role)));
  }

  private buildUrl(path: string): string {
    const normalized = path.startsWith('/') ? path : `/${path}`;
    return `${this.apiBase}${normalized}`;
  }

  private normalizeRoles(roles: SystemRole[] | null | undefined): SystemRole[] {
    if (!roles?.length) {
      return [];
    }
    return roles
      .filter(Boolean)
      .map((role) => this.normalizeRole(role as SystemRole));
  }

  private normalizeRole(role: SystemRole): SystemRole {
    const numericId = Number(role.id);
    return {
      ...role,
      id: Number.isFinite(numericId) ? numericId : undefined,
    };
  }
}
