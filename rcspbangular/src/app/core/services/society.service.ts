import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { SocietySummary } from '../models/society.models';

@Injectable({ providedIn: 'root' })
export class SocietyService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = environment.rcsapiBaseUrl.replace(/\/$/, '');

  getForCurrentUser(): Observable<SocietySummary[]> {
    return this.http.get<SocietySummary[]>(
      `${this.apiBase}/Societies/me`
    );
  }

  getForUser(userId: string): Observable<SocietySummary[]> {
    return this.http.get<SocietySummary[]>(
      `${this.apiBase}/Societies/users/${userId}`
    );
  }

  getForInspector(userId: string): Observable<SocietySummary[]> {
    return this.http.get<SocietySummary[]>(
      `${this.apiBase}/Societies/audit-inspectors/${userId}`
    );
  }

  getAll(search?: string): Observable<SocietySummary[]> {
    const params = search ? { search } : undefined;
    return this.http.get<SocietySummary[]>(
      `${this.apiBase}/Societies`,
      { params }
    );
  }
}
