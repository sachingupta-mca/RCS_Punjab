import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

export interface AuditTypeMaster {
  id: number;
  name: string;
  hindiName: string;
  localName: string;
}

@Injectable({
  providedIn: 'root',
})
export class AuditTypeMasterService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.rcsapiBaseUrl}/apii/v1/AuditTypesMaster`;

  getAuditTypes(): Observable<AuditTypeMaster[]> {
    return this.http.get<AuditTypeMaster[]>(this.apiUrl);
  }
}
