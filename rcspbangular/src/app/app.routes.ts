import { Routes } from '@angular/router';
import { HomeComponent } from './pages/home/home.component';
import { LoginComponent } from './pages/login/login.component';
import { RegisterComponent } from './pages/register/register.component';
import { DashboardComponent } from './pages/dashboard/dashboard.component';
import { RegistrationFormComponent } from './pages/registration-form/registration-form.component';
import { ProfileComponent } from './pages/profile/profile.component';
import {
  authGuard,
  redirectIfAuthenticatedGuard,
} from './core/guards/auth.guard';
import { AdminDashboardComponent } from './pages/admin-dashboard/admin-dashboard.component';
import { NodalOfficerDashboardComponent } from './pages/nodal-dashboard/nodal-dashboard.component';
import { UserRoleManagementComponent } from './pages/user-role-management/user-role-management.component';
import { roleGuard } from './core/guards/role.guard';
import {
  ADMIN_WORKSPACE_ROLES,
  NODAL_WORKSPACE_ROLES,
} from './core/utils/workspace-route';

export const routes: Routes = [
  { path: '', component: HomeComponent },
  { path: 'login', component: LoginComponent, canActivate: [redirectIfAuthenticatedGuard] },
  { path: 'register', component: RegisterComponent, canActivate: [redirectIfAuthenticatedGuard] },
  { path: 'applicant/dashboard', component: DashboardComponent, canActivate: [authGuard] },
  { path: 'applicant/profile', component: ProfileComponent, canActivate: [authGuard] },
  { path: 'applicant/registration/new', component: RegistrationFormComponent, canActivate: [authGuard] },
  {
    path: 'admin/dashboard',
    component: AdminDashboardComponent,
    canActivate: [authGuard, roleGuard],
    data: { roles: Array.from(ADMIN_WORKSPACE_ROLES) },
  },
  {
    path: 'admin/user-management',
    component: UserRoleManagementComponent,
    canActivate: [authGuard, roleGuard],
    data: {
      roles: Array.from(ADMIN_WORKSPACE_ROLES),
      context: 'admin',
    },
  },
  {
    path: 'nodal/dashboard',
    component: NodalOfficerDashboardComponent,
    canActivate: [authGuard, roleGuard],
    data: { roles: Array.from(NODAL_WORKSPACE_ROLES) },
  },
  {
    path: 'nodal/user-management',
    component: UserRoleManagementComponent,
    canActivate: [authGuard, roleGuard],
    data: {
      roles: Array.from(NODAL_WORKSPACE_ROLES),
      context: 'nodal',
    },
  },
  { path: '**', redirectTo: '' }
];
