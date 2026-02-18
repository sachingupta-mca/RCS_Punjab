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
import { AuditCalendarListComponent } from './pages/audit-calendar-list/audit-calendar-list.component';
import { AuditCalendarEditorComponent } from './pages/audit-calendar-editor/audit-calendar-editor.component';
import { AuditCalendarWorkflowComponent } from './pages/audit-calendar-workflow/audit-calendar-workflow.component';
import { AuditReportsComponent } from './pages/audit-reports/audit-reports.component';
import { AuditVerificationWorkflowComponent } from './pages/audit-verification-workflow/audit-verification-workflow.component';
import { AuditFeeComponent } from './pages/audit-fee/audit-fee.component';
import { ComplianceCommitteesComponent } from './pages/compliance-committees/compliance-committees.component';
import { SocietyAmendmentFormComponent } from './pages/society-amendment-form/society-amendment-form.component';
import { AuditReportPageComponent } from './pages/audit-reports-page/audit-report-page.component';
import { AuditComplianceMeetingComponent } from './pages/audit-compliance-meeting-schedule/audit-compliance-meeting-schedule.component';
import { AuditComplianceMeetingListComponent } from './pages/audit-compliance-meeting-list/audit-compliance-meeting-list.component';
import { SocietyComplianceListComponent } from './pages/society-compliance-list/society-compliance-list.component';
import { SocietyComplianceReplyComponent } from './pages/society-compliance-reply/society-compliance-reply.component';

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
    canActivate: [authGuard, roleGuard],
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
    canActivate: [authGuard, roleGuard],
    data: {
      context: 'admin',
      permissions: ['sidebar:type_of_society'],
    },
  },
  {
    path: 'dashboard/applicable-acts',
    component: ApplicableActComponent,
    canActivate: [authGuard, roleGuard],
    data: {
      context: 'admin',
      permissions: ['sidebar:applicable_act'],
    },
  },
  {
    path: 'dashboard/locations',
    component: LocationManagementComponent,
    canActivate: [authGuard, roleGuard],
    data: {
      context: 'admin',
      permissions: ['sidebar:location_directory'],
    },
  },
  {
    path: 'dashboard/registration/new',
    component: RegistrationFormComponent,
    canActivate: [authGuard, roleGuard],
    data: {
      context: 'admin',
      permissions: ['registration:submit_application'],
    },
  },
  {
    path: 'dashboard/registration/:applicationId/edit',
    component: RegistrationFormComponent,
    canActivate: [authGuard, roleGuard],
    data: {
      context: 'admin',
      permissions: [
        'registration:view_by_id',
        'registration:view_by_applicant',
      ],
    },
  },
  {
    path: 'dashboard/amendments',
    loadComponent: () =>
      import('./pages/society-amendment-list/society-amendment-list.component').then(
        (m) => m.SocietyAmendmentListComponent,
      ),
    canActivate: [authGuard, roleGuard],
    data: {
      context: 'admin',
      permissions: ['workspace:dashboard'],
    },
  },
  {
    path: 'dashboard/amendment/new',
    component: SocietyAmendmentFormComponent,
    canActivate: [authGuard, roleGuard],
    data: {
      context: 'admin',
      permissions: ['workspace:dashboard'],
    },
  },
  {
    path: 'dashboard/amendment/:amendmentId/edit',
    component: SocietyAmendmentFormComponent,
    canActivate: [authGuard, roleGuard],
    data: {
      context: 'admin',
      permissions: ['workspace:dashboard'],
    },
  },
  {
    path: 'dashboard/registrations',
    component: MyApplicationsComponent,
    canActivate: [authGuard, roleGuard],
    data: {
      context: 'admin',
      permissions: ['workspace:dashboard', 'usermanagement:view_all_users'],
    },
  },
  {
    path: 'dashboard/approvals',
    component: ApprovalsInboxComponent,
    canActivate: [authGuard, roleGuard],
    data: {
      context: 'staff',
      permissions: ['workspace:dashboard'],
    },
  },
  {
    path: 'dashboard/approvals/:caseId',
    component: ApplicationReviewComponent,
    canActivate: [authGuard, roleGuard],
    data: {
      context: 'staff',
      permissions: ['workspace:dashboard', 'workscenter:view_all_modules_data'],
    },
  },
  {
    path: 'dashboard/registrations/:applicationId',
    component: MyApplicationDetailComponent,
    canActivate: [authGuard, roleGuard],
    data: {
      context: 'admin',
      permissions: [
        'workspace:dashboard',
        'usermanagement:view_all_users',
        'workscenter:view_all_modules_data',
      ],
    },
  },
  {
    path: 'dashboard/users',
    component: ManagedUsersComponent,
    canActivate: [authGuard, roleGuard],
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
    canActivate: [authGuard, roleGuard],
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
    canActivate: [authGuard, roleGuard],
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
    canActivate: [authGuard, roleGuard],
    data: {
      permissions: ['sidebar:role_permissions'],
    },
  },
  // Audit Module Routes
  {
    path: 'dashboard/audit/calendar',
    component: AuditCalendarListComponent,
    canActivate: [authGuard, roleGuard],
    data: {
      context: 'staff',
      permissions: ['sidebar:audit_calendar', 'workspace:dashboard'],
    },
  },
  {
    path: 'dashboard/audit/calendar/new',
    component: AuditCalendarEditorComponent,
    canActivate: [authGuard, roleGuard],
    data: {
      context: 'staff',
      permissions: ['sidebar:audit_calendar', 'workspace:dashboard'],
    },
  },
  {
    path: 'dashboard/audit/calendar/:calendarId/edit',
    component: AuditCalendarEditorComponent,
    canActivate: [authGuard, roleGuard],
    data: {
      context: 'staff',
      permissions: ['sidebar:audit_calendar', 'workspace:dashboard'],
    },
  },
  {
    path: 'dashboard/audit/calendar/workflow',
    component: AuditCalendarWorkflowComponent,
    canActivate: [authGuard, roleGuard],
    data: {
      context: 'staff',
      permissions: ['sidebar:audit_calendar', 'workspace:dashboard'],
    },
  },
  {
    path: 'dashboard/audit/reports',
    component: AuditReportsComponent,
    canActivate: [authGuard, roleGuard],
    data: {
      context: 'staff',
      permissions: ['sidebar:audit_reports', 'workspace:dashboard'],
    },
  },
  {
    path: 'dashboard/audit/report-page/:id',
    component: AuditReportPageComponent,
    canActivate: [authGuard, roleGuard],
    data: {
      context: 'staff',
      permissions: ['sidebar:audit_reports', 'workspace:dashboard'],
    },
  },
  {
    path: 'dashboard/audit/reports/verification',
    component: AuditVerificationWorkflowComponent,
    canActivate: [authGuard, roleGuard],
    data: {
      context: 'staff',
      permissions: ['sidebar:audit_reports', 'workspace:dashboard'],
    },
  },
  {
    path: 'dashboard/audit-compliance-meeting',
    component: AuditComplianceMeetingListComponent,
    title: 'Compliance Meetings'
  },
  {
    path: 'dashboard/audit-compliance-meeting/schedule', 
    component: AuditComplianceMeetingComponent,
    title: 'Schedule Meeting Demo'
  },
  {
    path: 'dashboard/audit/fees',
    component: AuditFeeComponent,
    canActivate: [authGuard, roleGuard],
    data: {
      context: 'staff',
      permissions: ['sidebar:audit_fees', 'workspace:dashboard'],
    },
  },
  {
    path: 'dashboard/audit/committees',
    component: ComplianceCommitteesComponent,
    canActivate: [authGuard, roleGuard],
    data: {
      context: 'staff',
      permissions: ['sidebar:compliance_committees', 'workspace:dashboard'],
    },
  },
  {
    path: 'dashboard/society/compliance',
    component: SocietyComplianceListComponent,
    title: 'My Audit Observations'
  },
  {
      path: 'dashboard/society/compliance/:paraId/reply',
      component: SocietyComplianceReplyComponent,
      title: 'Submit Reply'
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
  {
    path: 'dashboard/disputes',
    loadComponent: () =>
      import('./pages/dispute-case-list/dispute-case-list.component').then(
        (m) => m.DisputeCaseListComponent,
      ),
    canActivate: [authGuard, roleGuard],
    data: {
      permissions: ['workspace:dashboard'],
    },
  },
  {
    path: 'dashboard/disputes/new',
    loadComponent: () =>
      import('./pages/dispute-case-form/dispute-case-form.component').then(
        (m) => m.DisputeCaseFormComponent,
      ),
    canActivate: [authGuard, roleGuard],
    data: {
      permissions: ['workspace:dashboard'],
    },
  },
  {
    path: 'dashboard/disputes/:caseId',
    loadComponent: () =>
      import('./pages/dispute-case-detail/dispute-case-detail.component').then(
        (m) => m.DisputeCaseDetailComponent,
      ),
    canActivate: [authGuard, roleGuard],
    data: {
      permissions: ['workspace:dashboard'],
    },
  },
  {
    path: 'dashboard/disputes/:caseId/edit',
    loadComponent: () =>
      import('./pages/dispute-case-form/dispute-case-form.component').then(
        (m) => m.DisputeCaseFormComponent,
      ),
    canActivate: [authGuard, roleGuard],
    data: {
      permissions: ['workspace:dashboard'],
    },
  },
  // Dispute Monitoring Routes
  {
    path: 'dashboard/dispute-monitoring',
    redirectTo: 'dashboard/dispute-monitoring/inbox',
    pathMatch: 'full',
  },
  {
    path: 'track-case',
    loadComponent: () =>
      import('./public/public-case-tracking/public-case-tracking.component').then(
        (m) => m.PublicCaseTrackingComponent,
      ),
  },
  {
    path: '',
    redirectTo: 'login',
    pathMatch: 'full',
  },
  {
    path: 'dashboard/dispute-monitoring/hearing/:hearingId',
    loadComponent: () =>
      import('./features/dispute-monitoring/pages/hearing-detail/hearing-detail.component').then(
        (m) => m.HearingDetailComponent,
      ),
    canActivate: [authGuard, roleGuard],
    data: {
      permissions: ['workspace:dashboard'],
    },
  },
  {
    path: 'dashboard/dispute-monitoring/hearing',
    loadComponent: () =>
      import('./features/dispute-monitoring/pages/hearing-detail/hearing-detail.component').then(
        (m) => m.HearingDetailComponent,
      ),
    canActivate: [authGuard, roleGuard],
    data: {
      permissions: ['workspace:dashboard'],
    },
  },
  {
    path: 'dashboard/dispute-monitoring/case/:caseId',
    loadComponent: () =>
      import('./features/dispute-monitoring/pages/case-detail/case-detail.component').then(
        (m) => m.CaseDetailComponent,
      ),
    canActivate: [authGuard, roleGuard],
    data: {
      permissions: ['workspace:dashboard'],
    },
  },
  {
    path: 'dashboard/dispute-monitoring/inbox',
    loadComponent: () =>
      import('./pages/dispute-monitoring/tabs/dispute-inbox/dispute-inbox.component').then(
        (m) => m.DisputeInboxComponent,
      ),
    canActivate: [authGuard, roleGuard],
    data: {
      permissions: ['workspace:dashboard'],
    },
  },
  {
    path: 'dashboard/dispute-monitoring/causelist',
    loadComponent: () =>
      import('./pages/dispute-monitoring/tabs/dispute-causelist/dispute-causelist.component').then(
        (m) => m.DisputeCauselistComponent,
      ),
    canActivate: [authGuard, roleGuard],
    data: {
      permissions: ['workspace:dashboard'],
    },
  },
  {
    path: 'dashboard/dispute-monitoring/statistics',
    loadComponent: () =>
      import('./pages/dispute-monitoring/tabs/dispute-statistics/dispute-statistics.component').then(
        (m) => m.DisputeStatisticsComponent,
      ),
    canActivate: [authGuard, roleGuard],
    data: {
      permissions: ['workspace:dashboard'],
    },
  },
  {
    path: 'dashboard/dispute-monitoring/overwatch',
    loadComponent: () =>
      import('./pages/dispute-monitoring/tabs/dispute-overwatch/dispute-overwatch.component').then(
        (m) => m.DisputeOverwatchComponent,
      ),
    canActivate: [authGuard, roleGuard],
    data: {
      permissions: ['workspace:dashboard'],
    },
  },
  {
    path: 'track-case',
    loadComponent: () =>
      import('./pages/public-case-tracking/public-case-tracking.component').then(
        (m) => m.PublicCaseTrackingComponent,
      ),
  },
  { path: '**', redirectTo: '' },
];
