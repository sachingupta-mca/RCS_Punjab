import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuditReport } from '../models/audit-module.models';

@Injectable({
  providedIn: 'root',
})
export class AuditVerificationWorkflowService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.rcsapiBaseUrl}/AuditVerificationWorkflow`;

  getSrAuditorQueue(filters?: {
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
    return this.getQueue(`${this.baseUrl}/AuditReportSrAuditorView`, filters);
  }

  getAuditOfficerQueue(filters?: {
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
    return this.getQueue(
      `${this.baseUrl}/AuditReportAuditOfficerView`,
      filters
    );
  }

  getChiefAuditorQueue(filters?: {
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
    return this.getQueue(
      `${this.baseUrl}/AuditReportChiefAuditorView`,
      filters
    );
  }

  approveBySrAuditor(reportId: number): Observable<void> {
    return this.http.post<void>(
      `${this.baseUrl}/ApprovedAuditReportBySrAuditor`,
      { reportId }
    );
  }

  approveByAuditOfficer(reportId: number): Observable<void> {
    return this.http.post<void>(
      `${this.baseUrl}/ApprovedAuditReportByAuditOfficer`,
      { reportId }
    );
  }

  approveByChiefAuditor(reportId: number): Observable<void> {
    return this.http.post<void>(
      `${this.baseUrl}/ApprovedAuditReportByChiefAuditor`,
      { reportId }
    );
  }

  private getQueue(
    endpoint: string,
    filters?: {
      page?: number;
      pageSize?: number;
      reportId?: number;
      status?: string;
    }
  ): Observable<{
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
    }>(endpoint, { params });
  }
}
