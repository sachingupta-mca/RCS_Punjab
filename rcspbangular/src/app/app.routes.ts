import { Routes } from '@angular/router';
import { HomeComponent } from './pages/home/home.component';
import { LoginComponent } from './pages/login/login.component';
import { RegisterComponent } from './pages/register/register.component';
import { RegistrationFormComponent } from './pages/registration-form/registration-form.component';
import { ProfileComponent } from './pages/profile/profile.component';
import { ManagedUsersComponent } from './pages/managed-users/managed-users.component';
import { UserAccessComponent } from './pages/user-access/user-access.component';
import { DashboardComponent } from './pages/dashboard/dashboard.component';
import { ForgotPasswordComponent } from './pages/forgot-password/forgot-password.component';
import {
  authGuard,
  redirectIfAuthenticatedGuard,
  workspaceRedirectGuard,
} from './core/guards/auth.guard';
import { UserRoleManagementComponent } from './pages/user-role-management/user-role-management.component';
import { RolePermissionsComponent } from './pages/role-permissions/role-permissions.component';
import { roleGuard } from './core/guards/role.guard';
import { MyApplicationsComponent } from './pages/my-applications/my-applications.component';
import { MyApplicationDetailComponent } from './pages/my-application-detail/my-application-detail.component';
import { TypeOfSocietyComponent } from './pages/type-of-society/type-of-society.component';
import { LocationManagementComponent } from './pages/location-management/location-management.component';
import { ApprovalsInboxComponent } from './pages/approvals-inbox/approvals-inbox.component';
import { ApplicationReviewComponent } from './pages/application-review/application-review.component';
import { ApplicableActComponent } from './pages/applicable-act/applicable-act.component';

export const routes: Routes = [
  { path: '', component: HomeComponent },
  {
    path: 'login',
    component: LoginComponent,
    canActivate: [redirectIfAuthenticatedGuard],
  },
  {
    path: 'forgot-password',
    component: ForgotPasswordComponent,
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
    path: 'dashboard/profile',
    component: ProfileComponent,
    canActivate: [authGuard],
    data: {
      context: 'admin',
      permissions: [
        'usermanagement:view_all_users',
        'usermanagement:manage_users',
        'usermanagement:manage_user_role_mapping',
        'workspace:dashboard',
      ],
    },
  },
  {
    path: 'dashboard/type-of-society',
    component: TypeOfSocietyComponent,
    canActivate: [authGuard],
    data: {
      context: 'admin',
      permissions: [
        'workspace:dashboard',
        'sidebar:type_of_society',
      ],
    },
  },
  {
    path: 'dashboard/applicable-acts',
    component: ApplicableActComponent,
    canActivate: [authGuard],
    data: {
      context: 'admin',
      permissions: [
        'workspace:dashboard',
        'sidebar:applicable_act',
      ],
    },
  },
  {
    path: 'dashboard/locations',
    component: LocationManagementComponent,
    canActivate: [authGuard],
    data: {
      context: 'admin',
      permissions: ['workspace:dashboard', 'sidebar:location_directory'],
    },
  },
  {
    path: 'dashboard/registration/new',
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
    path: 'dashboard/registration/:applicationId/edit',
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
    path: 'dashboard/registrations',
    component: MyApplicationsComponent,
    canActivate: [authGuard],
    data: {
      context: 'admin',
      permissions: [
        'workspace:dashboard',
        'usermanagement:view_all_users',
      ],
    },
  },
  {
    path: 'dashboard/approvals',
    component: ApprovalsInboxComponent,
    canActivate: [authGuard],
    data: {
      context: 'staff',
      permissions: ['workspace:dashboard'],
    },
  },
  {
    path: 'dashboard/approvals/:caseId',
    component: ApplicationReviewComponent,
    canActivate: [authGuard],
    data: {
      context: 'staff',
      permissions: ['workspace:dashboard'],
    },
  },
  {
    path: 'dashboard/registrations/:applicationId',
    component: MyApplicationDetailComponent,
    canActivate: [authGuard],
    data: {
      context: 'admin',
      permissions: [
        'workspace:dashboard',
        'usermanagement:view_all_users',
      ],
    },
  },
  {
    path: 'dashboard/users',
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
    path: 'dashboard/users/access',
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
    path: 'dashboard/user-management',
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
    path: 'dashboard/role-permissions',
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
