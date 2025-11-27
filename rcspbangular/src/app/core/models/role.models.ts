export interface SystemRole {
  id?: number | string;
  roleName: string;
  hierarchyLevel: number;
  scopeLevel: string;
  description?: string | null;
  roleKey?: string | null;
  category?: string | null;
}
