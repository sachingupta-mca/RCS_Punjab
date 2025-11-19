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
