export interface AuditLogEntry {
  id: number;
  tableName: string;
  recordId: string;
  operation: string;
  changedAt?: string | null;
  changedBy?: string | null;
  newData?: Record<string, unknown> | null;
  oldData?: Record<string, unknown> | null;
}

export interface AuditLogFile {
  path: string;
  fileName: string;
  directory: string;
}

export interface AuditFinancials {
  net_profit: number | null;
  cash_balance: number | null;
  previous_losses: number | null;
  are_they_non_earning: boolean | null;
  fertilizer_account: number | null;
  stock_fertilizer_balance: number | null;
  advances_outstanding: number | null;
  cash_credit_fertilizer_balance: number | null;
  sales_during_audit_period: number | null;
  cash_credit_fertilizer_return: number | null;
  intrest_paid_fertilizer_during_audit_period: number | null;
  gross_profit_fertilizer: number | null;
  expenses_fertilizer_labor: number | null;
  difference_para_amt: number | null;
}

// Maps to 'loans_and_advances' JSONB
export interface LoanEntry {
  loan_type: string; // e.g., 'Short Term', 'Medium Term'
  principal_outstanding: number;
  interest_outstanding: number;
  total_outstanding: number;
  overdue_amount: number;
}

// Maps to 'checklist' JSONB
export interface AuditChecklist {
  agm_conducted: boolean;
  cash_book_maintained: boolean;
  ledger_posted: boolean;
  rectification_report_submitted: boolean;
  // Add specific checklist keys as needed
}

// Maps to 'general' JSONB
export interface AuditGeneral {
  general_remarks: string;
  auditor_suggestions: string;
  society_grade: string;
}

// Maps to the 5 Steps
export type AuditStepKey = 'financials' | 'loans' | 'checklist' | 'general' | 'questionnaire';

export interface WizardStep {
  key: AuditStepKey;
  title: string;
  caption: string;
}

export interface AuditQuestionnaireDto {
  id: string;
  societyTypeId: number;
  question: AuditQuestion; 
  createdAt: string;
}

export interface AuditQuestion {
  dbId?: string;
  question_id: string;
  title: string;
  sub_questions: SubQuestion[];
}

export interface SubQuestion {
  key: string;
  label: string;
  input_type: string;
  value?: any;
  readonly?: boolean;
}
