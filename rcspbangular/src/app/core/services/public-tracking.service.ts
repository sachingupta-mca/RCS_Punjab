import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

export interface PublicCaseDetails {
  caseNumber: string;
  status: string;
  subject: string;
  petitionerName: string;
  respondentName: string;
  filingDate?: string;
  nextHearingDate?: string;
  hearings: HearingRecord[];
  finalOrderPath?: string;
}

export interface HearingRecord {
  hearingDate: string;
  proceedings?: string;
  nextHearingDate?: string;
}

@Injectable({
  providedIn: 'root',
})
export class PublicTrackingService {
  private readonly apiUrl = `${environment.apiBaseUrl}/PublicDispute`;

  constructor(private http: HttpClient) {}

  trackCase(caseNumber: string): Observable<PublicCaseDetails> {
    return this.http.get<PublicCaseDetails>(
      `${this.apiUrl}/track/${encodeURIComponent(caseNumber)}`,
    );
  }
}
