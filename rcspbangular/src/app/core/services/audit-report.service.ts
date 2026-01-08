import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  AuditReport,
  AuditReportCreateRequest,
  AuditReportUpdateRequest,
} from '../models/audit-module.models';

@Injectable({
  providedIn: 'root',
})
export class AuditReportService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.rcsapiBaseUrl}/audit-reports`;

  getReportList(filters?: {
    page?: number;
    pageSize?: number;
    reportId?: number;
    status?: string;
  }): Observable<{
    items: AuditReport[];
    totalCount: number;
    pageNumber: number;
    pageSize: number;
  }> {
    let params = new HttpParams();

    if (filters) {
      if (filters.page)
        params = params.set('pageNumber', filters.page.toString());
      if (filters.pageSize)
        params = params.set('pageSize', filters.pageSize.toString());
      if (filters.reportId)
        params = params.set('reportId', filters.reportId.toString());
      if (filters.status) params = params.set('Status', filters.status);
    }

    return this.http.get<{
      items: AuditReport[];
      totalCount: number;
      pageNumber: number;
      pageSize: number;
    }>(`${this.baseUrl}/AuditReportList`, { params });
  }

  saveDraft(data: AuditReportCreateRequest): Observable<{ reportId: number }> {
    return this.http.post<{ reportId: number }>(
      `${this.baseUrl}/SaveAuditReportDraft`,
      data
    );
  }

  updateDraft(data: AuditReportUpdateRequest): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/UpdateAuditReportDraft`, data);
  }

  submitReport(reportId: number): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/submitAuditReport`, {
      reportId,
    });
  }

  deleteDraft(payload: {
    reportId: number;
    usedID: string;
    status: boolean;
  }): Observable<void> {
    return this.http.request<void>(
      'delete',
      `${this.baseUrl}/DeleteAuditReportDraft`,
      {
        body: payload,
      }
    );
  }
}
