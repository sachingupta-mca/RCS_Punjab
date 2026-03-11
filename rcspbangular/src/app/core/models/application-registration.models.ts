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
  aadhaar?: string | null;
  fullAddress?: string | null;
  shareCapital: number;
  designationId: number;
  fathersName?: string;
  age?: number;
  occupation?: string;
  gender?: string;
  photoUrl?: string | null;
  signatureUrl?: string | null;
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
  aadhaar?: string | null;
  address?: string;
  designationId?: number;
  designation: string;
  shareCapital: number;
  fathersName?: string;
  age?: number;
  occupation?: string;
  gender?: string;
  category?: string;
  photoFile?: File | null;
  signatureFile?: File | null;
  photoUrl?: string | null;
  signatureUrl?: string | null;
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

// ══════════════════════════════════════════════════════════════════════════════
// v2 – 7-Step Registration Interfaces
// ══════════════════════════════════════════════════════════════════════════════

/** Step 1: 50 NCD common Details */
export interface ApplicationCommonFieldsRequest {
  applicationId?: string | null;
  applicantUserId: string;
  updatedByUserId: string;

  cooperativeSocietyName?: string | null;
  localLangaugeSocietyName?: string | null;
  registrationAuthoritieId?: number | null;
  referenceYear?: number | null;
  dateRegistration?: string | null;
  registrationNumber?: string | null;
  cooperativeSocietyTypeId?: number | null;
  areaOfOperationId?: number | null;
  waterBodyTypeId?: number | null;
  sectorOfOperationType?: number | null;
  sectorOfOperation?: number | null;
  functionalStatus?: number | null;
  locationOfHeadQuarter?: number | null;
  stateCode?: number | null;
  districtCode?: number | null;
  blockCode?: number | null;
  gramPanchayatCode?: number | null;
  isCoastal?: number | null;
  villageCode?: number | null;
  urbanLocalBodyTypeCode?: number | null;
  urbanLocalBodyCode?: number | null;
  localityWardCode?: number | null;
  pincode?: number | null;
  fullAddress?: string | null;
  contactPerson?: string | null;
  designation?: number | null;
  mobile?: string | null;
  landline?: string | null;
  email?: string | null;
  membersOfSociety?: number | null;
  financialAudit?: number | null;
  auditCompleteYear?: number | null;
  categoryAudit?: number | null;
  isProfitMaking?: number | null;
  annualTurnover?: number | null;
  annualLoss?: number | null;
  isDividendPaid?: number | null;
  dividendRate?: number | null;
  operationAreaLocation?: number | null;
  bankType?: string | null;
  cooperativeSocietyBankId?: string | null;
  otherBank?: string | null;
  cooperativeId?: string | null;
  pacsId?: string | null;
  panNo?: string | null;
  gstNo?: string | null;
  howManyBranches?: number | null;
  fullTimeSecretary?: string | null;
  mobileNumberOfSecretary?: string | null;
  alternateContactNoForPacs?: string | null;
  isAffiliatedUnion?: number | null;
  affiliatedUnionLevel?: string | null;
  affiliatedUnionName?: string | null;
  memberMaleGeneral?: number | null;
  memberMaleSc?: number | null;
  memberMaleSt?: number | null;
  memberMaleObc?: number | null;
  memberFemaleGeneral?: number | null;
  memberFemaleSc?: number | null;
  memberFemaleSt?: number | null;
  memberFemaleObc?: number | null;
  memberTransGeneral?: number | null;
  memberTransSc?: number | null;
  memberTransSt?: number | null;
  memberTransObc?: number | null;
}

export interface ApplicationCommonFieldsDto {
  applicationId: string;
  cooperativeSocietyName?: string | null;
  localLangaugeSocietyName?: string | null;
  registrationAuthoritieId?: number | null;
  referenceYear?: number | null;
  dateRegistration?: string | null;
  registrationNumber?: string | null;
  cooperativeSocietyTypeId?: number | null;
  areaOfOperationId?: number | null;
  waterBodyTypeId?: number | null;
  sectorOfOperationType?: number | null;
  sectorOfOperation?: number | null;
  functionalStatus?: number | null;
  locationOfHeadQuarter?: number | null;
  stateCode?: number | null;
  districtCode?: number | null;
  blockCode?: number | null;
  gramPanchayatCode?: number | null;
  isCoastal?: number | null;
  villageCode?: number | null;
  urbanLocalBodyTypeCode?: number | null;
  urbanLocalBodyCode?: number | null;
  localityWardCode?: number | null;
  pincode?: number | null;
  fullAddress?: string | null;
  contactPerson?: string | null;
  designation?: number | null;
  mobile?: string | null;
  landline?: string | null;
  email?: string | null;
  membersOfSociety?: number | null;
  financialAudit?: number | null;
  auditCompleteYear?: number | null;
  categoryAudit?: number | null;
  isProfitMaking?: number | null;
  annualTurnover?: number | null;
  annualLoss?: number | null;
  isDividendPaid?: number | null;
  dividendRate?: number | null;
  operationAreaLocation?: number | null;
  bankType?: string | null;
  cooperativeSocietyBankId?: string | null;
  otherBank?: string | null;
  cooperativeId?: string | null;
  pacsId?: string | null;
  panNo?: string | null;
  gstNo?: string | null;
  howManyBranches?: number | null;
  fullTimeSecretary?: string | null;
  mobileNumberOfSecretary?: string | null;
  alternateContactNoForPacs?: string | null;
  isAffiliatedUnion?: number | null;
  affiliatedUnionLevel?: string | null;
  affiliatedUnionName?: string | null;
  memberMaleGeneral?: number | null;
  memberMaleSc?: number | null;
  memberMaleSt?: number | null;
  memberMaleObc?: number | null;
  memberFemaleGeneral?: number | null;
  memberFemaleSc?: number | null;
  memberFemaleSt?: number | null;
  memberFemaleObc?: number | null;
  memberTransGeneral?: number | null;
  memberTransSc?: number | null;
  memberTransSt?: number | null;
  memberTransObc?: number | null;
}

/** Step 2: Society-specific form data */
export interface ApplicationSocietyFormDataRequest {
  applicationId: string;
  societyTypeId: number;
  societyTypeCode: string;
  formData: Record<string, unknown>; // dynamic JSON
  updatedByUserId: string;
}

export interface ApplicationSocietyFormDataDto {
  applicationId: string;
  societyTypeId: number;
  societyTypeCode: string;
  formData: string; // raw JSON string from backend
  updatedOn?: string | null;
}

/** Step 5: Payment */
export interface InitiatePaymentRequest {
  applicationId: string;
  paymentType: 'PROCESSING_FEE' | 'REGISTRATION_FEE';
  initiatedByUserId: string;
  paymentMethod?: string | null;
  gateway?: string | null;
  gatewayOrderId?: string | null;
}

export interface ConfirmPaymentRequest {
  applicationId: string;
  paymentType: 'PROCESSING_FEE' | 'REGISTRATION_FEE';
  transactionId: string;
  gatewayResponse?: string | null;
  confirmedByUserId: string;
}

export interface PaymentStatusDto {
  paymentId: string;
  applicationId: string;
  paymentType: string;
  amount: number;
  paymentStatus: 'PENDING' | 'SUCCESS' | 'FAILED' | 'CANCELLED';
  paymentMethod?: string | null;
  transactionId?: string | null;
  gateway?: string | null;
  initiatedOn: string;
  completedOn?: string | null;
  isPaid: boolean;
}

export interface ApplicationPaymentSummaryDto {
  processingFeePaid: boolean;
  processingFeeAmount: number;
  processingFeeTransactionId?: string | null;
  registrationFeePaid: boolean;
  registrationFeeAmount: number;
  registrationFeeTransactionId?: string | null;
  registrationFeeUnlocked: boolean;
}

/** Extended summary with new step data */
export interface ApplicationRegistrationDetailV2 extends ApplicationRegistrationDetail {
  commonFields?: ApplicationCommonFieldsDto | null;
  societyFormData?: ApplicationSocietyFormDataDto | null;
  paymentSummary?: ApplicationPaymentSummaryDto | null;
}

/** Workflow status codes for two-phase payment */
export const WorkflowStatus = {
  Draft: 'DRAFT',
  ProcessingFeePaid: 'PROCESSING_FEE_PAID',
  Submitted: 'SUBMITTED',
  ApprovedPendingRegFee: 'APPROVED_PENDING_REG_FEE',
  RegistrationFeePaid: 'REGISTRATION_FEE_PAID',
  SubmittedWithRegFee: 'SUBMITTED_WITH_REG_FEE',
  ApprovedFinal: 'APPROVED_FINAL',
} as const;
