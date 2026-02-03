export interface TypeOfSociety {
  typeId: number;
  typeName: string;
  auditTypeId: number;
  description?: string | null;
  isActive: boolean;
}

export interface TypeOfAudit {
  typeId: number;
  typeName: string;
  description?: string | null;
  isActive: boolean;
}

export interface TypeOfSocietyPayload {
  typeName: string;
  auditTypeId: number;
  description?: string | null;
  isActive: boolean;
}
