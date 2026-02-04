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

export interface DisputeCaseRegistration {
  courtLevel: CourtLevel;
  disputeCategory: DisputeCategory;
  disputeType: DisputeType;
  petitionerDetails: any; // Using any as per backend DTO
  respondentDetails: any; // Using any as per backend DTO
  subject?: string;
  descriptionOfDispute: string;
  causeOfAction: string;
  reliefClaimed: string;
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
  file: File;
  documentTypeId?: number;
}
