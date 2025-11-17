export enum ApplicationRegistrationStatus {
  Draft = 1,
  Submitted = 2,
  Approved = 3,
  Rejected = 4
}

export interface ApplicationRegistrationSummary {
  applicationId: string;
  applicationNumber: string;
  statusId: number;
  statusName: string;
  createdOn: string;
  submittedOn?: string | null;
}

export interface SocietyContactDetails {
  proposedSocietyName: string;
  typeOfSocietyId: number;
  typeOfSocietyName: string;
  areaOfOperations: string;
  districtId: number;
  districtName: string;
  primaryContactPersonName: string;
  contactMobile: string;
  societyEmail: string;
  proposedRegisteredAddress: string;
  pinCode: string;
}

export interface MemberDetail {
  memberId: string;
  applicationId: string;
  fullName: string;
  aadhaar: string;
  fullAddress: string;
  shareCapital: number;
  designationId: number;
  designationName: string;
  createdOn: string;
  createdBy: string;
}

export interface DocumentUpload {
  documentId: string;
  applicationId: string;
  documentTypeId: number;
  documentTypeName: string;
  originalFileName: string;
  storagePath: string;
  fileSizeBytes: number;
  uploadedOn: string;
  uploadedBy: string;
}

export interface FeeDetail {
  totalMembers: number;
  shareCapital: number;
  estimatedRegistrationFee: number;
  calculatedRegistrationFee: number;
}

export interface ApplicationRegistrationDetail extends ApplicationRegistrationSummary {
  societyContactDetails?: SocietyContactDetails | null;
  members: MemberDetail[];
  documents: DocumentUpload[];
  feeDetail?: FeeDetail | null;
}

export interface RegistrationMemberInput {
  id: string;
  name: string;
  aadhaar: string;
  address?: string;
  designation: string;
  shareCapital: number;
}

export interface RegistrationDocumentInput {
  key: string;
  name: string;
  type: string;
  status: 'Pending' | 'Uploaded';
  url?: string;
}

export interface RegistrationApplicationDraft {
  proposedSocietyName: string;
  sector: string;
  district: string;
  areaOfOperations: string[];
  officeAddress: string;
  pinCode: string;
  contactEmail: string;
  contactMobile: string;
  primaryContactPerson: string;
  members: RegistrationMemberInput[];
  documents: Record<string, RegistrationDocumentInput | null>;
}
