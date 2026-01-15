import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import {
  Observable,
  catchError,
  forkJoin,
  map,
  of,
  switchMap,
  throwError,
} from 'rxjs';

import { environment } from '../../../environments/environment';
import { RegistrationApplication } from '../models/registration-application.models';
import {
  ApplicationRegistrationDetail,
  ApplicationRegistrationSummary,
  ApplicationRegistrationStatus,
  PagedResult,
  isDraftLikeStatus,
} from '../models/application-registration.models';
import { AuthService } from './auth.service';

@Injectable({ providedIn: 'root' })
export class RegistrationService {
  private readonly http = inject(HttpClient);
  private readonly authService = inject(AuthService);
  private readonly apiBase = environment.rcsapiBaseUrl.replace(/\/$/, '');

  getMyApplications(): Observable<RegistrationApplication[]> {
    const applicantUserId = this.authService.userId;
    if (!applicantUserId) {
      return throwError(() => new Error('Please log in to view applications.'));
    }

    return this.http
      .get<ApplicationRegistrationSummary[]>(
        `${this.apiBase}/ApplicationRegistration/applicant/${applicantUserId}`
      )
      .pipe(
        switchMap((summaries) => {
          if (!summaries?.length) {
            return of<RegistrationApplication[]>([]);
          }

          const detailRequests = summaries.map((summary) =>
            this.http
              .get<ApplicationRegistrationDetail>(
                `${this.apiBase}/ApplicationRegistration/${summary.applicationId}`
              )
              .pipe(
                map((detail) => this.composeApplication(summary, detail)),
                catchError(() =>
                  of(this.composeApplication(summary, null))
                )
              )
          );

          return forkJoin(detailRequests);
        })
      );
  }

  getMyApplicationsPaged(params: {
    pageNumber: number;
    pageSize: number;
    search?: string;
  }): Observable<PagedResult<RegistrationApplication>> {
    const applicantUserId = this.authService.userId;
    if (!applicantUserId) {
      return throwError(() => new Error('Please log in to view applications.'));
    }

    let query = new HttpParams()
      .set('pageNumber', params.pageNumber)
      .set('pageSize', params.pageSize);
    const search = params.search?.trim();
    if (search) {
      query = query.set('search', search);
    }

    return this.http
      .get<PagedResult<ApplicationRegistrationSummary>>(
        `${this.apiBase}/ApplicationRegistration/applicant/${applicantUserId}/paged`,
        { params: query }
      )
      .pipe(
        switchMap((paged) => {
          const summaries = paged.items ?? [];
          if (!summaries.length) {
            return of<PagedResult<RegistrationApplication>>({
              items: [],
              totalCount: paged.totalCount ?? 0,
              pageNumber: paged.pageNumber ?? params.pageNumber,
              pageSize: paged.pageSize ?? params.pageSize,
              totalPages: paged.totalPages,
            });
          }

          const detailRequests = summaries.map((summary) =>
            this.http
              .get<ApplicationRegistrationDetail>(
                `${this.apiBase}/ApplicationRegistration/${summary.applicationId}`
              )
              .pipe(
                map((detail) => this.composeApplication(summary, detail)),
                catchError(() =>
                  of(this.composeApplication(summary, null))
                )
              )
          );

          return forkJoin(detailRequests).pipe(
            map((applications) => ({
              items: applications,
              totalCount: paged.totalCount ?? applications.length,
              pageNumber: paged.pageNumber ?? params.pageNumber,
              pageSize: paged.pageSize ?? params.pageSize,
              totalPages: paged.totalPages,
            }))
          );
        })
      );
  }

  private composeApplication(
    summary: ApplicationRegistrationSummary,
    detail: ApplicationRegistrationDetail | null
  ): RegistrationApplication {
    const contact = detail?.societyContactDetails;
    const displayId = summary.applicationNumber || summary.applicationId;
    const societyName = contact?.proposedSocietyName || 'Not Provided';
    const type = contact?.typeOfSocietyName || 'Not Specified';
    const submittedOn = summary.submittedOn || summary.createdOn;
    const lastUpdatedOn =
      this.latestDocumentDate(detail) ||
      this.latestMemberDate(detail) ||
      summary.createdOn;

    return {
      applicationId: displayId,
      societyName,
      type,
      submittedOn,
      lastUpdatedOn,
      status: this.mapStatus(summary),
      backendId: summary.applicationId,
    };
  }

  private latestDocumentDate(
    detail: ApplicationRegistrationDetail | null
  ): string | undefined {
    if (!detail?.documents?.length) {
      return undefined;
    }
    return detail.documents[detail.documents.length - 1].uploadedOn;
  }

  private latestMemberDate(
    detail: ApplicationRegistrationDetail | null
  ): string | undefined {
    if (!detail?.members?.length) {
      return undefined;
    }
    return detail.members[detail.members.length - 1].createdOn;
  }

  private mapStatus(
    summary: ApplicationRegistrationSummary
  ): RegistrationApplication['status'] {
    const normalized = summary.statusName?.toLowerCase() ?? '';

    if (summary.statusId === ApplicationRegistrationStatus.Approved) {
      return 'APPROVED';
    }

    if (
      summary.statusId === ApplicationRegistrationStatus.Rejected ||
      normalized.includes('query') ||
      normalized.includes('clarification')
    ) {
      return 'QUERY_RAISED';
    }

    if (
      isDraftLikeStatus(
        summary.statusId,
        summary.statusName,
        summary.workflowStatus,
        summary.workflowStatusName,
        summary.currentWorkflowStatus,
        summary.currentStatus,
        summary.status
      )
    ) {
      return 'DRAFT';
    }

    return 'SUBMITTED';
  }
}
