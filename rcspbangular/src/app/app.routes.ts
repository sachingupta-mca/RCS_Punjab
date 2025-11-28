import { Routes } from '@angular/router';
import { HomeComponent } from './pages/home/home.component';
import { LoginComponent } from './pages/login/login.component';
import { RegisterComponent } from './pages/register/register.component';
import { RegistrationFormComponent } from './pages/registration-form/registration-form.component';
import { ProfileComponent } from './pages/profile/profile.component';
import { ManagedUsersComponent } from './pages/managed-users/managed-users.component';
import { UserAccessComponent } from './pages/user-access/user-access.component';
import { DashboardComponent } from './pages/dashboard/dashboard.component';
import {
  authGuard,
  redirectIfAuthenticatedGuard,
  workspaceRedirectGuard,
} from './core/guards/auth.guard';
import { UserRoleManagementComponent } from './pages/user-role-management/user-role-management.component';
import { RolePermissionsComponent } from './pages/role-permissions/role-permissions.component';
import { roleGuard } from './core/guards/role.guard';

export const routes: Routes = [
  { path: '', component: HomeComponent },
  {
    path: 'login',
    component: LoginComponent,
    canActivate: [redirectIfAuthenticatedGuard],
  },
  {
    path: 'home',
    component: DashboardComponent,
    canActivate: [redirectIfAuthenticatedGuard],
  },
  {
    path: 'register',
    component: RegisterComponent,
    canActivate: [redirectIfAuthenticatedGuard],
  },
  {
    path: 'dashboard',
    component: DashboardComponent,
    canActivate: [authGuard, roleGuard],
    data: {
      context: 'superadmin',
      permissions: ['workspace:dashboard'],
    },
  },
  {
    path: 'applicant/registration/new',
    component: DashboardComponent,
    data: {
      context: 'superadmin',
      permissions: ['workspace:dashboard'],
    },
  },
  {
    path: 'applicant/profile',
    component: ProfileComponent,
    canActivate: [authGuard],
    data: {
      context: 'admin',
      permissions: [
        'usermanagement:view_all_users',
        'usermanagement:manage_users',
        'usermanagement:manage_user_role_mapping',
      ],
    },
  },
  {
    path: 'applicant/registration/new',
    component: RegistrationFormComponent,
    canActivate: [authGuard],
    data: {
      context: 'admin',
      permissions: [
        'usermanagement:view_all_users',
        'usermanagement:manage_users',
        'usermanagement:manage_user_role_mapping',
      ],
    },
  },
  {
    path: 'applicant/users',
    component: ManagedUsersComponent,
    canActivate: [authGuard],
    data: {
      context: 'admin',
      permissions: [
        'usermanagement:view_all_users',
        'usermanagement:manage_users',
        'usermanagement:manage_user_role_mapping',
      ],
    },
  },
  {
    path: 'applicant/users/access',
    component: UserAccessComponent,
    canActivate: [authGuard],
    data: {
      context: 'admin',
      permissions: [
        'usermanagement:view_all_users',
        'usermanagement:manage_users',
        'usermanagement:manage_user_role_mapping',
      ],
    },
  },
  {
    path: 'admin/user-management',
    component: UserRoleManagementComponent,
    canActivate: [authGuard],
    data: {
      context: 'admin',
      permissions: [
        'usermanagement:view_all_users',
        'usermanagement:manage_users',
        'usermanagement:manage_user_role_mapping',
      ],
    },
  },
  {
    path: 'superadmin/role-permissions',
    component: RolePermissionsComponent,
    canActivate: [authGuard],
    data: {
      permissions: [
        'sidebar:role_permissions',
        'usermanagement:assign_permissions',
        'usermanagement:manage_permissions',
        'usermanagement:view_permissions',
        'sidebar:role_permissions',
        'workspace:dashboard',
      ],
    },
  },
  {
    path: 'nodal/user-management',
    component: UserRoleManagementComponent,
    canActivate: [authGuard],
    data: {
      context: 'nodal',
      permissions: ['workspace:nodal'],
    },
  },
  { path: '**', redirectTo: '' },
];
