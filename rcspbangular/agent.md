# Role Permission Assignment – Agent Notes

Purpose: capture the steps and wiring added to let admins assign and revoke permissions for a role from the UI down to the API.

## Data sources
- Base URL comes from `environment.apiBaseUrl` (both env files set to `/api`).
- Roles: `GET /roles` via `src/app/core/services/role.service.ts` (normalizes numeric ids).
- All permissions: `GET /permissions` via `src/app/core/services/role-permissions.service.ts`.
- Role-specific permissions: `GET /role-permissions/roles/{id}/permissions`.
- Bulk updates: `POST /role-permissions/bulk` to assign, `DELETE /role-permissions/bulk` (with body) to remove; payload shape `{ roleId: number; permissionIds: string[] }`.

## UI flow (role-permissions page)
1) Initial load triggers `loadRoles()` and `loadAllPermissions()` (see `src/app/pages/role-permissions/role-permissions.component.ts`). First role in the list auto-selects and fetches its permissions.
2) Permissions are grouped in the view (`role-permissions.component.html`) by prefix before the first `:` in `permissionKey` and labeled via `categoryLabels`.
3) Selecting a role resets status messages, exits edit mode, and fetches its assigned permission ids. Missing role ids surface an action error and keep editing disabled.
4) Clicking “Edit permissions” toggles edit mode when the role is modifiable (locked out for Master Admin/ADM). Checkboxes become enabled and mirror `editedPermissions`.
5) Toggling a checkbox updates `editedPermissions`; “Cancel” reverts this set to `originalPermissions`.
6) “Save changes” diffs `editedPermissions` vs. `originalPermissions`, issues assign/remove bulk calls as needed (combined with `forkJoin`), and shows success or server errors. On success, `originalPermissions` is replaced with the saved set and edit mode closes.

## Edge handling and messaging
- Locked roles (roleKey `ADM` or name containing “MASTER ADMIN”) disable editing and show a notice.
- Missing role ids prevent assignment and surface an inline warning.
- Loading and error signals exist for roles, permissions, and assignment actions; status banners show success or error messages in the template.

## Quick manual verification
1) Load the Role Permissions page; confirm roles list populates and first role auto-selects with grouped permissions.
2) Pick a non-locked role, click “Edit permissions,” toggle a few checkboxes, and save. Expect bulk calls to `/role-permissions/bulk` (POST/DELETE as needed) and a success banner.
3) Reopen edit mode to verify the saved state persists; test cancel restores the original set.
