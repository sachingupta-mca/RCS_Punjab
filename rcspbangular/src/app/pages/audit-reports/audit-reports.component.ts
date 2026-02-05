import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  inject,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import {
  FormArray,
  FormControl,
  FormGroup,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';
import { AuditReportService } from '../../core/services/audit-report.service';
import { AuthService } from '../../core/services/auth.service';
import { AuditCalendarService } from '../../core/services/audit-calendar.service';
import { AuditCalendar } from '../../core/models/audit-module.models';
import {
  AuditReport,
  AuditReportCreateRequest,
  AuditReportUpdateRequest,
  AuditParaCreateRequest,
} from '../../core/models/audit-module.models';
import { Router } from '@angular/router';

@Component({
  selector: 'app-audit-reports',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, PortalShellComponent],
  templateUrl: './audit-reports.component.html',
  styleUrl: './audit-reports.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})

export class AuditReportsComponent implements OnInit {
  private readonly calendarService = inject(AuditCalendarService);
  private readonly reportService = inject(AuditReportService);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly fb = inject(NonNullableFormBuilder);
  readonly reports = signal<AuditReport[]>([]);
  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly errorMessage = signal('');
  readonly statusMessage = signal('');
  readonly editingReportId = signal<number | null>(null);

  readonly pageNumber = signal(1);
  readonly pageSize = signal(10);
  readonly totalCount = signal(0);
  readonly reportIdFilter = signal('');
  readonly statusFilter = signal('');

  readonly totalPages = computed(() =>
    Math.ceil(this.totalCount() / this.pageSize())
  );

  readonly upcomingAudits = signal<AuditCalendar[]>([]);
  readonly upcomingLoading = signal(false);
  readonly upcomingReports = computed(() => 
    this.reports().filter(r => r.status !== 'COMPLETED')
  );
  readonly completedReports = computed(() => 
    this.reports().filter(r => r.status === 'COMPLETED')
  );
  

  readonly reportForm = this.fb.group({
    calendarId: [0, [Validators.required, Validators.min(1)]],
    reportType: ['NORMAL', [Validators.required]],
    normalAuditType: [''],
    specialAuditType: [''],
    reportContentStructured: [''],
    reportContentFreeText: [''],
    paras: this.fb.array<FormGroup<ParaFormGroup>>([]),
  });

  get parasArray(): FormArray<FormGroup<ParaFormGroup>> {
    return this.reportForm.controls.paras;
  }

  ngOnInit(): void {
    this.loadReports();
    this.loadUpcomingAudits();
  }

  
  async loadUpcomingAudits(): Promise<void> {
    const userId = this.authService.currentUser?.id ?? this.authService.userId;
    if (!userId) return;

    this.upcomingLoading.set(true);
    try {
      // 3. FIX: Cast the response to AuditCalendarView[]
      const data = await firstValueFrom(
        this.calendarService.getApprovedListForInspector(userId)
      );
      // We force cast here because the runtime data has the fields, even if the strict generic doesn't
      this.upcomingAudits.set((data as unknown) as AuditCalendar[]); 
    } catch (error) {
      console.error('Failed to load upcoming audits', error);
    } finally {
      this.upcomingLoading.set(false);
    }
  }

  startAudit(audit: AuditCalendar): void {
    this.editingReportId.set(null);
    this.reportForm.reset();
    
    this.reportForm.patchValue({
      calendarId: audit.calendarId as any, 
      reportType: 'NORMAL',
      normalAuditType: audit.societyTypeName || 'Annual Audit' 
    });

    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  async loadReports(): Promise<void> {
    this.loading.set(true);
    this.errorMessage.set('');
    try {
      const reportId = Number(this.reportIdFilter());
      const response = await firstValueFrom(
        this.reportService.getReportList({
          page: this.pageNumber(),
          pageSize: this.pageSize(),
          reportId: !Number.isNaN(reportId) && reportId > 0 ? reportId : undefined,
          status: this.statusFilter() || undefined,
        })
      );
      const items = Array.isArray(response)
        ? response
        : response.items ?? [];
      this.reports.set(items);
      this.totalCount.set(response.totalCount ?? items.length);
    } catch (error: any) {
      this.errorMessage.set(
        error?.error?.message ??
          error?.message ??
          'Unable to load audit reports.'
      );
    } finally {
      this.loading.set(false);
    }
  }

  onPageChange(page: number): void {
    this.pageNumber.set(page);
    this.loadReports();
  }

  addPara(): void {
    this.parasArray.push(
      this.fb.group({
        paraNumber: new FormControl(this.parasArray.length + 1, {
          nonNullable: true,
          validators: [Validators.required, Validators.min(1)],
        }),
        paraDescription: new FormControl('', {
          nonNullable: true,
          validators: [Validators.required, Validators.maxLength(500)],
        }),
        amountInvolved: new FormControl<number | null>(null),
      })
    );
  }

  removePara(index: number): void {
    this.parasArray.removeAt(index);
  }

  async submitReport(): Promise<void> {
    this.statusMessage.set('');
    this.errorMessage.set('');
    if (this.reportForm.invalid) {
      this.reportForm.markAllAsTouched();
      return;
    }

    const userId = this.authService.currentUser?.id ?? this.authService.userId;
    if (!userId) {
      this.errorMessage.set('Unable to identify the current user.');
      return;
    }

    const formValue = this.reportForm.getRawValue();
    let structuredContent: any = undefined;
    if (formValue.reportContentStructured?.trim()) {
      try {
        structuredContent = JSON.parse(formValue.reportContentStructured);
      } catch {
        this.errorMessage.set('Structured content must be valid JSON.');
        return;
      }
    }

    this.saving.set(true);
    try {
      if (this.editingReportId()) {
        const updatePayload: AuditReportUpdateRequest = {
          reportId: this.editingReportId() ?? 0,
          reportType: formValue.reportType as 'NORMAL' | 'SPECIAL',
          normalAuditType: formValue.normalAuditType || undefined,
          specialAuditType: formValue.specialAuditType || undefined,
          reportContentStructured: formValue.reportContentStructured || undefined,
          reportContentFreeText: formValue.reportContentFreeText || undefined,
          usedID: userId,
          status: true,
          paras: this.buildParasPayload(),
        };
        await firstValueFrom(this.reportService.updateDraft(updatePayload));
        this.statusMessage.set('Audit report draft updated.');
      } else {
        const createPayload: AuditReportCreateRequest = {
          calendarId: formValue.calendarId,
          reportType: formValue.reportType as 'NORMAL' | 'SPECIAL',
          normalAuditType: formValue.normalAuditType || undefined,
          specialAuditType: formValue.specialAuditType || undefined,
          reportContentStructured: structuredContent,
          reportContentFreeText: formValue.reportContentFreeText || undefined,
          usedID: userId,
          statusValue: 0,
          paras: this.buildParasPayload(),
        };
        await firstValueFrom(this.reportService.saveDraft(createPayload));
        this.statusMessage.set('Audit report draft created.');
      }
      this.resetForm();
      await this.loadReports();
    } catch (error: any) {
      this.errorMessage.set(
        error?.error?.message ??
          error?.message ??
          'Unable to save the audit report.'
      );
    } finally {
      this.saving.set(false);
    }
  }

  editReport(report: AuditReport): void {
    this.editingReportId.set(report.reportId);
    this.reportForm.reset({
      calendarId: report.calendarId,
      reportType: report.reportType,
      normalAuditType: report.normalAuditType ?? '',
      specialAuditType: report.specialAuditType ?? '',
      reportContentStructured: report.reportContentStructured
        ? JSON.stringify(report.reportContentStructured, null, 2)
        : '',
      reportContentFreeText: report.reportContentFreeText ?? '',
      paras: [],
    });
    this.parasArray.clear();
    (report.paras ?? []).forEach((para) => {
      this.parasArray.push(
        this.fb.group({
          paraNumber: new FormControl(para.paraNumber, {
            nonNullable: true,
            validators: [Validators.required, Validators.min(1)],
          }),
          paraDescription: new FormControl(para.paraDescription, {
            nonNullable: true,
            validators: [Validators.required, Validators.maxLength(500)],
          }),
          amountInvolved: new FormControl<number | null>(
            para.amountInvolved ?? null
          ),
        })
      );
    });
    this.statusMessage.set('');
    this.errorMessage.set('');
  }

  cancelEditing(): void {
    this.resetForm();
  }

  async submitForVerification(reportId: number): Promise<void> {
    this.errorMessage.set('');
    try {
      await firstValueFrom(this.reportService.submitReport(reportId));
      await this.loadReports();
    } catch (error: any) {
      this.errorMessage.set(
        error?.error?.message ??
          error?.message ??
          'Unable to submit the report for verification.'
      );
    }
  }

  async deleteReport(reportId: number): Promise<void> {
    const confirmed = confirm('Delete this audit report draft?');
    if (!confirmed) {
      return;
    }
    const userId = this.authService.currentUser?.id ?? this.authService.userId;
    if (!userId) {
      this.errorMessage.set('Unable to identify the current user.');
      return;
    }
    try {
      await firstValueFrom(
        this.reportService.deleteDraft({
          reportId,
          usedID: userId,
          status: false,
        })
      );
      await this.loadReports();
    } catch (error: any) {
      this.errorMessage.set(
        error?.error?.message ??
          error?.message ??
          'Unable to delete the audit report.'
      );
    }
  }

  navigateToVerificationQueue(): void {
    this.router.navigate(['/dashboard/audit/reports/verification']);
  }

  private resetForm(): void {
    this.editingReportId.set(null);
    this.reportForm.reset({
      calendarId: 0,
      reportType: 'NORMAL',
      normalAuditType: '',
      specialAuditType: '',
      reportContentStructured: '',
      reportContentFreeText: '',
      paras: [],
    });
    this.parasArray.clear();
  }

  private buildParasPayload(): AuditParaCreateRequest[] {
    return this.parasArray.controls.map((control) => ({
      paraNumber: control.controls.paraNumber.value,
      paraDescription: control.controls.paraDescription.value,
      amountInvolved: control.controls.amountInvolved.value ?? undefined,
    }));
  }
}

type ParaFormGroup = {
  paraNumber: FormControl<number>;
  paraDescription: FormControl<string>;
  amountInvolved: FormControl<number | null>;
};
