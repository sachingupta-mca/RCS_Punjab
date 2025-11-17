import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from '../../../environments/environment';
import { UserProfile, UserUpdatePayload, UserUpdateResponse } from '../models/user.models';

@Injectable({ providedIn: 'root' })
export class UserService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = environment.apiBaseUrl.replace(/\/$/, '');

  getUserById(userId: string) {
    return this.http.get<UserProfile>(this.buildUrl(`/User/GetUserById/${userId}`));
  }

  updateUser(userId: string, payload: UserUpdatePayload) {
    return this.http.put<UserUpdateResponse>(this.buildUrl(`/User/Update/${userId}`), payload);
  }

  private buildUrl(path: string): string {
    const normalized = path.startsWith('/') ? path : `/${path}`;
    return `${this.apiBase}${normalized}`;
  }
}
