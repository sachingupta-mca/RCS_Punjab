export interface TypeOfSociety {
  typeId: number;
  typeName: string;
  description?: string | null;
  isActive: boolean;
}

export interface TypeOfSocietyPayload {
  typeName: string;
  description?: string | null;
  isActive: boolean;
}
