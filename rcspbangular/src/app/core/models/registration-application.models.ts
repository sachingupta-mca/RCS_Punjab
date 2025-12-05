export interface RegistrationApplication {
  applicationId: string;
  societyName: string;
  type: string;
  submittedOn: string; // ISO date string
  lastUpdatedOn: string; // ISO date string
  status: 'SUBMITTED' | 'QUERY_RAISED' | 'APPROVED';
  backendId?: string;
}
