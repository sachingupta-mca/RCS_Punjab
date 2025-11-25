import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from '../../../environments/environment';
import { delay, of } from 'rxjs';
import {
  ApplicationRegistrationDetail,
  ApplicationRegistrationStatus,
  ApplicationRegistrationSummary,
  RegistrationApplicationDraft,
} from '../models/application-registration.models';

@Injectable({ providedIn: 'root' })
export class ApplicationRegistrationService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = environment.apiBaseUrl.replace(/\/$/, '');

  getApplicationsForApplicant(applicantUserId: string) {
    return this.http.get<ApplicationRegistrationSummary[]>(
      this.buildUrl(`/ApplicationRegistration/applicant/${applicantUserId}`)
    );
  }

  getApplicationById(applicationId: string) {
    return this.http.get<ApplicationRegistrationDetail>(
      this.buildUrl(`/ApplicationRegistration/${applicationId}`)
    );
  }

  createDraftApplication(payload: RegistrationApplicationDraft) {
    // TODO: Replace this mocked response with a real API call when the backend endpoint is available.
    const applicationId =
      typeof crypto !== 'undefined' && 'randomUUID' in crypto
        ? crypto.randomUUID()
        : `app-${Date.now()}`;
    const response: ApplicationRegistrationSummary = {
      applicationId,
      applicationNumber: `TMP-${Math.floor(Math.random() * 900000 + 100000)}`,
      statusId: ApplicationRegistrationStatus.Draft,
      statusName: 'Draft Saved',
      createdOn: new Date().toISOString(),
      submittedOn: null,
    };

    console.info('Simulated registration payload', payload);
    return of(response).pipe(delay(900));
  }

  private buildUrl(path: string): string {
    const normalized = path.startsWith('/') ? path : `/${path}`;
    return `${this.apiBase}${normalized}`;
  }
}
