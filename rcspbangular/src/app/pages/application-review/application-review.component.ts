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
  WorkflowActionConfig as WorkflowActionConfigDto,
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
import { environment } from '../../../environments/environment';

type ReviewTab = 'details' | 'proceedings' | 'docs' | 'payment' | 'timeline';

type ReviewPaneTab = 'scrutiny' | 'noting' | 'history';

type TabDescriptor<T> = {
  key: T;
  label: string;
  icon?: string;
};

type WorkflowActionConfig = WorkflowActionConfigDto & {
  type: 'forward' | 'return' | 'reject';
};

type QuickActionKey = 'approve' | 'reject' | 'send-file' | 'raise-query';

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

const CASE_VIEW_PERMISSION_KEY = 'approvals_case:view';
const SCRUTINY_CHECKLIST_DEFAULTS = [
  {
    key: 'document-copies',
    label: 'All Document Copies Legible & Correct',
  },
  {
    key: 'office-address',
    label: 'Field Verification of Office Address Complete',
  },
  {
    key: 'member-authenticity',
    label: 'Random Member Authenticity Check (2 Members)',
  },
  {
    key: 'area-conflict',
    label: 'No Conflict with Existing Societies in Area',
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
  private readonly rcsApiBase = environment.rcsapiBaseUrl.replace(/\/$/, '');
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
  ];

  readonly loading = signal(true);
  readonly errorMessage = signal('');
  readonly statusMessage = signal('');
  readonly caseDetail = signal<WorkflowCaseDetail | null>(null);
  readonly actionConfigs = signal<WorkflowActionConfig[]>([]);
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
  private readonly permissionIds = signal<Set<string>>(new Set());
  readonly quickActionButtons = computed(() =>
    this.buildQuickActionButtons(this.availableActions()),
  );
  readonly forwardTargets: { key: string; label: string }[] = [
    {
      key: 'DEPUTY_REGISTRAR',
      label: 'Deputy Registrar (with Verification Note)',
    },
    { key: 'ASSISTANT_REGISTRAR', label: 'Assistant Registrar' },
    { key: 'INSPECTOR', label: 'Inspector' },
    { key: 'JOINT_REGISTRAR', label: 'Joint Registrar' },
    { key: 'SYSTEM_ADMIN', label: 'System Admin (Technical)' },
  ];
  readonly sendFileDialogOpen = signal(false);
  readonly sendFileForwardTo = signal(this.forwardTargets[0]?.key ?? '');
  readonly sendFileRemarks = signal('');
  readonly sendFileAttachment = signal<File | null>(null);
  readonly sendFileProcessing = signal(false);
  readonly sendFileStatus = signal('');
  readonly queryDialogOpen = signal(false);
  readonly queryDetails = signal('');
  readonly queryDeadline = signal('');
  readonly queryAttachments = signal<File[]>([]);
  readonly queryStatus = signal('');
  readonly fieldReportFile = signal<File | null>(null);

  isFieldReportAction(action: WorkflowActionConfig): boolean {
    return (
      action.key === 'inspector:submit' || action.key === 'INSPECTOR_SUBMIT'
    );
  }

  readonly hasCaseAccess = computed(() =>
    this.hasPermissionKey(CASE_VIEW_PERMISSION_KEY, this.permissionKeys()),
  );

  readonly availableActions = computed<WorkflowActionViewModel[]>(() => {
    const detail = this.caseDetail();

    if (!detail || !this.hasCaseAccess()) {
      return [];
    }

    const actions = this.actionConfigs();
    console.log('Available Actions computation:', {
      detail: !!detail,
      hasAccess: this.hasCaseAccess(),
      totalActions: actions.length,
      permissionIdsCount: this.permissionIds().size,
    });

    return actions
      .filter((action) => action.key !== 'RETURN_PREVIOUS')
      .filter((action) => {
        const can = this.canPerformAction(action);
        if (!can && action.key === 'FORWARD_DR_APPROVAL') {
          console.log('Action filtered out:', action.key, action.permissionIds);
        }
        return can;
      })
      .map((action) => ({
        ...action,
        enabled: this.isActionEnabledForCase(action, detail),
      }));
  });
  readonly enabledActionCount = computed(
    () => this.availableActions().filter((action) => action.enabled).length,
  );

  readonly checklistByTab = computed(() => this.caseDetail()?.checklist ?? []);
  readonly hasChecklistQuery = computed(() =>
    this.checklistByTab().some((item) => item.status === 'query'),
  );
  readonly canSubmitScrutiny = computed(() => {
    const items = this.checklistByTab();
    if (!items.length) {
      return true;
    }
    return this.isChecklistComplete(items) || this.hasChecklistQuery();
  });

  readonly timelineSorted = computed(() =>
    (this.caseDetail()?.timeline ?? [])
      .slice()
      .sort((a, b) => a.actionOn.localeCompare(b.actionOn)),
  );
  readonly isApproved = computed(() => {
    const status = this.caseDetail()?.currentStatus;
    return (
      status === 'APPROVED_PENDING_SIGNING' ||
      status === 'APPROVED' ||
      status === 'AMEND_APPROVED' ||
      status === 'AC_APPROVED'
    );
  });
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
      stages,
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
    void this.loadActionConfigs();
    this.loadCase(caseId);
  }

  async loadCase(caseId: string): Promise<void> {
    this.loading.set(true);
    this.errorMessage.set('');
    try {
      const detail = await firstValueFrom(
        this.workflowService.getCaseById(caseId),
      );
      this.caseDetail.set({
        ...detail,
        checklist: this.mergeChecklistDefaults(detail.checklist),
      });
    } catch (error) {
      console.warn('Workflow service unreachable', error);
      this.errorMessage.set(
        'Unable to load the case detail from the workflow API. Please verify the backend service is available.',
      );
      this.caseDetail.set(null);
    } finally {
      this.loading.set(false);
    }
  }

  private async loadActionConfigs(): Promise<void> {
    try {
      const configs = await firstValueFrom(
        this.workflowService.getActionConfigs(),
      );
      this.actionConfigs.set(this.normalizeActionConfigs(configs));
    } catch (error) {
      console.warn('Unable to load workflow action configs', error);
      this.actionConfigs.set([]);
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
    if (this.isQueryAction(action)) {
      this.openQueryDialog();
    }
    if (this.isFieldReportAction(action)) {
      this.fieldReportFile.set(null);
    }
  }

  handleFieldReportSelection(event: Event): void {
    const input = event.target as HTMLInputElement | null;
    const file = input?.files?.[0] ?? null;
    this.fieldReportFile.set(file);
    this.statusMessage.set('');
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
    if (this.isQueryAction(action)) {
      this.openQueryDialog();
      return;
    }
    if (!this.canPerformAction(action)) {
      this.statusMessage.set(
        'You are not allowed to perform this workflow action.',
      );
      return;
    }
    if (!this.isActionEnabledForCase(action, detail)) {
      this.statusMessage.set(
        'This workflow action is not valid for the current case status.',
      );
      return;
    }
    if (
      action.requiresChecklist &&
      !this.isChecklistComplete(detail.checklist)
    ) {
      this.statusMessage.set(
        'Complete all checklist items before forwarding the case.',
      );
      return;
    }
    if (action.remarksRequired && !this.actionRemarks().trim()) {
      this.statusMessage.set('Remarks are required for this action.');
      return;
    }

    if (this.isFieldReportAction(action)) {
      if (!this.fieldReportFile()) {
        this.statusMessage.set('Please attach the field report document.');
        return;
      }

      // Upload field report first
      this.actionProcessing.set(true);
      this.statusMessage.set('Uploading field report...');

      try {
        const file = this.fieldReportFile()!;
        const base64 = await this.readFileAsBase64(file);
        await firstValueFrom(
          this.workflowService.uploadFieldReport(detail.caseId, {
            fileName: file.name,
            mimeType: file.type || 'application/octet-stream',
            fileContentBase64: base64,
          }),
        );
      } catch (err) {
        console.error('Field report upload failed', err);
        this.statusMessage.set(
          'Unable to upload field report. Please try again.',
        );
        this.actionProcessing.set(false);
        return;
      }
    }

    const payload: WorkflowActionRequest = {
      action: action.key,
      module: detail.module,
      remarks: this.actionRemarks().trim(),
      payload: { targetStatus: action.toStatus },
    };

    this.actionProcessing.set(true);
    this.statusMessage.set('');
    try {
      const response = await firstValueFrom(
        this.workflowService.performAction(detail.caseId, payload),
      );
      this.handleActionResponse(response);
    } catch (error) {
      console.error('Unable to submit workflow action', error);
      this.statusMessage.set(
        'Workflow action could not be completed. Verify backend service.',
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
        'Local status updated for preview. Sync once workflow API is available.',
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
    this.sendFileProcessing.set(true);
    this.sendFileStatus.set('');
    try {
      const file = this.sendFileAttachment();
      const base64Content = file ? await this.readFileAsBase64(file) : '';
      const response = await firstValueFrom(
        this.workflowService.forwardFile(detail.caseId, {
          forwardTo,
          remarks: this.sendFileRemarks().trim(),
          fileName: file?.name ?? 'remarks.txt',
          mimeType: file?.type || 'text/plain',
          fileContentBase64: base64Content,
        }),
      );
      this.statusMessage.set(
        `File forwarded to ${response.forwardTo}. Reference: ${response.referenceId}.`,
      );
      this.sendFileDialogOpen.set(false);
    } catch (error) {
      console.error('Unable to forward workflow file', error);
      this.sendFileStatus.set(
        'Unable to forward the file. Please try again shortly.',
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

  openQueryDialog(): void {
    this.resetQueryForm();
    this.queryDialogOpen.set(true);
  }

  closeQueryDialog(): void {
    if (this.actionProcessing()) {
      return;
    }
    this.queryDialogOpen.set(false);
    this.selectedAction.set(null);
  }

  handleQueryFilesSelection(event: Event): void {
    const input = event.target as HTMLInputElement | null;
    const files = Array.from(input?.files ?? []);
    this.queryAttachments.set(files);
    this.queryStatus.set('');
  }

  async submitQueryAction(): Promise<void> {
    const detail = this.caseDetail();
    const action = this.selectedAction();
    if (!detail || !action || !this.isQueryAction(action)) {
      return;
    }
    const message = this.queryDetails().trim();
    if (!message) {
      this.queryStatus.set('Add query details before submitting.');
      return;
    }
    const deadline = this.queryDeadline().trim();
    if (!deadline) {
      this.queryStatus.set('Set a response deadline before submitting.');
      return;
    }
    if (!this.canPerformAction(action)) {
      this.queryStatus.set('You are not allowed to perform this action.');
      return;
    }
    if (!this.isActionEnabledForCase(action, detail)) {
      this.queryStatus.set(
        'This workflow action is not valid for the current case status.',
      );
      return;
    }
    const attachments = await this.readFilesAsBase64(this.queryAttachments());
    const payload: WorkflowActionRequest = {
      action: action.key,
      module: detail.module,
      remarks: message,
      payload: {
        targetStatus: action.toStatus,
        queryDeadline: deadline,
        attachments,
      },
    };
    this.actionProcessing.set(true);
    this.queryStatus.set('');
    try {
      const response = await firstValueFrom(
        this.workflowService.performAction(detail.caseId, payload),
      );
      this.handleActionResponse(response);
      this.queryDialogOpen.set(false);
      this.selectedAction.set(null);
    } catch (error) {
      console.error('Unable to submit query action', error);
      this.queryStatus.set(
        'Unable to submit the query. Please try again shortly.',
      );
    } finally {
      this.actionProcessing.set(false);
    }
  }

  private resetQueryForm(): void {
    this.queryDetails.set(this.buildQueryTemplate());
    this.queryDeadline.set(this.buildDefaultDeadline());
    this.queryAttachments.set([]);
    this.queryStatus.set('');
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

  private async readFilesAsBase64(
    files: File[],
  ): Promise<
    { fileName: string; mimeType: string; fileContentBase64: string }[]
  > {
    if (!files.length) {
      return [];
    }
    const results = await Promise.all(
      files.map(async (file) => ({
        fileName: file.name,
        mimeType: file.type || 'application/octet-stream',
        fileContentBase64: await this.readFileAsBase64(file),
      })),
    );
    return results;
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
        this.workflowService.addNote(detail.caseId, payload),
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
        'Unable to save the note. Please try again shortly.',
      );
    } finally {
      this.noteSubmitting.set(false);
    }
  }

  async markChecklistItemStatus(
    itemId: string,
    status: WorkflowChecklistItem['status'],
  ): Promise<void> {
    const detail = this.caseDetail();
    if (!detail || this.checklistUpdating() === itemId) {
      return;
    }
    if (this.isLocalChecklistItem(itemId)) {
      this.caseDetail.set({
        ...detail,
        checklist: detail.checklist.map((item) =>
          item.id === itemId ? { ...item, status } : item,
        ),
      });
      return;
    }
    this.checklistUpdating.set(itemId);
    this.statusMessage.set('');
    try {
      const updatedItem = await firstValueFrom(
        this.workflowService.updateChecklistItem(detail.caseId, itemId, {
          status,
        }),
      );
      this.caseDetail.set({
        ...detail,
        checklist: detail.checklist.map((item) =>
          item.id === itemId ? updatedItem : item,
        ),
      });
    } catch (error) {
      console.error('Checklist update failed', error);
      this.statusMessage.set(
        'Unable to update checklist item. Please try again.',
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

  handleScrutinyPrimaryAction(): void {
    const items = this.checklistByTab();
    if (!items.length || this.isChecklistComplete(items)) {
      this.openSendFileDialog();
      return;
    }
    if (this.hasChecklistQuery()) {
      const queryAction = this.availableActions().find((action) =>
        this.matchesQuickAction('raise-query', action),
      );
      if (queryAction) {
        this.selectAction(queryAction);
        return;
      }
      this.statusMessage.set(
        'No query action is available for this case at the moment.',
      );
      return;
    }
    this.statusMessage.set(
      'Verify all checklist items or raise a query before forwarding.',
    );
  }

  private normalizeWorkflowStages(
    stages: WorkflowStageDefinition[],
  ): WorkflowProgressStage[] {
    const normalized: WorkflowProgressStage[] = [];
    stages.forEach((stage, index) => {
      const label = stage.label?.trim();
      const statuses = (stage.statuses ?? []).filter(
        (status): status is WorkflowStatus => Boolean(status),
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
    stages: WorkflowProgressStage[],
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
      lookup,
    );
    return Math.max(timelineMax, currentIndex);
  }

  private buildWorkflowStageLookup(
    stages: WorkflowProgressStage[],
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
    lookup: Map<WorkflowStatus, number>,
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

  private normalizeActionConfigs(
    configs: WorkflowActionConfigDto[],
  ): WorkflowActionConfig[] {
    return (configs ?? []).map((config) => ({
      ...config,
      type: this.getActionType(config),
      permissionIds: this.normalizePermissionIds(config.permissionIds),
    }));
  }

  private isActionEnabledForCase(
    action: WorkflowActionConfig,
    detail: WorkflowCaseDetail,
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
    actions: WorkflowActionViewModel[],
  ): QuickActionButton[] {
    const remaining = [...actions];
    return this.quickActionDescriptors.map((descriptor) => {
      const idx = remaining.findIndex((action) =>
        this.matchesQuickAction(descriptor.key, action),
      );
      const action = idx >= 0 ? remaining.splice(idx, 1)[0] : null;
      return { ...descriptor, action: action?.enabled ? action : null };
    });
  }

  private getActionType(
    action: WorkflowActionConfigDto,
  ): WorkflowActionConfig['type'] {
    const status = action.toStatus?.toUpperCase() ?? '';
    const key = action.key?.toUpperCase() ?? '';
    if (status.includes('REJECT') || key.includes('REJECT')) {
      return 'reject';
    }
    if (status.includes('RETURN') || key.includes('RETURN')) {
      return 'return';
    }
    return 'forward';
  }

  private normalizePermissionIds(
    permissionIds?: string[],
  ): string[] | undefined {
    const normalized = (permissionIds ?? [])
      .map((permissionId) => permissionId?.toLowerCase().trim())
      .filter((permissionId) => !!permissionId);
    return normalized.length ? normalized : undefined;
  }

  private matchesQuickAction(
    key: QuickActionKey,
    action: WorkflowActionConfig,
  ): boolean {
    const status = action.toStatus?.toUpperCase() ?? '';
    const actionKey = action.key?.toUpperCase() ?? '';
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
        return (
          status.includes('RETURNED_APPLICANT') ||
          actionKey.includes('RETURN_APPLICANT')
        );
    }
  }

  isQueryAction(action: WorkflowActionConfig | null): boolean {
    if (!action) {
      return false;
    }
    return this.matchesQuickAction('raise-query', action);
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

  private mergeChecklistDefaults(
    checklist: WorkflowChecklistItem[],
  ): WorkflowChecklistItem[] {
    const existing = (checklist ?? []).map((item) => ({
      ...item,
      status: this.normalizeChecklistStatus(item.status),
    }));
    if (!existing.length) {
      return SCRUTINY_CHECKLIST_DEFAULTS.map((item) => ({
        id: `local-${item.key}`,
        label: item.label,
        status: 'pending',
      }));
    }
    const normalizedExisting = new Map<string, WorkflowChecklistItem>();
    for (const item of existing) {
      normalizedExisting.set(this.normalizeChecklistLabel(item.label), item);
    }
    const used = new Set<WorkflowChecklistItem>();
    const merged: WorkflowChecklistItem[] = SCRUTINY_CHECKLIST_DEFAULTS.map(
      (item) => {
        const match = normalizedExisting.get(
          this.normalizeChecklistLabel(item.label),
        );
        if (match) {
          used.add(match);
          return {
            ...match,
            label: item.label,
          };
        }
        return {
          id: `local-${item.key}`,
          label: item.label,
          status: 'pending',
        };
      },
    );
    existing.forEach((item) => {
      if (!used.has(item)) {
        merged.push(item);
      }
    });
    return merged;
  }

  private normalizeChecklistLabel(label: string): string {
    return label
      .toLowerCase()
      .replace(/&/g, 'and')
      .replace(/[^a-z0-9]+/g, ' ')
      .trim();
  }

  private isLocalChecklistItem(itemId: string): boolean {
    return itemId.startsWith('local-');
  }

  private normalizeChecklistStatus(
    status: string | null | undefined,
  ): WorkflowChecklistItem['status'] {
    switch ((status ?? '').toLowerCase()) {
      case 'verified':
        return 'verified';
      case 'query':
        return 'query';
      default:
        return 'pending';
    }
  }

  private buildQueryTemplate(): string {
    const caseId = this.caseDetail()?.caseId ?? 'REG-AR-VERIFY';
    const queryItems = this.checklistByTab()
      .filter((item) => item.status === 'query')
      .map((item) => item.label);
    const lines = queryItems.length
      ? queryItems.map((label) => `- ${label}`)
      : ['- [Add clarification point]'];
    return [
      `Regarding application ${caseId}, please address the following points:`,
      '',
      ...lines,
      '',
      'Please provide clarification or corrected documents.',
    ].join('\n');
  }

  private buildDefaultDeadline(): string {
    const date = new Date();
    date.setDate(date.getDate() + 7);
    return date.toISOString().split('T')[0] ?? '';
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

  private resolveRcsDocumentUrl(path: string): string {
    const trimmed = path.trim();
    if (!trimmed) {
      return '';
    }
    if (/^https?:\/\//i.test(trimmed)) {
      return trimmed;
    }
    if (trimmed.startsWith(this.rcsApiBase)) {
      return trimmed;
    }
    const normalized = trimmed.startsWith('/') ? trimmed : `/${trimmed}`;
    return `${this.rcsApiBase}${normalized}`;
  }

  private isGuid(value: string): boolean {
    return /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(
      value.trim(),
    );
  }

  private getDocumentUrl(doc: WorkflowDocument): string | null {
    const explicit = doc.downloadUrl?.trim();
    if (explicit) {
      return this.resolveRcsDocumentUrl(explicit);
    }
    if (doc.id) {
      const caseId = this.caseDetail()?.caseId;
      if (caseId && this.isGuid(doc.id)) {
        return this.resolveRcsDocumentUrl(
          `/registrations/${caseId}/documents/${doc.id}/download`,
        );
      }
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
        this.permissionIds.set(new Set());
        return;
      }
      const roles = await firstValueFrom(
        this.userRolesService.getRolesForUser(user.id),
      );

      const validRoleIds = (roles ?? [])
        .map((r) => this.parseRoleId(r.id))
        .filter((id): id is number => id != null);

      if (!validRoleIds.length) {
        this.permissionKeys.set(new Set());
        this.permissionIds.set(new Set());
        return;
      }

      const permissionRequests = validRoleIds.map((roleId) =>
        firstValueFrom(
          this.rolePermissionsService.getPermissionsForRole(roleId),
        ),
      );

      const permissionsArrays = await Promise.all(permissionRequests);
      const allPermissions = permissionsArrays.flat();

      this.permissionKeys.set(this.buildPermissionKeySet(allPermissions));
      this.permissionIds.set(this.buildPermissionIdSet(allPermissions));
    } catch (error) {
      console.error('Failed to load case permissions', error);
      this.permissionKeys.set(new Set());
      this.permissionIds.set(new Set());
    } finally {
      this.permissionsLoading.set(false);
    }
  }

  private hasPermissionKey(
    permissionKey: string,
    permissionKeys: Set<string>,
  ): boolean {
    const normalized = permissionKey?.toLowerCase().trim();
    if (!normalized) {
      return false;
    }
    return permissionKeys?.has(normalized) ?? false;
  }

  private canPerformAction(action: WorkflowActionConfig): boolean {
    if (!action.permissionIds?.length) {
      return true;
    }
    const permissionIds = this.permissionIds();
    return action.permissionIds.some((permissionId) =>
      permissionIds.has(permissionId.toLowerCase()),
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

  private buildPermissionIdSet(permissions: Permission[]): Set<string> {
    const ids = new Set<string>();
    for (const permission of permissions ?? []) {
      const id = permission?.id?.toLowerCase().trim();
      if (id) {
        ids.add(id);
      }
    }
    return ids;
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
    roleId: number | string | undefined | null,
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
