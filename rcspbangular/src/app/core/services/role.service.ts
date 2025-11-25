import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { SystemRole } from '../models/role.models';
import { environment } from '../../../environments/environment';

@Injectable({ providedIn: 'root' })
export class RoleService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = environment.apiBaseUrl.replace(/\/$/, '');

  getAllRoles() {
    return this.http.get<SystemRole[]>(this.buildUrl('/roles'));
  }

  getRoleById(id: number) {
    const url = this.buildUrl(`/roles/${id}`);
    return this.http.get<SystemRole>(url);
  }

  private buildUrl(path: string): string {
    const normalized = path.startsWith('/') ? path : `/${path}`;
    return `${this.apiBase}${normalized}`;
  }
}
