import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from '../../../environments/environment';
import {
  SaveDraftAmendmentRequest,
  SocietyAmendment,
  SocietyAmendmentResponse,
  AmendmentDocument,
} from '../models/society-amendment.models';

@Injectable({ providedIn: 'root' })
export class SocietyAmendmentService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = environment.rcsapiBaseUrl.replace(/\/$/, '');

  saveAndExecute(payload: SaveDraftAmendmentRequest) {
    const formData = new FormData();
    if (payload.amendmentId) {
      formData.append('AmendmentId', payload.amendmentId);
    }
    formData.append('ActionCode', payload.actionCode);
    formData.append('ExistingClauseText', payload.existingClauseText);
    formData.append('ProposedClauseText', payload.proposedClauseText);
    formData.append('JustificationText', payload.justificationText);
    if (payload.generalMeetingDate) {
      formData.append('GeneralMeetingDate', payload.generalMeetingDate);
    }

    if (payload.resolutionPdf) {
      formData.append('ResolutionPdf', payload.resolutionPdf);
    }
    if (payload.noticePdf) {
      formData.append('NoticePdf', payload.noticePdf);
    }
    if (payload.amendmentPdf) {
      formData.append('AmendmentPdf', payload.amendmentPdf);
    }
    if (payload.rule10Certificate) {
      formData.append('Rule10Certificate', payload.rule10Certificate);
    }

    return this.http.post<SocietyAmendmentResponse>(
      this.buildUrl('/society-amendments/save'),
      formData,
    );
  }

  getById(amendmentId: string) {
    return this.http.get<SocietyAmendment>(
      this.buildUrl(`/society-amendments/${amendmentId}`),
    );
  }

  getBySociety(societyId: string) {
    return this.http.get<SocietyAmendment[]>(
      this.buildUrl(`/society-amendments/by-society/${societyId}`),
    );
  }

  getDocuments(amendmentId: string) {
    return this.http.get<AmendmentDocument[]>(
      this.buildUrl(`/society-amendments/${amendmentId}/documents`),
    );
  }

  getMyAmendments() {
    return this.http.get<SocietyAmendmentResponse[]>(
      this.buildUrl('/society-amendments/my-amendments'),
    );
  }

  getDocumentUrl(amendmentId: string, documentType: string): string {
    return this.buildUrl(
      `/society-amendments/documents/${amendmentId}/${documentType}/view`,
    );
  }

  private buildUrl(path: string): string {
    const normalized = path.startsWith('/') ? path : `/${path}`;
    console.log('apis    == ' + `${this.apiBase}${normalized}`);
    return `${this.apiBase}${normalized}`;
  }
}
