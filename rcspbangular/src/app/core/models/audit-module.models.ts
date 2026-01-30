// Audit Calendar Models
export interface AuditCalendar {
  calendarId: number;
  societyId: string;
  blockId: number;
  financialYear: string;
  scheduledMonth: number;
  actualAuditDate?: string;
  inspectorId: string;
  status: CalendarStatus;
  srAuditorId?: string;
  srAuditorAuditDate?: string;
  srAuditorStatus?: string;
  auditOfficerId?: string;
  auditOfficerAuditDate?: string;
  auditOfficerStatus?: string;
  blockName?: string;
  societyTypeName?: string;
  proposedSocietyName?: string;
}

export type CalendarStatus =
  | 'DRAFT'
  | 'PENDING_SR_AUDITOR'
  | 'PENDING_AUDIT_OFFICER'
  | 'APPROVED'
  | 'REJECTED';

export interface AuditCalendarCreateRequest {
  societyId: string;
  blockId?: number;
  financialYear: string;
  scheduledMonth: number;
  actualAuditDate: string;
  actionCode: string;
}

export interface AuditCalendarStatusUpdate {
  calendarId: number;
  userId: string;
  status: string;
}

export interface AuditCalendarChangeRequest {
  changeRequestId?: number;
  calendarId: number;
  userId: string;
  fromMonth: number;
  toMonth: number;
  reason?: string;
  status?: string;
  financialYear?: string;
  createdOn?: string;
}

export interface AuditCalendarChangeRequestStatusUpdate {
  changeRequestId: number;
  userId: string;
  status: string;
}

// Audit Report Models
export interface AuditReport {
  reportId: number;
  calendarId: number;
  reportType: 'NORMAL' | 'SPECIAL';
  normalAuditType?: string;
  specialAuditType?: string;
  reportContentStructured?: any;
  reportContentFreeText?: string;
  status: ReportStatus;
  createdBy: string;
  createdOn: string;
  paras?: AuditPara[];
}

export type ReportStatus =
  | 'DRAFT'
  | 'PENDING'
  | 'SUBMITTED'
  | 'UNDER_REVIEW'
  | 'COMPLETED';

export interface AuditReportCreateRequest {
  calendarId: number;
  reportType: 'NORMAL' | 'SPECIAL';
  normalAuditType?: string;
  specialAuditType?: string;
  reportContentStructured?: any;
  reportContentFreeText?: string;
  usedID: string;
  statusValue?: number;
  paras: AuditParaCreateRequest[];
}

export interface AuditReportUpdateRequest {
  reportId: number;
  reportType: 'NORMAL' | 'SPECIAL';
  normalAuditType?: string;
  specialAuditType?: string;
  reportContentStructured?: string;
  reportContentFreeText?: string;
  usedID: string;
  status?: boolean;
  paras?: AuditParaCreateRequest[];
}

// Audit Para Models
export interface AuditPara {
  paraId: number;
  reportId: number;
  paraNumber: number;
  paraDescription: string;
  amountInvolved?: number;
  paraStatus: ParaStatus;
  societyReplyText?: string;
  societyEvidencePath?: string;
  meetingProceedingsPath?: string;
  removedByUserID?: string;
  removedAt?: string;
}

export type ParaStatus =
  | 'ACTIVE'
  | 'REPLY_SUBMITTED'
  | 'PENDING_CHAIRMAN_APPROVAL'
  | 'PARA_REMOVED'
  | 'REJECTED';

export interface AuditParaCreateRequest {
  paraNumber: number;
  paraDescription: string;
  amountInvolved?: number;
}

export interface SocietyParaReply {
  paraId: number;
  replyText: string;
  evidencePath?: string;
}

export interface ConvenerParaReview {
  paraId: number;
  meetingProceedingsPath: string;
  action: 'FORWARD_FOR_APPROVAL' | 'REQUEST_MORE_INFO';
}

export interface ChairmanParaDecision {
  paraId: number;
  decision: 'REMOVE' | 'REJECT';
  chairmanUserId: string;
}

// Audit Fee Models
export interface AuditFeeTask {
  auditId: number;
  financialYear: string;
  feeAmount: number;
  paymentStatus: 'PENDING' | 'PAID' | 'FAILED';
}

export interface AuditFeePayment {
  paymentId: number;
  societyId: string;
  auditId: number;
  financialYear: string;
  feeAmount: number;
  paymentStatus: string;
  transactionId?: string;
  paymentReference?: string;
  receiptNo?: string;
  paidOn?: string;
}

export interface InitiateAuditFeePaymentRequest {
  userSocietyId: string;
  auditId: number;
  financialYear: string;
}

export interface AuditFeePaymentCallback {
  paymentId: number;
  transactionId: string;
  paymentStatus?: string;
  paymentReference: string;
}

export interface AuditFeeReceipt {
  receiptNo: string;
  feeAmount: number;
  paidOn: string;
  financialYear: string;
}

// Compliance Committee Models
export interface ComplianceCommittee {
  id: number;
  societyId: string;
  committeeLevel: string;
  chairmanUserId: string;
  convenorUserId: string;
  status: string;
  createdOn: string;
  members: CommitteeMember[];
}

export interface CommitteeMember {
  id: number;
  committeeId: number;
  userId: string;
  role: 'CHAIRMAN' | 'CONVENOR' | 'MEMBER';
  designation: string;
}

export interface CommitteeCreateRequest {
  societyId: string;
  reportId: number;
}
