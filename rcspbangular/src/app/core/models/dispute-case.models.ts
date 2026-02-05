export enum CourtLevel {
  AR = 'AR',
  DR = 'DR',
  JR = 'JR',
  RCS = 'RCS',
  ACS = 'ACS',
}

export enum DisputeCategory {
  New = 'New',
  Review = 'Review',
}

export enum DisputeType {
  Monetary = 'Monetary',
  Election = 'Election',
  Management = 'Management',
  Other = 'Other',
}

export interface DisputeCaseDetails {
  caseId?: string;
  courtLevel: CourtLevel;
  disputeCategory: DisputeCategory;
  disputeType: DisputeType;
  applicantUserId?: string;
}

export interface DisputeCasePartyDetails {
  caseId: string;
  petitionerDetails: any;
  respondentDetails: any;
}

export interface DisputeCaseParticulars {
  caseId: string;
  subject?: string;
  descriptionOfDispute: string;
  causeOfAction: string;
  reliefClaimed: string;
  listOfDocumentsReliedUpon?: string;
}

export interface DisputeCaseSubmission {
  caseId: string;
  isVerified: boolean;
}

export interface DisputeCaseRegistration {
  caseId?: string;
  caseNumber?: string;
  status?: string; // Status of the case e.g. DRAFT, SUBMITTED
  createdOn?: string;
  // Kept for backward compatibility or if needed for view mapping
  courtLevel: CourtLevel;
  disputeCategory: DisputeCategory;
  disputeType: DisputeType;
  petitionerDetails: any;
  respondentDetails: any;
  subject?: string;
  descriptionOfDispute: string;
  causeOfAction: string;
  reliefClaimed: string;
  listOfDocumentsReliedUpon?: string;
  isVerified: boolean;
  applicantUserId?: string;
}

export interface DisputeCaseSummary {
  caseId: string;
  caseNumber?: string;
  status: string;
  courtLevel?: string;
  subject?: string;
  createdOn: string;
}

export interface DisputeDocumentUpload {
  key: string;
  name: string;
  type: string;
  status: 'Uploaded' | 'Pending';
  sizeBytes: number;
  file?: File;
  documentId: string | null;
  documentTypeId: number | null;
  storagePath: string | null;
  url: string | null;
}

export type DisputeDocumentRequirement = {
  key: string;
  label: string;
  helper?: string;
  required?: boolean;
  documentTypeId: number;
};
