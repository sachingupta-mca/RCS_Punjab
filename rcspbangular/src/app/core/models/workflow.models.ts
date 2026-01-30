export type WorkflowStatus =
  | 'SUBMITTED_NEW'
  | 'SUBMITTED_RESUBMIT'
  | 'PENDING_ACCOUNT_VERIFY'
  | 'PENDING_DR_REVIEW'
  | 'PENDING_AR_REVIEW'
  | 'PENDING_INSPECTOR_VERIFY'
  | 'PENDING_AR_APPROVAL'
  | 'PENDING_DR_APPROVAL'
  | 'APPROVED_PENDING_SIGNING'
  | 'APPROVED'
  | 'RETURNED_APPLICANT'
  | 'REJECTED'
  | 'AMEND_DRAFT'
  | 'AMEND_SUBMITTED'
  | 'AMEND_AR_PENDING'
  | 'AMEND_RETURNED_SOCIETY'
  | 'AMEND_APPROVED'
  | 'AMEND_REJECTED'
  | 'AC_DRAFT'
  | 'AC_SUBMITTED'
  | 'AC_PENDING_SR_AUDITOR'
  | 'AC_RETURNED_TO_INSPECTOR'
  | 'AC_PENDING_AUDIT_OFFICER'
  | 'AC_APPROVED'
  | 'AC_REJECTED';

export type WorkflowActorRole =
  | 'APPLICANT'
  | 'DEALING_HAND'
  | 'ACCOUNT_OFFICER'
  | 'DEPUTY_REGISTRAR'
  | 'ASSISTANT_REGISTRAR'
  | 'INSPECTOR'
  | 'JOINT_REGISTRAR';

export interface WorkflowDocument {
  id: string;
  name: string;
  category: string;
  status: string;
  uploadedOn: string;
  uploadedBy: string;
  downloadUrl?: string;
}

export interface WorkflowNote {
  id: string;
  createdBy: string;
  createdOn: string;
  visibility: 'internal' | 'external';
  message: string;
}

export interface WorkflowNoteRequest {
  message: string;
  visibility: WorkflowNote['visibility'];
}

export interface WorkflowStageDefinition {
  key: string;
  label: string;
  shortLabel?: string | null;
  statuses: WorkflowStatus[];
}

export interface WorkflowHistoryEvent {
  id: string;
  fromStatus: WorkflowStatus | null;
  toStatus: WorkflowStatus;
  actionBy: string;
  actionRole: WorkflowActorRole;
  remarks?: string | null;
  actionOn: string;
}

export interface WorkflowChecklistItem {
  id: string;
  label: string;
  status: 'pending' | 'verified' | 'query';
  remarks?: string;
}

export interface WorkflowMemberSnapshot {
  totalMembers: number;
  totalShareCapital: number;
}

export interface WorkflowCaseSummary {
  caseId: string;
  module: string;
  societyName: string;
  submittedOn: string;
  currentStatus: WorkflowStatus;
  forwardedBy: string;
  assignedRole: WorkflowActorRole;
  district?: string | null;
}

export interface WorkflowCaseDetail extends WorkflowCaseSummary {
  proposedSocietyName: string;
  typeOfSociety: string;
  areaOfOperations: string;
  district: string;
  applicantName: string;
  applicantMobile?: string | null;
  applicantEmail?: string | null;
  contactAddress?: string | null;
  feeAmount: number;
  feeVerified: boolean;
  memberSnapshot: WorkflowMemberSnapshot;
  documents: WorkflowDocument[];
  timeline: WorkflowHistoryEvent[];
  checklist: WorkflowChecklistItem[];
  notes: WorkflowNote[];
  workflowStages?: WorkflowStageDefinition[];
}

export interface WorkflowActionRequest {
  action: string;
  module?: string;
  remarks?: string;
  payload?: Record<string, unknown>;
}

export interface WorkflowActionResponse {
  case: WorkflowCaseDetail;
  statusMessage: string;
}

export interface WorkflowActionConfig {
  key: string;
  label: string;
  description: string;
  toStatus: WorkflowStatus;
  fromStatuses: WorkflowStatus[];
  permissionIds?: string[];
  remarksRequired?: boolean;
  requiresChecklist?: boolean;
}

export interface WorkflowChecklistUpdateRequest {
  status: WorkflowChecklistItem['status'];
  remarks?: string | null;
}

export interface WorkflowForwardFileRequest {
  forwardTo: string;
  remarks?: string;
  fileName: string;
  mimeType: string;
  fileContentBase64: string;
}

export interface WorkflowForwardFileResponse {
  referenceId: string;
  caseId: string;
  forwardTo: string;
  remarks?: string;
  storedFileName: string;
  uploadedOn: string;
}

export interface WorkflowFieldReportRequest {
  fileName: string;
  mimeType: string;
  fileContentBase64: string;
}

export interface WorkflowFieldReportResponse {
  documentId: number;
  fileName: string;
  downloadUrl: string;
  uploadedOn: string;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  totalPages?: number;
}
