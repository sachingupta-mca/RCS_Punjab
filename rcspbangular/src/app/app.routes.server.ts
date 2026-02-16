import { RenderMode, ServerRoute } from '@angular/ssr';

export const serverRoutes: ServerRoute[] = [
  {
    path: 'dashboard/registration/:applicationId/edit',
    renderMode: RenderMode.Client,
  },
  {
    path: 'dashboard/registrations/:applicationId',
    renderMode: RenderMode.Client,
  },
  {
    path: 'dashboard/approvals/:caseId',
    renderMode: RenderMode.Client,
  },
  {
    path: 'dashboard/audit/calendar/:calendarId/edit',
    renderMode: RenderMode.Client,
  },
  {
    path: 'dashboard/amendment/:amendmentId/edit',
    renderMode: RenderMode.Client,
  },
  {
    path: 'dashboard/disputes/:caseId/edit',
    renderMode: RenderMode.Client,
  },
  {
    path: 'dashboard/audit/report-page/:id',
    renderMode: RenderMode.Client,
  },
  {
    path: 'dashboard/disputes/:caseId',
    renderMode: RenderMode.Client,
  },
  {
    path: '**',
    renderMode: RenderMode.Prerender,
  },
];
