import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from '../../../environments/environment';
import {
  ApplicationCommonFieldsRequest,
  ApplicationPaymentSummaryDto,
  ApplicationRegistrationDetailV2,
  ApplicationRegistrationSummary,
  ApplicationSocietyFormDataRequest,
  ApplicationSubmissionRequest,
  ConfirmPaymentRequest,
  DocumentsAndFeeRequest,
  InitiatePaymentRequest,
  MembersUpsertRequest,
  PaymentStatusDto,
  SocietyContactDetailsRequest,
} from '../models/application-registration.models';

@Injectable({ providedIn: 'root' })
export class ApplicationRegistrationService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = environment.rcsapiBaseUrl.replace(/\/$/, '');

  // ── Queries ──────────────────────────────────────────────────────────────

  getApplicationsForApplicant(applicantUserId: string) {
    return this.http.get<ApplicationRegistrationSummary[]>(
      this.buildUrl(`/ApplicationRegistration/applicant/${applicantUserId}`),
    );
  }

  getApplicationById(applicationId: string) {
    return this.http.get<ApplicationRegistrationDetailV2>(
      this.buildUrl(`/ApplicationRegistration/${applicationId}`),
    );
  }

  // ── Legacy Step 1 (backward compat) ─────────────────────────────────────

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

  // ── v2: Step 1 – Common Details ───────────────────────────────────────────

  saveCommonFields(payload: ApplicationCommonFieldsRequest) {
    const applicationId = payload.applicationId?.trim();
    if (applicationId) {
      return this.http.put<ApplicationRegistrationSummary>(
        this.buildUrl(
          `/ApplicationRegistration/common-fields/${applicationId}`,
        ),
        payload,
      );
    }
    return this.http.post<ApplicationRegistrationSummary>(
      this.buildUrl('/ApplicationRegistration/common-fields'),
      payload,
    );
  }

  // ── v2: Step 2 – Society-Specific Form Data ──────────────────────────────

  saveSocietyFormData(payload: ApplicationSocietyFormDataRequest) {
    return this.http.put<ApplicationRegistrationSummary>(
      this.buildUrl(
        `/ApplicationRegistration/society-form-data/${payload.applicationId}`,
      ),
      payload,
    );
  }

  // ── v2: Step 3 – Members ─────────────────────────────────────────────────

  saveMembers(payload: MembersUpsertRequest) {
    return this.http.put<ApplicationRegistrationSummary>(
      this.buildUrl('/ApplicationRegistration/members'),
      payload,
    );
  }

  // ── v2: Step 4 – Documents & Fees ────────────────────────────────────────

  saveDocumentsAndFees(payload: DocumentsAndFeeRequest) {
    return this.http.put<ApplicationRegistrationSummary>(
      this.buildUrl('/ApplicationRegistration/documents-and-fees'),
      payload,
    );
  }

  // ── v2: Step 5 – Processing Fee ──────────────────────────────────────────

  initiateProcessingFee(payload: InitiatePaymentRequest) {
    const body = { ...payload, paymentType: 'PROCESSING_FEE' };
    return this.http.post<PaymentStatusDto>(
      this.buildUrl('/ApplicationRegistration/processing-fee'),
      body,
    );
  }

  // ── v2: Step 5 – Registration Fee (after DR approval) ───────────────────

  initiateRegistrationFee(payload: InitiatePaymentRequest) {
    const body = { ...payload, paymentType: 'REGISTRATION_FEE' };
    return this.http.post<PaymentStatusDto>(
      this.buildUrl('/ApplicationRegistration/registration-fee'),
      body,
    );
  }

  confirmPayment(payload: ConfirmPaymentRequest) {
    return this.http.post<PaymentStatusDto>(
      this.buildUrl('/ApplicationRegistration/confirm-payment'),
      payload,
    );
  }

  getPaymentSummary(applicationId: string) {
    return this.http.get<ApplicationPaymentSummaryDto>(
      this.buildUrl(
        `/ApplicationRegistration/${applicationId}/payment-summary`,
      ),
    );
  }

  // ── v2: Step 7 – Submit ──────────────────────────────────────────────────

  submitApplication(payload: ApplicationSubmissionRequest) {
    return this.http.post<ApplicationRegistrationSummary>(
      this.buildUrl('/ApplicationRegistration/submit'),
      payload,
    );
  }

  // ── Utilities ────────────────────────────────────────────────────────────

  deleteApplication(applicationId: string) {
    return this.http.delete<void>(
      this.buildUrl(`/ApplicationRegistration/${applicationId}`),
    );
  }

  downloadCertificate(applicationId: string) {
    return this.http.get(
      this.buildUrl(`/ApplicationRegistration/${applicationId}/certificate`),
      { responseType: 'blob' },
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
    return `${this.apiBase}${normalized}`;
  }
}
