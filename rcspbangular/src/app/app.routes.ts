import { Routes } from '@angular/router';
import { HomeComponent } from './pages/home/home.component';
import { LoginComponent } from './pages/login/login.component';
import { RegisterComponent } from './pages/register/register.component';
import { RegistrationFormComponent } from './pages/registration-form/registration-form.component';
import { ProfileComponent } from './pages/profile/profile.component';
import { ManagedUsersComponent } from './pages/managed-users/managed-users.component';
import { UserAccessComponent } from './pages/user-access/user-access.component';
import { DashboardComponent } from './pages/dashboard/dashboard.component';
import { AdminDashboardComponent } from './pages/admin-dashboard/admin-dashboard.component';
import { InternalDashboardComponent } from './pages/internal-dashboard/internal-dashboard.component';
import { NodalOfficerDashboardComponent } from './pages/nodal-dashboard/nodal-dashboard.component';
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
    path: 'register',
    component: RegisterComponent,
    canActivate: [redirectIfAuthenticatedGuard],
  },
  {
    path: 'dashboard',
    component: HomeComponent,
    canActivate: [workspaceRedirectGuard],
  },
  {
    path: 'superadmin/dashboard',
    component: AdminDashboardComponent,
    canActivate: [authGuard, roleGuard],
    data: {
      permissions: ['ui_view_super_admin_dashboard'],
    },
  },
  {
    path: 'admin/dashboard',
    component: AdminDashboardComponent,
    canActivate: [authGuard],
  },
  {
    path: 'nodal/dashboard',
    component: NodalOfficerDashboardComponent,
    canActivate: [authGuard, roleGuard],
    data: {
      context: 'nodal',
      permissions: ['workspace:nodal'],
    },
  },
  {
    path: 'internal/dashboard',
    component: InternalDashboardComponent,
    canActivate: [authGuard, roleGuard],
    data: {
      context: 'internal',
      permissions: ['workspace:internal'],
    },
  },
  {
    path: 'societies/dashboard',
    component: DashboardComponent,
    canActivate: [authGuard],
  },
  {
    path: 'applicant/dashboard',
    component: DashboardComponent,
    canActivate: [authGuard],
  },
  {
    path: 'applicant/profile',
    component: ProfileComponent,
    canActivate: [authGuard],
  },
  {
    path: 'applicant/registration/new',
    component: RegistrationFormComponent,
    canActivate: [authGuard],
  },
  {
    path: 'applicant/users',
    component: ManagedUsersComponent,
    canActivate: [authGuard],
  },
  {
    path: 'applicant/users/access',
    component: UserAccessComponent,
    canActivate: [authGuard],
  },
  {
    path: 'admin/user-management',
    component: UserRoleManagementComponent,
    canActivate: [authGuard, roleGuard],
    data: {
      context: 'admin',
      permissions: [
        'workspace:admin',
        'view_all_users',
        'manage_users',
        'manage_user_role_mapping',
      ],
    },
  },
  {
    path: 'admin/role-permissions',
    component: RolePermissionsComponent,
    canActivate: [authGuard, roleGuard],
    data: {
      permissions: ['workspace:admin'],
    },
  },
  {
    path: 'nodal/user-management',
    component: UserRoleManagementComponent,
    canActivate: [authGuard, roleGuard],
    data: {
      context: 'nodal',
      permissions: ['workspace:nodal'],
    },
  },
  { path: '**', redirectTo: '' },
];
