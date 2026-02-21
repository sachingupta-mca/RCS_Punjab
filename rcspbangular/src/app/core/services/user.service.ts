import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from '../../../environments/environment';
import {
  AdminPasswordResetPayload,
  AdminUserUpdatePayload,
  ManagedUserSummary,
  PagedResult,
  RegisterOfficerPayload,
  UserProfile,
  UserUpdatePayload,
  UserUpdateResponse,
} from '../models/user.models';

@Injectable({ providedIn: 'root' })
export class UserService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = environment.apiBaseUrl.replace(/\/$/, '');

  getUserById(userId: string) {
    return this.http.get<UserProfile>(
      this.buildUrl(`/User/GetUserById/${userId}`),
    );
  }

  updateUser(payload: UserUpdatePayload) {
    return this.http.put<UserUpdateResponse>(
      this.buildUrl('/auth/update'),
      payload,
    );
  }

  getAllUsersUnderMe() {
    return this.http.get<ManagedUserSummary[]>(
      this.buildUrl('/User/GetAllUsersUnderMe'),
    );
  }

  getAllUsersUnderMePaged(params: {
    page: number;
    pageSize: number;
    search?: string;
    status?: string;
  }) {
    return this.http.get<PagedResult<ManagedUserSummary>>(
      this.buildUrl('/User/GetAllUsersUnderMePaged'),
      { params: this.buildQueryParams(params) },
    );
  }

  getAllUsers() {
    return this.http.get<ManagedUserSummary[]>(
      this.buildUrl('/User/GetAllUsers'),
    );
  }

  getAllUsersPaged(params: {
    page: number;
    pageSize: number;
    search?: string;
    status?: string;
  }) {
    return this.http.get<PagedResult<ManagedUserSummary>>(
      this.buildUrl('/User/GetAllUsersPaged'),
      { params: this.buildQueryParams(params) },
    );
  }

  updateUserByAdmin(userId: string, payload: AdminUserUpdatePayload) {
    return this.http.put<UserUpdateResponse>(
      this.buildUrl(`/User/Update/${userId}`),
      payload,
    );
  }

  resetPasswordByAdmin(userId: string, payload: AdminPasswordResetPayload) {
    return this.http.put<{ message: string }>(
      this.buildUrl(`/User/password-reset/${userId}`),
      payload,
    );
  }

  deactivateUser(userId: string) {
    return this.http.put<{ message: string }>(
      this.buildUrl(`/User/deactivate/${userId}`),
      {},
    );
  }

  activateUser(userId: string) {
    return this.http.put<{ message: string }>(
      this.buildUrl(`/User/Activate/${userId}`),
      {},
    );
  }

  deleteUser(userId: string) {
    return this.http.delete<{ message: string }>(
      this.buildUrl(`/User/${userId}`),
    );
  }

  registerInternalUser(payload: RegisterOfficerPayload) {
    return this.http.post<any>(this.buildUrl('/User/register'), payload);
  }

  private buildUrl(path: string): string {
    const normalized = path.startsWith('/') ? path : `/${path}`;
    return `${this.apiBase}${normalized}`;
  }

  private buildQueryParams(params: {
    page: number;
    pageSize: number;
    search?: string;
    status?: string;
  }): HttpParams {
    let query = new HttpParams()
      .set('page', params.page)
      .set('pageSize', params.pageSize);

    const search = params.search?.trim();
    if (search) {
      query = query.set('search', search);
    }
    if (params.status) {
      query = query.set('status', params.status);
    }

    return query;
  }
}
