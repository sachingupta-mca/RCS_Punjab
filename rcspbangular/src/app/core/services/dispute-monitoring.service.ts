import { inject, Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

export interface DisputeInboxItem {
  caseId: string;
  caseNumber: string;
  subject: string;
  petitionerName: string;
  respondentName: string;
  filingDate: string;
  status: string;
  courtLevel: string;
}

export interface DisputeCauselistItem {
  hearingId: string;
  caseId: string;
  caseNumber: string;
  subject: string;
  hearingDate: string;
  hearingTime?: string;
  petitionerName: string;
  respondentName: string;
  status: string;
}

export interface DisputeStatistics {
  totalPending: number;
  totalDisposed: number;
  totalFiled: number;
  todaysHearings: number;
  courtLevel: string;
}

export interface DisputeOverwatchCourt {
  courtLevel: string;
  courtName: string;
  pendingCases: number;
  disposedCases: number;
  newFilings: number;
}

export interface CreateHearingRequest {
  caseId: string;
  hearingDate: string;
  hearingTime?: string;
  internalNotes?: string;
}

export interface UpdateHearingRequest {
  hearingId: string;
  proceedings?: string;
  internalNotes?: string;
  nextHearingDate?: string;
  nextHearingTime?: string;
  partiesAttended?: string;
  isFinalHearing?: boolean;
  isExParte?: boolean;
  status: string;
}

export interface DisputeHearing {
  hearingId: string;
  caseId: string;
  hearingDate: string;
  hearingTime?: string;
  proceedings?: string;
  internalNotes?: string;
  nextHearingDate?: string;
  partiesAttended?: string;
  isFinalHearing?: boolean;
  status: string;
  conductedBy?: string;
  createdOn: string;
}

export interface PaginatedResult<T> {
  items: T[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
}

@Injectable({
  providedIn: 'root',
})
export class DisputeMonitoringService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = environment.rcsapiBaseUrl.replace(/\/$/, '');

  getInbox(
    status: string = 'FILED',
    page: number = 1,
    pageSize: number = 10,
    search: string = '',
  ): Observable<PaginatedResult<DisputeInboxItem>> {
    let params = new HttpParams()
      .set('status', status)
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());

    if (search) {
      params = params.set('search', search);
    }

    return this.http.get<PaginatedResult<DisputeInboxItem>>(
      `${this.apiBase}/DisputeMonitoring/inbox`,
      {
        params,
      },
    );
  }

  trackCasePublic(caseNumber: string): Observable<any> {
    const params = new HttpParams().set('caseNumber', caseNumber);
    return this.http.get<any>(`${this.apiBase}/PublicDispute/track`, {
      params,
    });
  }

  getCauselist(date?: string): Observable<DisputeCauselistItem[]> {
    let params = new HttpParams();
    console.log(date);
    if (date) {
      params = params.set('date', date);
    }
    return this.http.get<DisputeCauselistItem[]>(
      `${this.apiBase}/DisputeMonitoring/causelist`,
      {
        params,
      },
    );
  }

  getStatistics(): Observable<DisputeStatistics> {
    return this.http.get<DisputeStatistics>(
      `${this.apiBase}/DisputeMonitoring/statistics`,
    );
  }

  getOverwatch(): Observable<DisputeOverwatchCourt[]> {
    return this.http.get<DisputeOverwatchCourt[]>(
      `${this.apiBase}/DisputeMonitoring/overwatch`,
    );
  }

  createHearing(request: CreateHearingRequest): Observable<DisputeHearing> {
    return this.http.post<DisputeHearing>(
      `${this.apiBase}/DisputeMonitoring/hearings`,
      request,
    );
  }

  updateHearing(request: UpdateHearingRequest): Observable<DisputeHearing> {
    return this.http.put<DisputeHearing>(
      `${this.apiBase}/DisputeMonitoring/hearings`,
      request,
    );
  }

  generateSummons(caseId: string, hearingId: string): Observable<boolean> {
    const params = new HttpParams().set('caseId', caseId);
    return this.http.post<boolean>(
      `${this.apiBase}/DisputeMonitoring/hearings/${hearingId}/summons`,
      {},
      { params },
    );
  }

  getHearingById(hearingId: string): Observable<DisputeHearing> {
    return this.http.get<DisputeHearing>(
      `${this.apiBase}/DisputeMonitoring/hearings/${hearingId}`,
    );
  }

  getHearingsByCaseId(caseId: string): Observable<DisputeHearing[]> {
    const params = new HttpParams().set('caseId', caseId);
    return this.http.get<DisputeHearing[]>(
      `${this.apiBase}/DisputeMonitoring/hearings`,
      { params },
    );
  }
  getUpcomingHearings(): Observable<DisputeCauselistItem[]> {
    return this.http.get<DisputeCauselistItem[]>(
      `${this.apiBase}/DisputeMonitoring/hearings/upcoming`,
    );
  }

  getCaseDetails(caseId: string): Observable<any> {
    return this.http.get<any>(
      `${this.apiBase}/DisputeMonitoring/case/${caseId}/details`,
    );
  }
}
