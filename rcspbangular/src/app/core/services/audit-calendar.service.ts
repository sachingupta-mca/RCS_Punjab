import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  AuditCalendar,
  AuditCalendarCreateRequest,
  AuditCalendarStatusUpdate,
} from '../models/audit-module.models';

@Injectable({
  providedIn: 'root',
})
export class AuditCalendarService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.rcsapiBaseUrl}/AuditCalendarManagement`;

  getCalendarList(filters?: {
    page?: number;
    pageSize?: number;
    search?: string;
    societyId?: string;
    blockId?: number;
    srAuditorStatus?: string;
    auditOfficerStatus?: string;
    fromDate?: string;
    toDate?: string;
    status?: string;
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
        params = params.set('societyId', filters.societyId);
      if (filters.blockId)
        params = params.set('blockId', filters.blockId.toString());
      if (filters.srAuditorStatus)
        params = params.set('SrAuditorstatus', filters.srAuditorStatus);
      if (filters.auditOfficerStatus)
        params = params.set('AuditOfficerStatus', filters.auditOfficerStatus);
      if (filters.fromDate) params = params.set('fromDate', filters.fromDate);
      if (filters.toDate) params = params.set('toDate', filters.toDate);
    }

    return this.http.get<{
      items: AuditCalendar[];
      totalCount: number;
      pageNumber: number;
      pageSize: number;
    }>(`${this.baseUrl}/list/paged`, { params });
  }

  getApprovedListForInspector(userId: string): Observable<AuditCalendar[]> {
    return this.http.get<AuditCalendar[]>(
      `${this.baseUrl}/audit-inspector/${userId}/approved`
    )
  }

  createCalendar(
    data: AuditCalendarCreateRequest,
    userId: string,
  ): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/rows/Create`, {
      userId,
      societyId: data.societyId,
      blockId: data.blockId,
      financialYear: data.financialYear,
      ScheduledMonth: data.scheduledMonth,
      actualAuditDate: data.actualAuditDate,
      actionCode : data.actionCode
    });
  }

  updateCalendar(
    calendarId: number,
    data: AuditCalendarCreateRequest,
    userId: string,
  ): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/rows/update/${calendarId}`, {
      calendarId,
      userId,
      societyId: data.societyId,
      blockId: data.blockId,
      financialYear: data.financialYear,
      ScheduledMonth: data.scheduledMonth,
      actualAuditDate: data.actualAuditDate,
      actionCode : data.actionCode
    });
  }

  updateSrAuditorStatus(data: AuditCalendarStatusUpdate): Observable<void> {
    return this.http.post<void>(
      `${this.baseUrl}/rows/SrAuditorStatusUpdate`,
      data,
    );
  }

  updateAuditOfficerStatus(data: AuditCalendarStatusUpdate): Observable<void> {
    return this.http.post<void>(
      `${this.baseUrl}/rows/AuditOfficerStatusUpdate`,
      data,
    );
  }

  updateReportType(
    calendarId: number,
    userId: string,
    reportType: string,
  ): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/rows/SrAuditorUpdateReport`, {
      calendarId,
      userId,
      reportType,
    });
  }

  updateReportTypeByAuditOfficer(
    calendarId: number,
    userId: string,
    reportType: string,
  ): Observable<void> {
    return this.http.post<void>(
      `${this.baseUrl}/rows/AuditOfficerUpdateReport`,
      {
        calendarId,
        userId,
        reportType,
      },
    );
  }

  deleteCalendar(calendarId: number): Observable<void> {
    return this.http.delete<void>(
      `${this.baseUrl}/rows/${calendarId}/Delete`,
      {},
    );
  }
}
