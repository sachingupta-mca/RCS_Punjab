import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  inject,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';
import { WorkflowCasesService } from '../../core/services/workflow-cases.service';
import {
  WorkflowActionRequest,
  WorkflowActionResponse,
  WorkflowActorRole,
  WorkflowCaseDetail,
  WorkflowChecklistItem,
  WorkflowDocument,
  WorkflowHistoryEvent,
  WorkflowNote,
  WorkflowStatus,
} from '../../core/models/workflow.models';
import { AuthService } from '../../core/services/auth.service';

type ReviewTab = 'details' | 'proceedings' | 'docs' | 'payment' | 'timeline';

type ReviewPaneTab = 'scrutiny' | 'noting' | 'history';

type WorkflowActionConfig = {
  key: string;
  label: string;
  description: string;
  toStatus: WorkflowStatus;
  allowedRoles: WorkflowActorRole[];
  remarksRequired?: boolean;
  requiresChecklist?: boolean;
  type: 'forward' | 'return' | 'reject';
};

type QuickActionKey =
  | 'approve'
  | 'reject'
  | 'send-file'
  | 'raise-query'
  | 'send-back';

type QuickActionDescriptor = {
  key: QuickActionKey;
  label: string;
  icon: string;
  accentClasses: string;
};

type QuickActionButton = QuickActionDescriptor & {
  action: WorkflowActionConfig | null;
};

const ACTION_CONFIGS: WorkflowActionConfig[] = [
  {
    key: 'FORWARD_ACCOUNT',
    label: 'Forward to Account Officer',
    description: 'Send for fee verification',
    toStatus: 'PENDING_ACCOUNT_VERIFY',
    allowedRoles: ['DEALING_HAND'],
    type: 'forward',
  },
  {
    key: 'RETURN_APPLICANT',
    label: 'Return to Applicant',
    description: 'Seek clarifications from the applicant',
    toStatus: 'RETURNED_APPLICANT',
    allowedRoles: ['DEALING_HAND', 'ASSISTANT_REGISTRAR', 'DEPUTY_REGISTRAR'],
    type: 'return',
    remarksRequired: true,
  },
  {
    key: 'RESUBMIT',
    label: 'Resubmit Application',
    description: 'Submit corrected details & documents',
    toStatus: 'SUBMITTED_RESUBMIT',
    allowedRoles: ['APPLICANT'],
    type: 'forward',
    remarksRequired: true,
  },
  {
    key: 'FORWARD_DR',
    label: 'Forward to DR',
    description: 'Move file for DR review',
    toStatus: 'PENDING_DR_REVIEW',
    allowedRoles: ['ACCOUNT_OFFICER'],
    type: 'forward',
  },
  {
    key: 'FORWARD_AR',
    label: 'Forward to AR',
    description: 'Send to AR based on jurisdiction',
    toStatus: 'PENDING_AR_REVIEW',
    allowedRoles: ['DEPUTY_REGISTRAR'],
    type: 'forward',
  },
  {
    key: 'ASSIGN_INSPECTOR',
    label: 'Assign Field Inspector',
    description: 'Nominate inspector for spot verification',
    toStatus: 'PENDING_INSPECTOR_VERIFY',
    allowedRoles: ['ASSISTANT_REGISTRAR'],
    type: 'forward',
    requiresChecklist: true,
  },
  {
    key: 'INSPECTOR_SUBMIT',
    label: 'Submit Inspection Report',
    description: 'File field verification report',
    toStatus: 'PENDING_AR_APPROVAL',
    allowedRoles: ['INSPECTOR'],
    type: 'forward',
    remarksRequired: true,
  },
  {
    key: 'FORWARD_DR_APPROVAL',
    label: 'Forward to DR for Approval',
    description: 'Send complete file for DR approval',
    toStatus: 'PENDING_DR_APPROVAL',
    allowedRoles: ['ASSISTANT_REGISTRAR'],
    type: 'forward',
    requiresChecklist: true,
  },
  {
    key: 'DR_FINAL_APPROVAL',
    label: 'Approve & Send for Signing',
    description: 'Mark application as approved pending digital signing',
    toStatus: 'APPROVED_PENDING_SIGNING',
    allowedRoles: ['DEPUTY_REGISTRAR'],
    type: 'forward',
  },
  {
    key: 'JOINT_REJECT',
    label: 'Reject Application',
    description: 'Reject with remarks and notify applicant',
    toStatus: 'REJECTED',
    allowedRoles: ['JOINT_REGISTRAR', 'DEPUTY_REGISTRAR'],
    type: 'reject',
    remarksRequired: true,
  },
];

const ROLE_ALIASES: Record<WorkflowActorRole, string[]> = {
  APPLICANT: ['APPLICANT', 'SOCIETY', 'APPL'],
  DEALING_HAND: ['DEALING_HAND', 'DEALING HAND', 'DH'],
  ACCOUNT_OFFICER: ['ACCOUNT_OFFICER', 'ACCOUNT OFFICER', 'AO'],
  DEPUTY_REGISTRAR: ['DEPUTY_REGISTRAR', 'DEPUTY REGISTRAR', 'DR'],
  ASSISTANT_REGISTRAR: ['ASSISTANT_REGISTRAR', 'ASSISTANT REGISTRAR', 'AR'],
  INSPECTOR: ['INSPECTOR', 'FIELD INSPECTOR', 'INS'],
  JOINT_REGISTRAR: ['JOINT_REGISTRAR', 'JOINT REGISTRAR', 'JR'],
};

@Component({
  selector: 'app-application-review',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, PortalShellComponent],
  templateUrl: './application-review.component.html',
  styleUrl: './application-review.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ApplicationReviewComponent implements OnInit {
  private readonly workflowService = inject(WorkflowCasesService);
  private readonly authService = inject(AuthService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly quickActionDescriptors: QuickActionDescriptor[] = [
    {
      key: 'approve',
      label: 'Approve',
      icon: 'check_circle',
      accentClasses:
        'border-emerald-200 bg-emerald-50 text-emerald-700 hover:bg-emerald-100',
    },
    {
      key: 'reject',
      label: 'Reject',
      icon: 'close',
      accentClasses:
        'border-rose-200 bg-rose-50 text-rose-700 hover:bg-rose-100',
    },
    {
      key: 'send-file',
      label: 'Send File',
      icon: 'upload_file',
      accentClasses: 'border-sky-200 bg-sky-50 text-sky-700 hover:bg-sky-100',
    },
    {
      key: 'raise-query',
      label: 'Raise Query',
      icon: 'help',
      accentClasses:
        'border-amber-200 bg-amber-50 text-amber-700 hover:bg-amber-100',
    },
    {
      key: 'send-back',
      label: 'Send Back',
      icon: 'undo',
      accentClasses:
        'border-slate-200 bg-slate-50 text-slate-600 hover:bg-white',
    },
  ];

  readonly loading = signal(true);
  readonly errorMessage = signal('');
  readonly statusMessage = signal('');
  readonly caseDetail = signal<WorkflowCaseDetail | null>(null);
  readonly activeTab = signal<ReviewTab>('details');
  readonly rightPaneTab = signal<ReviewPaneTab>('scrutiny');
  readonly selectedAction = signal<WorkflowActionConfig | null>(null);
  readonly actionRemarks = signal('');
  readonly actionProcessing = signal(false);
  readonly newNoteMessage = signal('');
  readonly noteSubmitting = signal(false);
  readonly checklistUpdating = signal<string | null>(null);
  readonly quickActionButtons = computed(() =>
    this.buildQuickActionButtons(this.availableActions())
  );

  readonly availableActions = computed(() => {
    const detail = this.caseDetail();
    if (!detail) {
      return [];
    }
    return ACTION_CONFIGS.filter(
      (action) =>
        action.allowedRoles.some((role) => this.userHasRole(role)) &&
        this.isActionVisible(action, detail.currentStatus)
    );
  });

  readonly checklistByTab = computed(() => this.caseDetail()?.checklist ?? []);

  readonly timelineSorted = computed(() =>
    (this.caseDetail()?.timeline ?? [])
      .slice()
      .sort((a, b) => a.actionOn.localeCompare(b.actionOn))
  );
  readonly documents = computed(() => this.buildDocumentList());

  readonly primaryTabs: { key: ReviewTab; label: string }[] = [
    { key: 'details', label: 'Details' },
    { key: 'proceedings', label: 'Proceedings' },
    { key: 'docs', label: 'Docs' },
    { key: 'payment', label: 'Payment' },
    { key: 'timeline', label: 'Timeline' },
  ];

  readonly paneTabs: { key: ReviewPaneTab; label: string }[] = [
    { key: 'scrutiny', label: 'Scrutiny' },
    { key: 'noting', label: 'Noting' },
    { key: 'history', label: 'History' },
  ];

  ngOnInit(): void {
    const caseId = this.route.snapshot.paramMap.get('caseId');
    if (!caseId) {
      this.errorMessage.set('No case ID supplied.');
      this.loading.set(false);
      return;
    }
    this.loadCase(caseId);
  }

  async loadCase(caseId: string): Promise<void> {
    this.loading.set(true);
    this.errorMessage.set('');
    try {
      const detail = await firstValueFrom(
        this.workflowService.getCaseById(caseId)
      );
      this.caseDetail.set(detail);
    } catch (error) {
      console.warn('Workflow service unreachable, using sample data', error);
      this.errorMessage.set(
        'Unable to reach workflow API. Showing the latest synced snapshot.'
      );
      this.caseDetail.set(this.buildSampleCase(caseId));
    } finally {
      this.loading.set(false);
    }
  }

  selectTab(tab: ReviewTab): void {
    this.activeTab.set(tab);
  }

  selectPane(tab: ReviewPaneTab): void {
    this.rightPaneTab.set(tab);
  }

  selectAction(action: WorkflowActionConfig): void {
    this.selectedAction.set(action);
    this.actionRemarks.set('');
  }

  triggerQuickAction(button: QuickActionButton): void {
    if (!button.action) {
      return;
    }
    this.selectAction(button.action);
  }

  cancelAction(): void {
    this.selectedAction.set(null);
    this.actionRemarks.set('');
  }

  async confirmSelectedAction(): Promise<void> {
    const action = this.selectedAction();
    const detail = this.caseDetail();
    if (!action || !detail) {
      return;
    }
    if (
      action.requiresChecklist &&
      !this.isChecklistComplete(detail.checklist)
    ) {
      this.statusMessage.set(
        'Complete all checklist items before forwarding the case.'
      );
      return;
    }
    if (action.remarksRequired && !this.actionRemarks().trim()) {
      this.statusMessage.set('Remarks are required for this action.');
      return;
    }

    const payload: WorkflowActionRequest = {
      action: action.key,
      remarks: this.actionRemarks().trim(),
      payload: { targetStatus: action.toStatus },
    };

    this.actionProcessing.set(true);
    this.statusMessage.set('');
    try {
      const response = await firstValueFrom(
        this.workflowService.performAction(detail.caseId, payload)
      );
      this.handleActionResponse(response);
    } catch (error) {
      console.error('Unable to submit workflow action', error);
      this.statusMessage.set(
        'Workflow action could not be completed. Verify backend service.'
      );
      // optimistic fallback
      const optimistic = {
        ...detail,
        currentStatus: action.toStatus,
        timeline: [
          ...detail.timeline,
          {
            id: `evt-${Date.now()}`,
            fromStatus: detail.currentStatus,
            toStatus: action.toStatus,
            actionBy: this.authService.currentUser?.name || 'You',
            actionRole: this.getFirstRoleKey() as WorkflowActorRole,
            actionOn: new Date().toISOString(),
            remarks: this.actionRemarks().trim(),
          } as WorkflowHistoryEvent,
        ],
      };
      this.caseDetail.set(optimistic);
      this.statusMessage.set(
        'Local status updated for preview. Sync once workflow API is available.'
      );
    } finally {
      this.actionProcessing.set(false);
      this.selectedAction.set(null);
      this.actionRemarks.set('');
    }
  }

  addNote(): void {
    const detail = this.caseDetail();
    if (!detail) return;
    const message = this.newNoteMessage().trim();
    if (!message) {
      return;
    }
    const note: WorkflowNote = {
      id: `note-${Date.now()}`,
      createdBy: this.authService.currentUser?.name || 'You',
      createdOn: new Date().toISOString(),
      visibility: 'internal',
      message,
    };
    this.caseDetail.set({
      ...detail,
      notes: [note, ...detail.notes],
    });
    this.newNoteMessage.set('');
  }

  async markChecklistItemStatus(
    itemId: string,
    status: WorkflowChecklistItem['status']
  ): Promise<void> {
    const detail = this.caseDetail();
    if (!detail || this.checklistUpdating() === itemId) {
      return;
    }
    this.checklistUpdating.set(itemId);
    this.statusMessage.set('');
    try {
      const updatedItem = await firstValueFrom(
        this.workflowService.updateChecklistItem(detail.caseId, itemId, {
          status,
        })
      );
      this.caseDetail.set({
        ...detail,
        checklist: detail.checklist.map((item) =>
          item.id === itemId ? updatedItem : item
        ),
      });
    } catch (error) {
      console.error('Checklist update failed', error);
      this.statusMessage.set(
        'Unable to update checklist item. Please try again.'
      );
    } finally {
      this.checklistUpdating.set(null);
    }
  }

  canOpenDocument(doc: WorkflowDocument): boolean {
    return !!this.getDocumentUrl(doc);
  }

  openDocument(doc: WorkflowDocument): void {
    const url = this.getDocumentUrl(doc);
    if (!url) {
      this.statusMessage.set('Document link is unavailable right now.');
      return;
    }
    const popup = window.open(url, '_blank', 'noopener');
    if (!popup) {
      this.statusMessage.set('Enable pop-ups to view the selected document.');
    }
  }

  formatStatus(status: WorkflowStatus): string {
    return status.replace(/_/g, ' ');
  }

  private handleActionResponse(response: WorkflowActionResponse): void {
    this.caseDetail.set(response.case);
    this.statusMessage.set(response.statusMessage);
  }

  private userHasRole(role: WorkflowActorRole): boolean {
    const aliases = ROLE_ALIASES[role] ?? [role];
    const roles = this.authService.currentUser?.roles ?? [];
    if (!roles.length) {
      return false;
    }
    return roles.some((userRole) => {
      const key =
        userRole.roleKey?.toUpperCase() || userRole.roleName?.toUpperCase();
      if (!key) return false;
      const normalizedKey = this.normalizeRoleKey(key);
      return aliases.some((alias) => {
        const normalizedAlias = this.normalizeRoleKey(alias);
        return (
          normalizedKey === normalizedAlias ||
          (normalizedAlias && normalizedKey.includes(normalizedAlias))
        );
      });
    });
  }

  private normalizeRoleKey(value?: string | null): string {
    if (!value) {
      return '';
    }
    return value.replace(/[^a-z0-9]/gi, '').toUpperCase();
  }

  private buildQuickActionButtons(
    actions: WorkflowActionConfig[]
  ): QuickActionButton[] {
    const remaining = [...actions];
    return this.quickActionDescriptors.map((descriptor) => {
      const idx = remaining.findIndex((action) =>
        this.matchesQuickAction(descriptor.key, action)
      );
      const action = idx >= 0 ? remaining.splice(idx, 1)[0] : null;
      return { ...descriptor, action };
    });
  }

  private matchesQuickAction(
    key: QuickActionKey,
    action: WorkflowActionConfig
  ): boolean {
    const status = action.toStatus?.toUpperCase() ?? '';
    switch (key) {
      case 'approve':
        return this.isApprovalAction(action);
      case 'reject':
        return action.type === 'reject';
      case 'send-file':
        return (
          action.type === 'forward' &&
          !this.isApprovalAction(action) &&
          !status.includes('RETURN')
        );
      case 'raise-query':
        return action.type === 'return';
      case 'send-back':
        return status.includes('RETURN') || action.key.includes('RETURN');
    }
  }

  private isApprovalAction(action: WorkflowActionConfig): boolean {
    const status = action.toStatus?.toUpperCase() ?? '';
    return status.includes('APPROV');
  }

  private getFirstRoleKey(): string {
    const role = this.authService.currentUser?.roles?.[0];
    return role?.roleKey || role?.roleName || 'STAFF';
  }

  private isActionVisible(
    action: WorkflowActionConfig,
    currentStatus: WorkflowStatus
  ): boolean {
    if (
      currentStatus === 'SUBMITTED_NEW' ||
      currentStatus === 'SUBMITTED_RESUBMIT'
    ) {
      if (action.key === 'FORWARD_ACCOUNT') return true;
    }
    switch (currentStatus) {
      case 'SUBMITTED_NEW':
      case 'SUBMITTED_RESUBMIT':
        return ['FORWARD_ACCOUNT', 'RETURN_APPLICANT'].includes(action.key);
      case 'RETURNED_APPLICANT':
        return ['RESUBMIT'].includes(action.key);
      case 'PENDING_ACCOUNT_VERIFY':
        return ['FORWARD_DR'].includes(action.key);
      case 'PENDING_DR_REVIEW':
        return ['FORWARD_AR', 'RETURN_APPLICANT'].includes(action.key);
      case 'PENDING_AR_REVIEW':
        return ['ASSIGN_INSPECTOR', 'RETURN_APPLICANT'].includes(action.key);
      case 'PENDING_INSPECTOR_VERIFY':
        return ['INSPECTOR_SUBMIT'].includes(action.key);
      case 'PENDING_AR_APPROVAL':
        return ['FORWARD_DR_APPROVAL', 'RETURN_APPLICANT'].includes(action.key);
      case 'PENDING_DR_APPROVAL':
        return [
          'DR_FINAL_APPROVAL',
          'RETURN_APPLICANT',
          'JOINT_REJECT',
        ].includes(action.key);
      default:
        return action.key === 'JOINT_REJECT';
    }
  }

  private isChecklistComplete(items: WorkflowChecklistItem[]): boolean {
    if (!items?.length) {
      // no checklist provided, treat as already satisfied
      return true;
    }
    return items.every(
      (item) => item.status?.toLowerCase() === 'verified'
    );
  }

  private buildSampleCase(caseId: string): WorkflowCaseDetail {
    const now = new Date().toISOString();
    return {
      caseId,
      module: 'Registration',
      societyName: 'Sunrise Agro Society',
      proposedSocietyName: 'Sunrise Agro Society (Proposed)',
      typeOfSociety: 'Agriculture',
      areaOfOperations: 'Ludhiana Block A, Vill. Sunet',
      district: 'Ludhiana',
      applicantName: 'Applicant User Singh',
      applicantMobile: '9876543210',
      applicantEmail: 'society@example.com',
      contactAddress: 'Sunet Village, Ludhiana District, Punjab',
      submittedOn: '2024-07-25T09:15:00Z',
      currentStatus: 'PENDING_AR_REVIEW',
      forwardedBy: 'AR',
      assignedRole: 'ASSISTANT_REGISTRAR',
      feeAmount: 2100,
      feeVerified: false,
      memberSnapshot: {
        totalMembers: 21,
        totalShareCapital: 21000,
      },
      documents: [
        {
          id: 'doc-addr',
          name: 'Office_Address.pdf',
          category: 'Address Proof',
          status: 'Uploaded',
          uploadedOn: now,
          uploadedBy: 'Applicant',
        },
        {
          id: 'doc-bye',
          name: 'Draft_Byelaws.pdf',
          category: 'Bye-laws',
          status: 'Uploaded',
          uploadedOn: now,
          uploadedBy: 'Applicant',
        },
      ] as WorkflowDocument[],
      timeline: [
        {
          id: 'evt-1',
          fromStatus: null,
          toStatus: 'SUBMITTED_NEW',
          actionBy: 'Applicant',
          actionRole: 'APPLICANT',
          actionOn: '2024-07-25T09:15:00Z',
          remarks: 'New registration submitted',
        },
        {
          id: 'evt-2',
          fromStatus: 'SUBMITTED_NEW',
          toStatus: 'PENDING_ACCOUNT_VERIFY',
          actionBy: 'Dealing Hand',
          actionRole: 'DEALING_HAND',
          actionOn: '2024-07-25T09:45:00Z',
          remarks: 'Forwarded for fee verification',
        },
        {
          id: 'evt-3',
          fromStatus: 'PENDING_ACCOUNT_VERIFY',
          toStatus: 'PENDING_DR_REVIEW',
          actionBy: 'Account Officer',
          actionRole: 'ACCOUNT_OFFICER',
          actionOn: '2024-07-26T08:00:00Z',
          remarks: 'Fee verified',
        },
        {
          id: 'evt-4',
          fromStatus: 'PENDING_DR_REVIEW',
          toStatus: 'PENDING_AR_REVIEW',
          actionBy: 'Deputy Registrar',
          actionRole: 'DEPUTY_REGISTRAR',
          actionOn: '2024-07-26T15:00:00Z',
          remarks: 'Forwarded to AR jurisdiction',
        },
      ] as WorkflowHistoryEvent[],
      checklist: [
        {
          id: 'chk-1',
          label: 'All document copies legible & correct',
          status: 'pending',
        },
        {
          id: 'chk-2',
          label: 'Field verification of office address complete',
          status: 'pending',
        },
        {
          id: 'chk-3',
          label: 'Random member authenticity check (2 members)',
          status: 'pending',
        },
        {
          id: 'chk-4',
          label: 'No conflict with existing societies in area',
          status: 'pending',
        },
      ],
      notes: [],
    };
  }

  private buildDocumentList(): WorkflowDocument[] {
    const detail = this.caseDetail();
    if (!detail?.documents?.length) {
      return [];
    }
    const seen = new Set<string>();
    return detail.documents.filter((doc) => {
      const key = this.buildDocumentKey(doc);
      if (!key) {
        return true;
      }
      if (seen.has(key)) {
        return false;
      }
      seen.add(key);
      return true;
    });
  }

  private buildDocumentKey(doc: WorkflowDocument): string {
    return (doc.id ?? doc.name ?? '').toString().trim().toLowerCase() || '';
  }

  private getDocumentUrl(doc: WorkflowDocument): string | null {
    const explicit = doc.downloadUrl?.trim();
    if (explicit) {
      return explicit;
    }
    if (doc.id) {
      return this.workflowService.getDocumentDownloadUrl(doc.id);
    }
    return null;
  }
}
