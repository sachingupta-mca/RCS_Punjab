import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from '../../../environments/environment';
import {
  ManagedUserSummary,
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
      this.buildUrl(`/User/GetUserById/${userId}`)
    );
  }

  updateUser(payload: UserUpdatePayload) {
    return this.http.put<UserUpdateResponse>(
      this.buildUrl('/auth/update'),
      payload
    );
  }

  getAllUsersUnderMe() {
    return this.http.get<ManagedUserSummary[]>(
      this.buildUrl('/User/GetAllUsersUnderMe')
    );
  }

  getAllUsers() {
    return this.http.get<ManagedUserSummary[]>(
      this.buildUrl('/User/GetAllUsers')
    );
  }

  private buildUrl(path: string): string {
    const normalized = path.startsWith('/') ? path : `/${path}`;
    return `${this.apiBase}${normalized}`;
  }
}
