import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { RegistrationAuthority } from '../models/registration-authority.models';
import { environment } from '../../../environments/environment';

@Injectable({ providedIn: 'root' })
export class RegistrationAuthorityService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = environment.rcsapiBaseUrl.replace(/\/$/, '');

  getAll(): Observable<RegistrationAuthority[]> {
    return this.http.get<RegistrationAuthority[]>(
      `${this.apiBase}/RegistrationAuthorities`,
    );
  }

  getByPrimaryActivityId(
    primaryActivityId: number,
  ): Observable<RegistrationAuthority[]> {
    return this.http.get<RegistrationAuthority[]>(
      `${this.apiBase}/RegistrationAuthorities/ByPrimaryActivity/${primaryActivityId}`,
    );
  }
}
