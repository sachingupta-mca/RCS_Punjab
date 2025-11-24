import { HttpClient } from '@angular/common/http';
import { Injectable, OnInit, inject } from '@angular/core';
import { environment } from '../../../environments/environment';
import { Permission } from '../models/permission.models';

interface BulkPermissionPayload {
  roleId: number;
  permissionIds: string[];
}

@Injectable({ providedIn: 'root' })
export class RolePermissionsService implements OnInit {
  ngOnInit(): void {
    // Initialization logic if needed
  }
  private readonly http = inject(HttpClient);
  private readonly apiBase = environment.apiBaseUrl.replace(/\/$/, '');

  getAllPermissions() {
    return this.http.get<Permission[]>(this.buildUrl('/permissions'));
  }

  // getPermissionsForRole(roleId: number) {
  //   return this.http.get<Permission[]>(
  //     this.buildUrl(`/role-permissions/roles/${roleId}/permissions`)
  //   );
  // }
  getPermissionsForRole(roleId: number) {
    return this.http.get<Permission[]>(
      this.buildUrl(`/role-permissions/roles/${roleId}/permissions`)
    );
  }

  assignPermissions(payload: BulkPermissionPayload) {
    return this.http.post<void>(
      this.buildUrl('/role-permissions/bulk'),
      payload
    );
  }

  removePermissions(payload: BulkPermissionPayload) {
    return this.http.request<void>(
      'delete',
      this.buildUrl('/role-permissions/bulk'),
      {
        body: payload,
      }
    );
  }

  private buildUrl(path: string): string {
    const normalized = path.startsWith('/') ? path : `/${path}`;
    return `${this.apiBase}${normalized}`;
    // return 'http://localhost:7144/api' + normalized;
  }
}
