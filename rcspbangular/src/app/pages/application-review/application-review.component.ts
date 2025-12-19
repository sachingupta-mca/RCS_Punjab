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
  WorkflowCaseDetail,
  WorkflowChecklistItem,
  WorkflowDocument,
  WorkflowHistoryEvent,
  WorkflowNote,
  WorkflowNoteRequest,
  WorkflowStageDefinition,
  WorkflowStatus,
} from '../../core/models/workflow.models';
import { AuthService } from '../../core/services/auth.service';
import { RolePermissionsService } from '../../core/services/role-permissions.service';
import { UserRolesService } from '../../core/services/user-roles.service';
import { Permission } from '../../core/models/permission.models';
import { UserProfile } from '../../core/models/user.models';

type ReviewTab = 'details' | 'proceedings' | 'docs' | 'payment' | 'timeline';

type ReviewPaneTab = 'scrutiny' | 'noting' | 'history';

type TabDescriptor<T> = {
  key: T;
  label: string;
  icon?: string;
};

type WorkflowActionConfig = {
  key: string;
  label: string;
  description: string;
  toStatus: WorkflowStatus;
  fromStatuses: WorkflowStatus[];
  remarksRequired?: boolean;
  requiresChecklist?: boolean;
  type: 'forward' | 'return' | 'reject';
  requiredPermissions?: string[];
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

type WorkflowActionViewModel = WorkflowActionConfig & {
  enabled: boolean;
};

type WorkflowProgressStage = {
  key: string;
  label: string;
  shortLabel: string;
  statuses: WorkflowStatus[];
};

type WorkflowProgressViewModel = WorkflowProgressStage & {
  completed: boolean;
};

const CASE_PERMISSION_KEYS = {
  view: 'approvals_case:view',
  actions: {
    FORWARD_ACCOUNT: 'approvals_case:action_forward_account',
    RETURN_APPLICANT: 'approvals_case:action_return_applicant',
    RESUBMIT: 'approvals_case:action_resubmit',
    FORWARD_DR: 'approvals_case:action_forward_dr',
    FORWARD_AR: 'approvals_case:action_forward_ar',
    ASSIGN_INSPECTOR: 'approvals_case:action_assign_inspector',
    INSPECTOR_SUBMIT: 'approvals_case:action_inspector_submit',
    FORWARD_DR_APPROVAL: 'approvals_case:action_forward_dr_approval',
    DR_FINAL_APPROVAL: 'approvals_case:action_dr_final_approval',
    JOINT_REJECT: 'approvals_case:action_joint_reject',
  },
} as const;

const ACTION_CONFIGS: WorkflowActionConfig[] = [
  {
    key: 'FORWARD_ACCOUNT',
    label: 'Forward to Account Officer',
    description: 'Send for fee verification',
    toStatus: 'PENDING_ACCOUNT_VERIFY',
    fromStatuses: ['SUBMITTED_NEW', 'SUBMITTED_RESUBMIT'],
    type: 'forward',
    requiredPermissions: [CASE_PERMISSION_KEYS.actions.FORWARD_ACCOUNT],
  },
  {
    key: 'RETURN_APPLICANT',
    label: 'Return to Applicant',
    description: 'Seek clarifications from the applicant',
    toStatus: 'RETURNED_APPLICANT',
    fromStatuses: [
      'SUBMITTED_NEW',
      'SUBMITTED_RESUBMIT',
      'PENDING_ACCOUNT_VERIFY',
      'PENDING_DR_REVIEW',
      'PENDING_AR_REVIEW',
      'PENDING_AR_APPROVAL',
      'PENDING_DR_APPROVAL',
    ],
    type: 'return',
    remarksRequired: true,
    requiredPermissions: [CASE_PERMISSION_KEYS.actions.RETURN_APPLICANT],
  },
  {
    key: 'RESUBMIT',
    label: 'Resubmit Application',
    description: 'Submit corrected details & documents',
    toStatus: 'SUBMITTED_RESUBMIT',
    fromStatuses: ['RETURNED_APPLICANT'],
    type: 'forward',
    remarksRequired: true,
    requiredPermissions: [CASE_PERMISSION_KEYS.actions.RESUBMIT],
  },
  {
    key: 'FORWARD_DR',
    label: 'Forward to DR',
    description: 'Move file for DR review',
    toStatus: 'PENDING_DR_REVIEW',
    fromStatuses: ['PENDING_ACCOUNT_VERIFY'],
    type: 'forward',
    requiredPermissions: [CASE_PERMISSION_KEYS.actions.FORWARD_DR],
  },
  {
    key: 'FORWARD_AR',
    label: 'Forward to AR',
    description: 'Send to AR based on jurisdiction',
    toStatus: 'PENDING_AR_REVIEW',
    fromStatuses: ['PENDING_DR_REVIEW'],
    type: 'forward',
    requiredPermissions: [CASE_PERMISSION_KEYS.actions.FORWARD_AR],
  },
  {
    key: 'ASSIGN_INSPECTOR',
    label: 'Assign Field Inspector',
    description: 'Nominate inspector for spot verification',
    toStatus: 'PENDING_INSPECTOR_VERIFY',
    fromStatuses: ['PENDING_AR_REVIEW'],
    type: 'forward',
    requiresChecklist: true,
    requiredPermissions: [CASE_PERMISSION_KEYS.actions.ASSIGN_INSPECTOR],
  },
  {
    key: 'INSPECTOR_SUBMIT',
    label: 'Submit Inspection Report',
    description: 'File field verification report',
    toStatus: 'PENDING_AR_APPROVAL',
    fromStatuses: ['PENDING_INSPECTOR_VERIFY'],
    type: 'forward',
    remarksRequired: true,
    requiredPermissions: [CASE_PERMISSION_KEYS.actions.INSPECTOR_SUBMIT],
  },
  {
    key: 'FORWARD_DR_APPROVAL',
    label: 'Forward to DR for Approval',
    description: 'Send complete file for DR approval',
    toStatus: 'PENDING_DR_APPROVAL',
    fromStatuses: ['PENDING_AR_APPROVAL'],
    type: 'forward',
    requiresChecklist: true,
    requiredPermissions: [CASE_PERMISSION_KEYS.actions.FORWARD_DR_APPROVAL],
  },
  {
    key: 'DR_FINAL_APPROVAL',
    label: 'Approve & Send for Signing',
    description: 'Mark application as approved pending digital signing',
    toStatus: 'APPROVED_PENDING_SIGNING',
    fromStatuses: ['PENDING_DR_APPROVAL'],
    type: 'forward',
    requiredPermissions: [CASE_PERMISSION_KEYS.actions.DR_FINAL_APPROVAL],
  },
  {
    key: 'JOINT_REJECT',
    label: 'Reject Application',
    description: 'Reject with remarks and notify applicant',
    toStatus: 'REJECTED',
    fromStatuses: ['PENDING_DR_APPROVAL'],
    type: 'reject',
    remarksRequired: true,
    requiredPermissions: [CASE_PERMISSION_KEYS.actions.JOINT_REJECT],
  },
];

const DEFAULT_WORKFLOW_PROGRESS_STAGES: WorkflowProgressStage[] = [
  {
    key: 'submission',
    label: 'Application Submission',
    shortLabel: 'APPL',
    statuses: ['SUBMITTED_NEW', 'SUBMITTED_RESUBMIT', 'PENDING_ACCOUNT_VERIFY'],
  },
  {
    key: 'dr-scrutiny',
    label: 'Dealing Hand Scrutiny',
    shortLabel: 'DR',
    statuses: ['PENDING_DR_REVIEW', 'RETURNED_APPLICANT'],
  },
  {
    key: 'ar-verification',
    label: 'Assistant Registrar Verification',
    shortLabel: 'AR',
    statuses: ['PENDING_AR_REVIEW', 'PENDING_INSPECTOR_VERIFY'],
  },
  {
    key: 'dr-decision',
    label: 'District Registrar Decision',
    shortLabel: 'DR',
    statuses: ['PENDING_AR_APPROVAL'],
  },
  {
    key: 'jr-final',
    label: 'Joint Registrar Final Decision',
    shortLabel: 'JR',
    statuses: ['PENDING_DR_APPROVAL', 'REJECTED'],
  },
  {
    key: 'certificate',
    label: 'Certificate Issuance',
    shortLabel: 'AR',
    statuses: ['APPROVED_PENDING_SIGNING'],
  },
];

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
  private readonly rolePermissionsService = inject(RolePermissionsService);
  private readonly userRolesService = inject(UserRolesService);
  private readonly quickActionDescriptors: QuickActionDescriptor[] = [
    {
      key: 'approve',
      label: 'Approve',
      icon: 'check_circle',
      accentClasses:
        'border-[#b8e6c7] bg-[#e7f8ed] text-[#166534] hover:bg-[#d5f3df]',
    },
    {
      key: 'reject',
      label: 'Reject',
      icon: 'close',
      accentClasses:
        'border-[#f5c4c8] bg-[#fff1f2] text-[#b42318] hover:bg-[#ffe1e3]',
    },
    {
      key: 'send-file',
      label: 'Send File',
      icon: 'upload_file',
      accentClasses:
        'border-[#c7def8] bg-[#eef5ff] text-[#1a4c86] hover:bg-[#e0edff]',
    },
    {
      key: 'raise-query',
      label: 'Raise Query',
      icon: 'question_answer',
      accentClasses:
        'border-[#ffe5b5] bg-[#fff8eb] text-[#b46900] hover:bg-[#ffeccd]',
    },
    {
      key: 'send-back',
      label: 'Send Back',
      icon: 'undo',
      accentClasses:
        'border-[#d4cfeb] bg-[#f5f3ff] text-[#5b36a4] hover:bg-[#ebe7ff]',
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
  readonly noteStatusMessage = signal('');
  readonly checklistUpdating = signal<string | null>(null);
  readonly permissionsLoading = signal(true);
  private readonly permissionKeys = signal<Set<string>>(new Set());
  readonly quickActionButtons = computed(() =>
    this.buildQuickActionButtons(this.availableActions())
  );
  readonly forwardTargets: { key: string; label: string }[] = [
    { key: 'JOINT_REGISTRAR', label: 'Joint Registrar' },
    { key: 'DEPUTY_REGISTRAR', label: 'Deputy Registrar' },
    { key: 'ASSISTANT_REGISTRAR', label: 'Assistant Registrar' },
    { key: 'INSPECTOR', label: 'Inspector' },
    { key: 'SYSTEM_ADMIN', label: 'System Admin (Technical)' },
  ];
  readonly sendFileDialogOpen = signal(false);
  readonly sendFileForwardTo = signal(this.forwardTargets[0]?.key ?? '');
  readonly sendFileRemarks = signal('');
  readonly sendFileAttachment = signal<File | null>(null);
  readonly sendFileProcessing = signal(false);
  readonly sendFileStatus = signal('');

  readonly hasCaseAccess = computed(() =>
    this.hasPermission(CASE_PERMISSION_KEYS.view, this.permissionKeys())
  );

  readonly availableActions = computed<WorkflowActionViewModel[]>(() => {
    const detail = this.caseDetail();

    if (!detail || !this.hasCaseAccess()) {
      return [];
    }

    return ACTION_CONFIGS.filter((action) => this.canPerformAction(action)).map(
      (action) => ({
        ...action,
        enabled: this.isActionEnabledForCase(action, detail),
      })
    );
  });
  readonly enabledActionCount = computed(
    () => this.availableActions().filter((action) => action.enabled).length
  );

  readonly checklistByTab = computed(() => this.caseDetail()?.checklist ?? []);

  readonly timelineSorted = computed(() =>
    (this.caseDetail()?.timeline ?? [])
      .slice()
      .sort((a, b) => a.actionOn.localeCompare(b.actionOn))
  );
  readonly documents = computed(() => this.buildDocumentList());
  readonly checklistStatusOptions: {
    value: WorkflowChecklistItem['status'];
    label: string;
  }[] = [
    { value: 'pending', label: 'Pending' },
    { value: 'verified', label: 'Verified' },
    { value: 'query', label: 'Query Raised' },
  ];

  readonly primaryTabs: TabDescriptor<ReviewTab>[] = [
    { key: 'details', label: 'Details', icon: 'info' },
    { key: 'proceedings', label: 'Proceedings', icon: 'gavel' },
    { key: 'docs', label: 'Docs', icon: 'description' },
    { key: 'payment', label: 'Payment', icon: 'payments' },
    { key: 'timeline', label: 'Timeline', icon: 'schedule' },
  ];

  readonly paneTabs: TabDescriptor<ReviewPaneTab>[] = [
    { key: 'scrutiny', label: 'Scrutiny', icon: 'task_alt' },
    { key: 'noting', label: 'Noting', icon: 'edit_note' },
    { key: 'history', label: 'History', icon: 'history' },
  ];
  readonly workflowStages = computed<WorkflowProgressStage[]>(() => {
    const customStages = this.caseDetail()?.workflowStages;
    if (!customStages?.length) {
      return DEFAULT_WORKFLOW_PROGRESS_STAGES;
    }
    return this.normalizeWorkflowStages(customStages);
  });
  readonly workflowProgress = computed<WorkflowProgressViewModel[]>(() => {
    const stages = this.workflowStages();
    const maxReached = this.getLatestWorkflowStageIndex(
      this.caseDetail(),
      stages
    );
    return stages.map((stage, index) => ({
      ...stage,
      completed: maxReached >= index,
    }));
  });

  ngOnInit(): void {
    const caseId = this.route.snapshot.paramMap.get('caseId');

    if (!caseId) {
      this.errorMessage.set('No case ID supplied.');
      this.loading.set(false);
      return;
    }
    void this.initializePermissions();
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
      console.warn('Workflow service unreachable', error);
      this.errorMessage.set(
        'Unable to load the case detail from the workflow API. Please verify the backend service is available.'
      );
      this.caseDetail.set(null);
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
    console.log('Selected action', action);
    this.selectedAction.set(action);
    this.actionRemarks.set('');
  }

  triggerQuickAction(button: QuickActionButton): void {
    console.log('Selected button', button);
    if (button.key === 'send-file') {
      this.openSendFileDialog();
      return;
    }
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
    if (!this.canPerformAction(action)) {
      this.statusMessage.set(
        'You are not allowed to perform this workflow action.'
      );
      return;
    }
    if (!this.isActionEnabledForCase(action, detail)) {
      this.statusMessage.set(
        'This workflow action is not valid for the current case status.'
      );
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

  openSendFileDialog(): void {
    this.resetSendFileForm();
    this.sendFileDialogOpen.set(true);
  }

  closeSendFileDialog(): void {
    if (this.sendFileProcessing()) {
      return;
    }
    this.sendFileDialogOpen.set(false);
  }

  handleSendFileSelection(event: Event): void {
    const input = event.target as HTMLInputElement | null;
    const file = input?.files?.[0] ?? null;
    this.sendFileAttachment.set(file);
    this.sendFileStatus.set('');
  }

  async submitSendFile(): Promise<void> {
    const detail = this.caseDetail();
    if (!detail) {
      return;
    }
    const forwardTo = this.sendFileForwardTo().trim();
    if (!forwardTo) {
      this.sendFileStatus.set('Select the officer to forward the file.');
      return;
    }
    const file = this.sendFileAttachment();
    if (!file) {
      this.sendFileStatus.set('Attach a document before forwarding the file.');
      return;
    }
    this.sendFileProcessing.set(true);
    this.sendFileStatus.set('');
    try {
      const base64Content = await this.readFileAsBase64(file);
      const response = await firstValueFrom(
        this.workflowService.forwardFile(detail.caseId, {
          forwardTo,
          remarks: this.sendFileRemarks().trim(),
          fileName: file.name,
          mimeType: file.type || 'application/octet-stream',
          fileContentBase64: base64Content,
        })
      );
      this.statusMessage.set(
        `File forwarded to ${response.forwardTo}. Reference: ${response.referenceId}.`
      );
      this.sendFileDialogOpen.set(false);
    } catch (error) {
      console.error('Unable to forward workflow file', error);
      this.sendFileStatus.set(
        'Unable to forward the file. Please try again shortly.'
      );
    } finally {
      this.sendFileProcessing.set(false);
    }
  }

  private resetSendFileForm(): void {
    this.sendFileForwardTo.set(this.forwardTargets[0]?.key ?? '');
    this.sendFileRemarks.set('');
    this.sendFileAttachment.set(null);
    this.sendFileStatus.set('');
  }

  private readFileAsBase64(file: File): Promise<string> {
    return new Promise((resolve, reject) => {
      const reader = new FileReader();
      reader.onload = () => {
        const result = reader.result;
        if (typeof result === 'string') {
          const [, data] = result.split(',');
          resolve(data || '');
        } else {
          resolve('');
        }
      };
      reader.onerror = () => reject(reader.error);
      reader.readAsDataURL(file);
    });
  }

  async addNote(): Promise<void> {
    const detail = this.caseDetail();
    if (!detail || this.noteSubmitting()) {
      return;
    }
    const message = this.newNoteMessage().trim();
    if (!message) {
      this.noteStatusMessage.set('Enter a note before saving.');
      return;
    }
    const payload: WorkflowNoteRequest = {
      message,
      visibility: 'internal',
    };
    this.noteSubmitting.set(true);
    this.noteStatusMessage.set('');
    try {
      const savedNote = await firstValueFrom(
        this.workflowService.addNote(detail.caseId, payload)
      );
      this.caseDetail.set({
        ...detail,
        notes: [savedNote, ...(detail.notes ?? [])],
      });
      this.newNoteMessage.set('');
      this.noteStatusMessage.set('Note added successfully.');
    } catch (error) {
      console.error('Unable to save workflow note', error);
      this.noteStatusMessage.set(
        'Unable to save the note. Please try again shortly.'
      );
    } finally {
      this.noteSubmitting.set(false);
    }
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

  private normalizeWorkflowStages(
    stages: WorkflowStageDefinition[]
  ): WorkflowProgressStage[] {
    const normalized: WorkflowProgressStage[] = [];
    stages.forEach((stage, index) => {
      const label = stage.label?.trim();
      const statuses = (stage.statuses ?? []).filter(
        (status): status is WorkflowStatus => Boolean(status)
      );
      if (!label || !statuses.length) {
        return;
      }
      const key = stage.key?.trim() || `stage-${index}`;
      const shortLabel =
        stage.shortLabel?.trim() || this.buildShortLabel(label);
      normalized.push({
        key,
        label,
        shortLabel,
        statuses,
      });
    });
    return normalized.length ? normalized : DEFAULT_WORKFLOW_PROGRESS_STAGES;
  }

  private buildShortLabel(label: string): string {
    const acronym = label
      .split(/\s+/)
      .filter(Boolean)
      .map((word) => word[0]?.toUpperCase() ?? '')
      .join('');
    return (acronym || label.substring(0, 4)).substring(0, 4).toUpperCase();
  }

  private getLatestWorkflowStageIndex(
    detail: WorkflowCaseDetail | null,
    stages: WorkflowProgressStage[]
  ): number {
    if (!detail) {
      return -1;
    }
    const lookup = this.buildWorkflowStageLookup(stages);
    const timelineMax = (detail.timeline ?? []).reduce((max, event) => {
      const stageIndex = this.getStageIndexForStatus(event.toStatus, lookup);
      return stageIndex > max ? stageIndex : max;
    }, -1);
    const currentIndex = this.getStageIndexForStatus(
      detail.currentStatus,
      lookup
    );
    return Math.max(timelineMax, currentIndex);
  }

  private buildWorkflowStageLookup(
    stages: WorkflowProgressStage[]
  ): Map<WorkflowStatus, number> {
    const lookup = new Map<WorkflowStatus, number>();
    stages.forEach((stage, index) => {
      stage.statuses.forEach((status) => {
        if (!lookup.has(status)) {
          lookup.set(status, index);
        }
      });
    });
    return lookup;
  }

  private getStageIndexForStatus(
    status: WorkflowStatus | null | undefined,
    lookup: Map<WorkflowStatus, number>
  ): number {
    if (!status) {
      return -1;
    }
    return lookup.get(status) ?? -1;
  }

  private handleActionResponse(response: WorkflowActionResponse): void {
    this.caseDetail.set(response.case);
    this.statusMessage.set(response.statusMessage);
  }

  private isActionEnabledForCase(
    action: WorkflowActionConfig,
    detail: WorkflowCaseDetail
  ): boolean {
    if (
      action.fromStatuses?.length &&
      !action.fromStatuses.includes(detail.currentStatus)
    ) {
      return false;
    }
    if (
      action.requiresChecklist &&
      !this.isChecklistComplete(detail.checklist)
    ) {
      return false;
    }
    return true;
  }

  private buildQuickActionButtons(
    actions: WorkflowActionViewModel[]
  ): QuickActionButton[] {
    const remaining = [...actions];
    return this.quickActionDescriptors.map((descriptor) => {
      const idx = remaining.findIndex((action) =>
        this.matchesQuickAction(descriptor.key, action)
      );
      const action = idx >= 0 ? remaining.splice(idx, 1)[0] : null;
      return { ...descriptor, action: action?.enabled ? action : null };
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

  private isChecklistComplete(items: WorkflowChecklistItem[]): boolean {
    if (!items?.length) {
      // no checklist provided, treat as already satisfied
      return true;
    }
    return items.every((item) => item.status?.toLowerCase() === 'verified');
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

  private async initializePermissions(): Promise<void> {
    this.permissionsLoading.set(true);
    try {
      const user = await this.ensureCurrentUser();
      if (!user?.id) {
        this.permissionKeys.set(new Set());
        return;
      }
      const roles = await firstValueFrom(
        this.userRolesService.getRolesForUser(user.id)
      );
      const roleId = this.parseRoleId(roles?.[0]?.id);
      if (roleId == null) {
        this.permissionKeys.set(new Set());
        return;
      }
      const permissions = await firstValueFrom(
        this.rolePermissionsService.getPermissionsForRole(roleId)
      );
      this.permissionKeys.set(this.buildPermissionKeySet(permissions));
    } catch (error) {
      console.error('Failed to load case permissions', error);
      this.permissionKeys.set(new Set());
    } finally {
      this.permissionsLoading.set(false);
    }
  }

  private hasPermission(
    permissionKey: string,
    permissionKeys: Set<string>
  ): boolean {
    const normalized = permissionKey?.toLowerCase().trim();
    if (!normalized) {
      return false;
    }
    return permissionKeys?.has(normalized) ?? false;
  }

  private canPerformAction(action: WorkflowActionConfig): boolean {
    if (!action.requiredPermissions?.length) {
      return true;
    }
    return action.requiredPermissions.some((permission) =>
      this.hasPermission(permission, this.permissionKeys())
    );
  }

  private buildPermissionKeySet(permissions: Permission[]): Set<string> {
    const keys = new Set<string>();
    for (const permission of permissions ?? []) {
      const key = permission?.permissionKey?.toLowerCase().trim();
      if (key) {
        keys.add(key);
      }
    }
    return keys;
  }

  private async ensureCurrentUser(): Promise<UserProfile | null> {
    if (this.authService.currentUser) {
      return this.authService.currentUser;
    }
    try {
      return await firstValueFrom(this.authService.loadCurrentUser());
    } catch {
      return null;
    }
  }

  private parseRoleId(
    roleId: number | string | undefined | null
  ): number | null {
    if (typeof roleId === 'number') {
      return roleId;
    }
    if (typeof roleId === 'string') {
      const numeric = Number(roleId);
      return Number.isFinite(numeric) ? numeric : null;
    }
    return null;
  }
}
