import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from '../../../environments/environment';
import {
  WorkflowActionRequest,
  WorkflowActionResponse,
  WorkflowActionConfig,
  WorkflowCaseDetail,
  WorkflowCaseSummary,
  WorkflowChecklistItem,
  WorkflowChecklistUpdateRequest,
  WorkflowForwardFileRequest,
  WorkflowForwardFileResponse,
  WorkflowNote,
  WorkflowNoteRequest,
  WorkflowFieldReportRequest,
  WorkflowFieldReportResponse,
  PagedResult,
} from '../models/workflow.models';

@Injectable({ providedIn: 'root' })
export class WorkflowCasesService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = environment.rcsapiBaseUrl.replace(/\/$/, '');

  getInbox(filters?: { status?: string; role?: string; module?: string }) {
    let params = new HttpParams();
    if (filters?.status) {
      params = params.set('status', filters.status);
    }
    if (filters?.role) {
      params = params.set('role', filters.role);
    }
    if (filters?.module) {
      params = params.set('module', filters.module);
    }
    return this.http.get<WorkflowCaseSummary[]>(
      `${this.apiBase}/workflow/inbox`,
      { params },
    );
  }

  getInboxPaged(filters: {
    pageNumber: number;
    pageSize: number;
    search?: string;
    status?: string;
    role?: string;
    module?: string;
  }) {
    let params = new HttpParams()
      .set('pageNumber', filters.pageNumber)
      .set('pageSize', filters.pageSize);
    if (filters.search) {
      params = params.set('search', filters.search);
    }
    if (filters.status) {
      params = params.set('status', filters.status);
    }
    if (filters.role) {
      params = params.set('role', filters.role);
    }
    if (filters.module) {
      params = params.set('module', filters.module);
    }
    return this.http.get<PagedResult<WorkflowCaseSummary>>(
      `${this.apiBase}/workflow/inbox/paged`,
      { params },
    );
  }

  getCaseById(caseId: string) {
    return this.http.get<WorkflowCaseDetail>(
      `${this.apiBase}/workflow/cases/${caseId}`,
    );
  }

  getActionConfigs() {
    return this.http.get<WorkflowActionConfig[]>(
      `${this.apiBase}/workflow/actions`,
    );
  }

  performAction(caseId: string, request: WorkflowActionRequest) {
    return this.http.post<WorkflowActionResponse>(
      `${this.apiBase}/workflow/cases/${caseId}/actions`,
      request,
    );
  }

  getDocumentDownloadUrl(documentId: string): string {
    const encoded = encodeURIComponent(documentId);
    return `${this.apiBase}/workflow/documents/${encoded}/download`;
  }

  updateChecklistItem(
    caseId: string,
    itemId: string,
    payload: WorkflowChecklistUpdateRequest,
  ) {
    return this.http.patch<WorkflowChecklistItem>(
      `${this.apiBase}/workflow/cases/${caseId}/checklist/${itemId}`,
      payload,
    );
  }

  forwardFile(caseId: string, request: WorkflowForwardFileRequest) {
    return this.http.post<WorkflowForwardFileResponse>(
      `${this.apiBase}/workflow/cases/${caseId}/forward-file`,
      request,
    );
  }

  addNote(caseId: string, payload: WorkflowNoteRequest) {
    return this.http.post<WorkflowNote>(
      `${this.apiBase}/workflow/cases/${caseId}/notes`,
      payload,
    );
  }

  uploadFieldReport(caseId: string, request: WorkflowFieldReportRequest) {
    return this.http.post<WorkflowFieldReportResponse>(
      `${this.apiBase}/workflow/cases/${caseId}/field-report`,
      request,
    );
  }
}
