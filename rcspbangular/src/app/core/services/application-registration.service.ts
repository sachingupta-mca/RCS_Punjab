import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from '../../../environments/environment';
import {
  ApplicationRegistrationDetail,
  ApplicationRegistrationSummary,
  ApplicationSubmissionRequest,
  DocumentsAndFeeRequest,
  MembersUpsertRequest,
  SocietyContactDetailsRequest,
} from '../models/application-registration.models';

@Injectable({ providedIn: 'root' })
export class ApplicationRegistrationService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = environment.rcsapiBaseUrl.replace(/\/$/, '');

  getApplicationsForApplicant(applicantUserId: string) {
    return this.http.get<ApplicationRegistrationSummary[]>(
      this.buildUrl(`/ApplicationRegistration/applicant/${applicantUserId}`),
    );
  }

  getApplicationById(applicationId: string) {
    return this.http.get<ApplicationRegistrationDetail>(
      this.buildUrl(`/ApplicationRegistration/${applicationId}`),
    );
  }

  saveSocietyContactDetails(payload: SocietyContactDetailsRequest) {
    const applicationId = payload.applicationId?.trim();
    if (applicationId) {
      return this.http.put<ApplicationRegistrationSummary>(
        this.buildUrl(
          `/ApplicationRegistration/society-contact-details/${applicationId}`,
        ),
        payload,
      );
    }

    return this.http.post<ApplicationRegistrationSummary>(
      this.buildUrl('/ApplicationRegistration/society-contact-details'),
      payload,
    );
  }

  saveMembers(payload: MembersUpsertRequest) {
    return this.http.put<ApplicationRegistrationSummary>(
      this.buildUrl('/ApplicationRegistration/members'),
      payload,
    );
  }

  saveDocumentsAndFees(payload: DocumentsAndFeeRequest) {
    return this.http.put<ApplicationRegistrationSummary>(
      this.buildUrl('/ApplicationRegistration/documents-and-fees'),
      payload,
    );
  }

  submitApplication(payload: ApplicationSubmissionRequest) {
    return this.http.post<ApplicationRegistrationSummary>(
      this.buildUrl('/ApplicationRegistration/submit'),
      payload,
    );
  }

  deleteApplication(applicationId: string) {
    return this.http.delete<void>(
      this.buildUrl(`/ApplicationRegistration/${applicationId}`),
    );
  }
  downloadCertificate(applicationId: string) {
    return this.http.get(
      this.buildUrl(`/ApplicationRegistration/${applicationId}/certificate`),
      {
        responseType: 'blob',
      },
    );
  }

  uploadDocument(
    applicationId: string,
    userId: string,
    documentTypeId: number,
    file: File,
    documentId?: string | null,
  ) {
    const formData = new FormData();
    formData.append('File', file);
    formData.append('DocumentTypeId', documentTypeId.toString());
    formData.append('UploadedByUserId', userId);
    if (documentId) {
      formData.append('DocumentId', documentId);
    }

    return this.http.post<any>(
      this.buildUrl(`/registrations/${applicationId}/documents`),
      formData,
    );
  }

  private buildUrl(path: string): string {
    const normalized = path.startsWith('/') ? path : `/${path}`;
    console.log('apis    == ' + `${this.apiBase}${normalized}`);
    return `${this.apiBase}${normalized}`;
  }
}
