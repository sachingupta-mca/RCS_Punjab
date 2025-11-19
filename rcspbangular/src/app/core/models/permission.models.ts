export interface Permission {
  id: string;
  permissionKey: string;
  description?: string | null;
}

export interface PermissionGroup {
  key: string;
  label: string;
  permissions: Permission[];
}
