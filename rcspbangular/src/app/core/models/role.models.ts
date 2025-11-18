export interface SystemRole {
  id?: number;
  roleName: string;
  hierarchyLevel: number;
  scopeLevel: string;
  description?: string | null;
  roleKey?: string | null;
  category?: string | null;
}
