export enum ApplicationRegistrationStatus {
  Draft = 1,
  Submitted = 2,
  Approved = 3,
  Rejected = 4,
}

export interface ApplicationRegistrationSummary {
  applicationId: string;
  applicationNumber: string;
  statusId: number;
  statusName: string;
  workflowStatus?: string | null;
  workflowStatusName?: string | null;
  currentWorkflowStatus?: string | null;
  currentStatus?: string | null;
  status?: string | null;
  latestReturnRemarks?: string | null;
  createdOn: string;
  submittedOn?: string | null;
}

export interface SocietyContactDetails {
  proposedSocietyName: string;
  typeOfSocietyId: number;
  typeOfSocietyName: string;
  applicableActId: number;
  applicableActName: string;
  areaOfOperations: string;
  districtId: number;
  blockId: number;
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
  fathersName?: string;
  age?: number;
  occupation?: string;
  gender?: string;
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

export interface SocietyMaster {
  societyId: string;
  applicationId: string;
  societyName: string;
  registrationNumber: string;
  registrationDate: string;
  status: string;
  registeredAddress: string;
  areaOfOperations: string;
  typeOfSocietyId: number;
  applicableActId: number;
  districtId: number;
  blockId: number;
  certificateNumber?: string | null;
  certificatePath?: string | null;
  certificateIssuedOn?: string | null;
  certificateIssuedBy?: string | null;
  createdOn: string;
}

export interface ApplicationRegistrationDetail extends ApplicationRegistrationSummary {
  societyContactDetails?: SocietyContactDetails | null;
  societyDetails?: SocietyMaster | null;
  members: MemberDetail[];
  documents: DocumentUpload[];
  feeDetail?: FeeDetail | null;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  totalPages?: number;
}

export interface SocietyContactDetailsRequest {
  applicationId?: string | null;
  applicantUserId: string;
  createdByUserId: string;
  proposedSocietyName: string;
  typeOfSocietyId: number;
  applicableActId: number;
  areaOfOperations: string;
  districtId: number;
  blockId: number;
  primaryContactPersonName: string;
  contactMobile: string;
  societyEmail: string;
  proposedRegisteredAddress: string;
  pinCode: string;
}

export interface MemberDetailRequest {
  memberId?: string | null;
  fullName: string;
  aadhaar: string;
  fullAddress?: string | null;
  shareCapital: number;
  designationId: number;
  fathersName?: string;
  age?: number;
  occupation?: string;
  gender?: string;
}

export interface MembersUpsertRequest {
  applicationId: string;
  updatedByUserId: string;
  members: MemberDetailRequest[];
  memberCsvFileUrl?: string | null;
}

export interface DocumentUploadRequest {
  documentId?: string | null;
  documentTypeId: number;
  originalFileName: string;
  storagePath: string;
  fileSizeBytes: number;
}

export interface FeeDetailRequest {
  totalMembers: number;
  shareCapital: number;
  estimatedRegistrationFee: number;
  calculatedRegistrationFee: number;
}

export interface DocumentsAndFeeRequest {
  applicationId: string;
  updatedByUserId: string;
  documents: DocumentUploadRequest[];
  feeDetail: FeeDetailRequest;
}

export interface ApplicationSubmissionRequest {
  applicationId: string;
  submittedByUserId: string;
  remarks?: string | null;
}

export interface RegistrationMemberInput {
  id: string;
  name: string;
  aadhaar: string;
  address?: string;
  designationId?: number;
  designation: string;
  shareCapital: number;
  fathersName?: string;
  age?: number;
  occupation?: string;
  gender?: string;
}

export interface RegistrationDocumentInput {
  key: string;
  name: string;
  type: string;
  status: 'Pending' | 'Uploaded';
  url?: string | null;
  sizeBytes?: number | null;
  documentId?: string | null;
  documentTypeId?: number | null;
  storagePath?: string | null;
  file?: File;
}

export interface RegistrationApplicationDraft {
  proposedSocietyName: string;
  sector: string;
  district: string;
  blockId: string;
  areaOfOperations: string[];
  officeAddress: string;
  pinCode: string;
  contactEmail: string;
  contactMobile: string;
  primaryContactPerson: string;
  members: RegistrationMemberInput[];
  documents: Record<string, RegistrationDocumentInput | null>;
}

export function isReturnedToApplicantStatus(
  statusName?: string | null,
): boolean {
  const normalized = statusName?.toUpperCase() ?? '';
  return normalized.includes('RETURN');
}

export function isDraftLikeStatus(
  statusId?: number | null,
  ...statusLabels: (string | null | undefined)[]
): boolean {
  if (statusId === ApplicationRegistrationStatus.Draft) {
    return true;
  }
  return statusLabels.some((label) => isReturnedToApplicantStatus(label));
}
