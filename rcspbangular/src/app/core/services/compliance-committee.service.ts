import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { CommitteeCreateRequest } from '../models/audit-module.models';

@Injectable({
  providedIn: 'root',
})
export class ComplianceCommitteeService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.rcsapiBaseUrl}/ComplianceCommittee`;

  generateCommittee(payload: CommitteeCreateRequest): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/generate`, payload);
  }
}
