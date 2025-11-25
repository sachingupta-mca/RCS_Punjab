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
    path: 'superadmin/dashboard',
    component: DashboardComponent,
    canActivate: [authGuard, roleGuard],
    data: {
      context: 'superadmin',
      permissions: ['workspace:super_admin_dashboard'],
    },
  },
  {
    path: 'admin/dashboard',
    component: DashboardComponent,
    canActivate: [authGuard],
    data: {
      context: 'admin',
      permissions: ['workspace:admin_dashboard'],
    },
  },
  {
    path: 'nodalofficer/dashboard',
    component: DashboardComponent,
    canActivate: [authGuard, roleGuard],
    data: {
      context: 'nodal',
      permissions: ['workspace:nodalofficer_user_dashboard'],
    },
  },
  {
    path: 'registrar/dashboard',
    component: DashboardComponent,
    canActivate: [authGuard, roleGuard],
    data: {
      context: 'registrar',
      permissions: ['ui_view_registrar_user_dashboard'],
    },
  },
  {
    path: 'chiefauditor/dashboard',
    component: DashboardComponent,
    canActivate: [authGuard],
    data: {
      context: 'chiefauditor',
      permissions: ['ui_view_chiefauditor_user_dashboard'],
    },
  },
  {
    path: 'jointregistrar/dashboard',
    component: DashboardComponent,
    canActivate: [authGuard],
    data: {
      context: 'jointregistrar',
      permissions: ['ui_view_jointregistrar_user_dashboard'],
    },
  },
  {
    path: 'deputyregistrar/dashboard',
    component: DashboardComponent,
    canActivate: [authGuard],
    data: {
      context: 'deputyregistrar',
      permissions: ['ui_view_deputyregistrar_user_dashboard'],
    },
  },
  {
    path: 'chiefauditor/dashboard',
    component: DashboardComponent,
    canActivate: [authGuard],
    data: {
      context: 'chiefauditor',
      permissions: ['workspace:chiefauditor_user_dashboard'],
    },
  },
  {
    path: 'jointregistrar/dashboard',
    component: DashboardComponent,
    canActivate: [authGuard],
    data: {
      context: 'jointregistrar',
      permissions: ['ui_view_jointregistrar_user_dashboard'],
    },
  },
  {
    path: 'deputyregistrar/dashboard',
    component: DashboardComponent,
    canActivate: [authGuard],
    data: {
      context: 'deputyregistrar',
      permissions: ['ui_view_deputyregistrar_user_dashboard'],
    },
  },
  {
    path: 'assistantregistrar/dashboard',
    component: DashboardComponent,
    canActivate: [authGuard],
    data: {
      context: 'assistantregistrar',
      permissions: ['ui_view_assistantregistrar_user_dashboard'],
    },
  },
  {
    path: 'srauditor/dashboard',
    component: DashboardComponent,
    canActivate: [authGuard],
    data: {
      context: 'srauditor',
      permissions: ['Workspace:SRAuditorUserDashboard'],
    },
  },
  {
    path: 'auditinspector/dashboard',
    component: DashboardComponent,
    canActivate: [authGuard],
    data: {
      context: 'auditinspector',
      permissions: ['ui_view_auditinspector_user_dashboard'],
    },
  },
  {
    path: 'inspector/dashboard',
    component: DashboardComponent,
    canActivate: [authGuard],
    data: {
      context: 'inspector',
      permissions: ['Workspace:InspectorUserDashboard'],
    },
  },
  {
    path: 'accountofficer/dashboard',
    component: DashboardComponent,
    canActivate: [authGuard],
    data: {
      context: 'accountofficer',
      permissions: ['Workspace:AccountofficerUserDashboard'],
    },
  },
  {
    path: 'dealinghand/dashboard',
    component: DashboardComponent,
    canActivate: [authGuard],
    data: {
      context: 'dealinghand',
      permissions: ['Workspace:DealingHandUserDashboard'],
    },
  },
  {
    path: 'returningofficer/dashboard',
    component: DashboardComponent,
    canActivate: [authGuard],
    data: {
      context: 'returningofficer',
      permissions: ['ui_view_returningofficer_user_dashboard'],
    },
  },
  {
    path: 'liquidator/dashboard',
    component: DashboardComponent,
    canActivate: [authGuard],
    data: {
      context: 'liquidator',
      permissions: ['ui_view_liquidator_user_dashboard'],
    },
  },
  {
    path: 'society/dashboard',
    component: DashboardComponent,
    canActivate: [authGuard],
    data: {
      context: 'society',
      permissions: ['ui_view_society_dashboard'],
    },
  },
  {
    path: 'applicant/dashboard',
    component: DashboardComponent,
    canActivate: [authGuard],
    data: {
      context: 'applicant',
      permissions: ['ui_view_society_dashboard'],
    },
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
        'workspace:super_admin_dashboard',
        'workspace:admin_dashboard',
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
      permissions: [
        'workspace:super_admin_dashboard',
        'workspace:admin_dashboard',
      ],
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
