import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  AuditCalendar,
  AuditCalendarChangeRequest,
  AuditCalendarChangeRequestStatusUpdate,
} from '../models/audit-module.models';

@Injectable({
  providedIn: 'root',
})
export class AuditCalendarWorkflowService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.rcsapiBaseUrl}/AuditCalendarWorkflow`;

  getSrAuditorQueue(filters?: {
    page?: number;
    pageSize?: number;
    search?: string;
    societyId?: number;
    circleId?: number;
    status?: string;
    fromDate?: string;
    toDate?: string;
  }): Observable<{
    items: AuditCalendar[];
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
      if (filters.search) params = params.set('search', filters.search);
      if (filters.societyId)
        params = params.set('societyId', filters.societyId.toString());
      if (filters.circleId)
        params = params.set('circleId', filters.circleId.toString());
      if (filters.status) params = params.set('status', filters.status);
      if (filters.fromDate) params = params.set('fromDate', filters.fromDate);
      if (filters.toDate) params = params.set('toDate', filters.toDate);
    }

    return this.http.get<{
      items: AuditCalendar[];
      totalCount: number;
      pageNumber: number;
      pageSize: number;
    }>(`${this.baseUrl}/ListForSrAuditor`, { params });
  }

  getAuditOfficerQueue(filters?: {
    page?: number;
    pageSize?: number;
    search?: string;
    societyId?: number;
    circleId?: number;
    status?: string;
    fromDate?: string;
    toDate?: string;
  }): Observable<{
    items: AuditCalendar[];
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
      if (filters.search) params = params.set('search', filters.search);
      if (filters.societyId)
        params = params.set('societyId', filters.societyId.toString());
      if (filters.circleId)
        params = params.set('circleId', filters.circleId.toString());
      if (filters.status) params = params.set('status', filters.status);
      if (filters.fromDate) params = params.set('fromDate', filters.fromDate);
      if (filters.toDate) params = params.set('toDate', filters.toDate);
    }

    return this.http.get<{
      items: AuditCalendar[];
      totalCount: number;
      pageNumber: number;
      pageSize: number;
    }>(`${this.baseUrl}/ListForAuditOfficer`, { params });
  }

  createChangeRequest(payload: AuditCalendarChangeRequest): Observable<void> {
    return this.http.post<void>(
      `${this.baseUrl}/rows/CreateCalendarChangeRequest`,
      payload
    );
  }

  updateChangeRequestStatus(
    payload: AuditCalendarChangeRequestStatusUpdate
  ): Observable<void> {
    return this.http.post<void>(
      `${this.baseUrl}/rows/ChangeRequestStatusUpdate`,
      payload
    );
  }

  getChangeRequests(filters?: {
    page?: number;
    pageSize?: number;
    status?: string;
  }): Observable<{
    items: AuditCalendarChangeRequest[];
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
      if (filters.status) params = params.set('status', filters.status);
    }

    return this.http.get<{
      items: AuditCalendarChangeRequest[];
      totalCount: number;
      pageNumber: number;
      pageSize: number;
    }>(`${this.baseUrl}/ChangeRequestList`, { params });
  }
}
