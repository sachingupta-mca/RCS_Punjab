import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  computed,
  inject,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import {
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';
import { AuditCalendarService } from '../../core/services/audit-calendar.service';
import { AuthService } from '../../core/services/auth.service';
import {
  AuditCalendar,
  AuditCalendarCreateRequest,
} from '../../core/models/audit-module.models';

@Component({
  selector: 'app-audit-calendar-editor',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, PortalShellComponent],
  templateUrl: './audit-calendar-editor.component.html',
  styleUrl: './audit-calendar-editor.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AuditCalendarEditorComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  private readonly auditCalendarService = inject(AuditCalendarService);
  private readonly authService = inject(AuthService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly fb = inject(NonNullableFormBuilder);

  readonly calendarId = signal<number | null>(null);
  readonly saving = signal(false);
  readonly statusMessage = signal('');
  readonly errorMessage = signal('');

  readonly isEditMode = computed(() => this.calendarId() !== null);

  readonly calendarForm = this.fb.group({
    societyId: [0, [Validators.required, Validators.min(1)]],
    circleId: [0, [Validators.required, Validators.min(1)]],
    financialYear: ['', [Validators.required, Validators.maxLength(20)]],
    scheduledMonth: [1, [Validators.required, Validators.min(1), Validators.max(12)]],
    toScheduledMonth: [1, [Validators.min(1), Validators.max(12)]],
  });

  ngOnInit(): void {
    const calendarId = Number(this.route.snapshot.paramMap.get('calendarId'));
    if (!Number.isNaN(calendarId) && calendarId > 0) {
      this.calendarId.set(calendarId);
    }

    const stateCalendar = this.getStateCalendar();
    if (stateCalendar) {
      this.populateFromCalendar(stateCalendar);
    }
  }

  submitForm(): void {
    this.statusMessage.set('');
    this.errorMessage.set('');
    if (this.calendarForm.invalid) {
      this.calendarForm.markAllAsTouched();
      return;
    }

    const userId = this.authService.currentUser?.id ?? this.authService.userId;
    if (!userId) {
      this.errorMessage.set('Unable to identify the current user.');
      return;
    }

    const payload = this.calendarForm.getRawValue();
    const requestPayload: AuditCalendarCreateRequest = {
      societyId: payload.societyId,
      circleId: payload.circleId,
      financialYear: payload.financialYear,
      scheduledMonth: payload.scheduledMonth,
      toScheduledMonth: payload.toScheduledMonth || payload.scheduledMonth,
    };

    this.saving.set(true);
    const calendarId = this.calendarId();
    const request$ = calendarId
      ? this.auditCalendarService.updateCalendar(
          calendarId,
          requestPayload,
          userId
        )
      : this.auditCalendarService.createCalendar(requestPayload, userId);

    request$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.saving.set(false);
        this.statusMessage.set(
          calendarId
            ? 'Audit calendar updated successfully.'
            : 'Audit calendar created successfully.'
        );
        if (!calendarId) {
          this.resetForm();
        }
      },
      error: (error) => {
        this.saving.set(false);
        const message =
          error?.error?.message ??
          error?.error ??
          'Unable to save the audit calendar. Please try again.';
        this.errorMessage.set(
          typeof message === 'string'
            ? message
            : 'Unable to save the audit calendar. Please try again.'
        );
      },
    });
  }

  resetForm(): void {
    this.calendarForm.reset({
      societyId: 0,
      circleId: 0,
      financialYear: '',
      scheduledMonth: 1,
      toScheduledMonth: 1,
    });
    this.calendarId.set(null);
    this.statusMessage.set('');
    this.errorMessage.set('');
  }

  navigateBack(): void {
    this.router.navigate(['/dashboard/audit/calendar']);
  }

  private getStateCalendar(): AuditCalendar | null {
    const state = history.state as { calendar?: AuditCalendar };
    return state?.calendar ?? null;
  }

  private populateFromCalendar(calendar: AuditCalendar): void {
    this.calendarId.set(calendar.calendarId);
    this.calendarForm.reset({
      societyId: calendar.societyId,
      circleId: calendar.circleId,
      financialYear: calendar.financialYear,
      scheduledMonth: calendar.scheduledMonth,
      toScheduledMonth: calendar.scheduledMonth,
    });
  }
}
