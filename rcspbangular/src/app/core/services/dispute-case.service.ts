import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  DisputeCaseRegistration,
  DisputeCaseSummary,
  DisputeDocumentUpload,
} from '../models/dispute-case.models';

@Injectable({ providedIn: 'root' })
export class DisputeCaseService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = environment.rcsapiBaseUrl.replace(/\/$/, '');

  saveCaseDetails(payload: any): Observable<any> {
    return this.http.post<any>(
      `${this.apiBase}/DisputeCases/case-details`,
      payload,
    );
  }

  savePartyDetails(payload: any): Observable<any> {
    return this.http.put<any>(
      `${this.apiBase}/DisputeCases/party-details`,
      payload,
    );
  }

  saveParticulars(payload: any): Observable<any> {
    return this.http.put<any>(
      `${this.apiBase}/DisputeCases/particulars`,
      payload,
    );
  }

  submitCase(payload: any): Observable<any> {
    return this.http.post<any>(`${this.apiBase}/DisputeCases/submit`, payload);
  }

  getMyDisputes(): Observable<DisputeCaseSummary[]> {
    return this.http.get<DisputeCaseSummary[]>(
      `${this.apiBase}/DisputeCases/my-disputes`,
    );
  }

  getCaseById(caseId: string): Observable<DisputeCaseRegistration> {
    return this.http.get<DisputeCaseRegistration>(
      `${this.apiBase}/DisputeCases/${caseId}`,
    );
  }

  initiatePayment(caseId: string, returnUrl: string): Observable<any> {
    const params = new HttpParams().set('returnUrl', returnUrl);
    return this.http.post<any>(
      `${this.apiBase}/DisputeCases/${caseId}/initiate-payment`,
      {},
      { params },
    );
  }

  verifyPayment(caseId: string, paymentData: any): Observable<any> {
    return this.http.post<any>(
      `${this.apiBase}/DisputeCases/${caseId}/verify-payment`,
      paymentData,
    );
  }

  uploadDocument(
    caseId: string,
    payload: DisputeDocumentUpload,
  ): Observable<any> {
    const formData = new FormData();
    if (payload.file) {
      formData.append('File', payload.file);
    }
    if (payload.documentTypeId) {
      formData.append('DocumentTypeId', payload.documentTypeId.toString());
    }

    return this.http.post<any>(
      `${this.apiBase}/DisputeCases/${caseId}/documents`,
      formData,
    );
  }

  getDocuments(caseId: string): Observable<any> {
    return this.http.get<any>(
      `${this.apiBase}/DisputeCases/${caseId}/documents`,
    );
  }

  deleteCase(caseId: string): Observable<any> {
    return this.http.delete<any>(`${this.apiBase}/DisputeCases/${caseId}`);
  }
}
