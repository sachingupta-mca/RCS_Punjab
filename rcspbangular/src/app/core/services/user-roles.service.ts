import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { map } from 'rxjs';
import { environment } from '../../../environments/environment';
import { SystemRole } from '../models/role.models';
import { ManagedUserSummary } from '../models/user.models';
import { MessageResponse } from '../models/auth.models';

@Injectable({ providedIn: 'root' })
export class UserRolesService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = environment.apiBaseUrl.replace(/\/$/, '');

  getRolesForUser(userId: string) {
    return this.http
      .get<SystemRole[]>(this.buildUrl(`/user-roles/users/${userId}/roles`))
      .pipe(map((roles) => this.normalizeRoles(roles)));
  }

  getAssignableUsers(roleId: number) {
    return this.http.get<ManagedUserSummary[]>(
      this.buildUrl(`/user-roles/assignable-users/${roleId}`)
    );
  }

  assignRoleToUser(targetUserId: string, roleId: number) {
    const params = new HttpParams()
      .set('targetUserId', targetUserId)
      .set('roleId', String(roleId));
    return this.http
      .post<MessageResponse>(
        this.buildUrl('/user-roles'),
        {},
        {
          params,
          responseType: 'text' as 'json',
        }
      )
      .pipe(map((response) => this.normalizeMessageResponse(response)));
  }

  removeRoleFromUser(targetUserId: string, roleId: number) {
    const params = new HttpParams()
      .set('targetUserId', targetUserId)
      .set('roleId', String(roleId));
    return this.http
      .delete<MessageResponse>(this.buildUrl('/user-roles'), {
        params,
        responseType: 'text' as 'json',
      })
      .pipe(map((response) => this.normalizeMessageResponse(response)));
  }

  private buildUrl(path: string): string {
    const normalized = path.startsWith('/') ? path : `/${path}`;
    return `${this.apiBase}${normalized}`;
  }

  private normalizeRoles(roles: SystemRole[] | null | undefined): SystemRole[] {
    if (!roles?.length) {
      return [];
    }
    return roles.filter(Boolean).map((role) => {
      const numericId = Number(role?.id);
      return {
        ...role,
        id: Number.isFinite(numericId) ? numericId : undefined,
      };
    });
  }

  private normalizeMessageResponse(response: unknown): MessageResponse {
    if (typeof response === 'string') {
      return { message: response };
    }
    if (response && typeof response === 'object') {
      const typed = response as Record<string, unknown>;
      const message =
        typeof typed['message'] === 'string'
          ? typed['message']
          : 'Operation completed.';
      return { message, ...typed };
    }
    return { message: 'Operation completed.' };
  }
}
