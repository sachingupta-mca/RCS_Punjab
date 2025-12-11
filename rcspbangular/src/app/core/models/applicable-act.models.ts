export interface ApplicableAct {
  actId: number;
  actName: string;
  description?: string | null;
  registrationFee: number;
  isActive: boolean;
}

export interface ApplicableActPayload {
  actName: string;
  description?: string | null;
  registrationFee: number;
  isActive: boolean;
}
