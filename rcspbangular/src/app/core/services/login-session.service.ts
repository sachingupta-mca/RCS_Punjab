import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from '../../../environments/environment';
import { LoginSession } from '../models/login-session.models';

@Injectable({ providedIn: 'root' })
export class LoginSessionService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = environment.apiBaseUrl.replace(/\/$/, '');

  getActiveSession() {
    return this.http.get<LoginSession>(this.buildUrl('/LoginSession/active'));
  }

  terminateSession(targetUserId: string) {
    return this.http.post<string>(
      this.buildUrl('/LoginSession/terminate'),
      targetUserId,
      {
        responseType: 'text' as 'json',
      }
    );
  }

  private buildUrl(path: string): string {
    const normalized = path.startsWith('/') ? path : `/${path}`;
    return `${this.apiBase}${normalized}`;
  }
}
