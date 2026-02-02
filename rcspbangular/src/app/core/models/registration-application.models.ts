export interface RegistrationApplication {
  applicationId: string;
  societyName: string;
  type: string;
  submittedOn: string; // ISO date string
  lastUpdatedOn: string; // ISO date string
  status:
    | 'DRAFT'
    | 'SUBMITTED'
    | 'QUERY_RAISED'
    | 'APPROVED'
    | 'REJECTED'
    | 'CANCELLED';
  backendId?: string;
}
