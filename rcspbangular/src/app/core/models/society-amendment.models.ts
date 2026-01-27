export interface SocietyAmendment {
  amendmentId: string;
  societyId: string;
  existingClauseText: string;
  proposedClauseText: string;
  justificationText: string;
  generalMeetingDate: string; // ISO Date
  isModelByeLawAdoption: boolean;
  status: string;
  isLocked: boolean;
  createdBy: string;
  createdAt: string;
  updatedBy?: string;
  updatedAt?: string;
  submittedAt?: string;
}

export interface SaveDraftAmendmentRequest {
  amendmentId?: string;
  actionCode: string; // "SAVE" | "AMEND_SUBMIT"
  existingClauseText: string;
  proposedClauseText: string;
  justificationText: string;
  generalMeetingDate: string;
  resolutionPdf?: File;
  noticePdf?: File;
  amendmentPdf?: File;
  rule10Certificate?: File;
}

export interface SocietyAmendmentResponse {
  amendmentId: string;
  action: string;
}

export interface AmendmentDocument {
  documentId: string;
  amendmentId: string;
  documentType: string;
  originalFileName: string;
  fileSizeBytes: number;
  storagePath: string;
  uploadedAt: string;
}
