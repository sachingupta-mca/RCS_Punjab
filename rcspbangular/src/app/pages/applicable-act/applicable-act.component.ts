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
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';
import {
  ApplicableAct,
  ApplicableActPayload,
} from '../../core/models/applicable-act.models';
import { ApplicableActService } from '../../core/services/applicable-act.service';

@Component({
  selector: 'app-applicable-act',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, PortalShellComponent],
  templateUrl: './applicable-act.component.html',
  styleUrl: './applicable-act.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ApplicableActComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly applicableActService = inject(ApplicableActService);

  readonly acts = signal<ApplicableAct[]>([]);
  readonly loading = signal(true);
  readonly errorMessage = signal('');
  readonly lastUpdatedAt = signal<Date | null>(null);
  readonly editingActId = signal<number | null>(null);
  readonly saveErrorMessage = signal('');
  readonly saveStatusMessage = signal('');
  readonly deletingId = signal<number | null>(null);
  readonly deletingErrorMessage = signal('');
  readonly saving = signal(false);

  readonly activeCount = computed(
    () => this.acts().filter((act) => act.isActive).length
  );
  readonly inactiveCount = computed(
    () => this.acts().filter((act) => !act.isActive).length
  );
  readonly isEditing = computed(() => this.editingActId() !== null);

  readonly actForm = this.fb.group({
    actName: ['', [Validators.required, Validators.maxLength(200)]],
    description: ['', [Validators.maxLength(500)]],
    registrationFee: [
      0,
      [Validators.required, Validators.min(0)],
    ],
    isActive: [true],
  });

  ngOnInit(): void {
    this.loadActs();
  }

  loadActs(): void {
    this.loading.set(true);
    this.errorMessage.set('');
    this.applicableActService
      .getAll()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (acts) => {
          this.acts.set(this.sortActs(acts ?? []));
          this.lastUpdatedAt.set(new Date());
          this.loading.set(false);
        },
        error: (error) => {
          const message =
            error?.error?.message ??
            error?.error ??
            'Unable to load applicable acts. Please try again.';
          this.errorMessage.set(
            typeof message === 'string'
              ? message
              : 'Unable to load applicable acts. Please try again.'
          );
          this.loading.set(false);
        },
      });
  }

  submitActForm(): void {
    this.saveErrorMessage.set('');
    this.saveStatusMessage.set('');
    if (this.actForm.invalid) {
      this.actForm.markAllAsTouched();
      return;
    }

    const rawValue = this.actForm.getRawValue();
    const payload: ApplicableActPayload = {
      actName: rawValue.actName,
      description: rawValue.description,
      registrationFee: Number(rawValue.registrationFee) || 0,
      isActive: rawValue.isActive,
    };
    const editingId = this.editingActId();
    this.saving.set(true);

    const request$ = editingId
      ? this.applicableActService.update(editingId, payload)
      : this.applicableActService.create(payload);

    request$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (saved) => {
        this.saving.set(false);
        this.saveStatusMessage.set(
          editingId
            ? 'Applicable act updated successfully.'
            : 'Applicable act created successfully.'
        );
        this.upsertAct(saved);
        this.lastUpdatedAt.set(new Date());
        if (editingId) {
          this.editingActId.set(null);
        } else {
          this.resetForm();
        }
      },
      error: (error) => {
        this.saving.set(false);
        const message =
          error?.error?.message ??
          error?.error ??
          'Unable to save the applicable act. Please try again.';
        this.saveErrorMessage.set(
          typeof message === 'string'
            ? message
            : 'Unable to save the applicable act. Please try again.'
        );
      },
    });
  }

  editAct(act: ApplicableAct): void {
    this.editingActId.set(act.actId);
    this.actForm.reset({
      actName: act.actName,
      description: act.description ?? '',
      registrationFee: act.registrationFee,
      isActive: act.isActive,
    });
    this.saveErrorMessage.set('');
    this.saveStatusMessage.set('');
  }

  cancelEditing(): void {
    this.editingActId.set(null);
    this.resetForm();
  }

  deleteAct(act: ApplicableAct): void {
    if (this.deletingId()) {
      return;
    }
    const confirmed = confirm(
      `Delete the act "${act.actName}"? This action cannot be undone.`
    );
    if (!confirmed) {
      return;
    }
    this.deletingErrorMessage.set('');
    this.deletingId.set(act.actId);
    this.applicableActService
      .delete(act.actId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.deletingId.set(null);
          this.removeAct(act.actId);
          this.lastUpdatedAt.set(new Date());
        },
        error: (error) => {
          this.deletingId.set(null);
          const message =
            error?.error?.message ??
            error?.error ??
            'Unable to delete this act. Please try again.';
          this.deletingErrorMessage.set(
            typeof message === 'string'
              ? message
              : 'Unable to delete this act. Please try again.'
          );
        },
      });
  }

  private resetForm(): void {
    this.actForm.reset({
      actName: '',
      description: '',
      registrationFee: 0,
      isActive: true,
    });
  }

  private upsertAct(act: ApplicableAct): void {
    this.acts.update((items) => {
      const filtered = items.filter((item) => item.actId !== act.actId);
      return this.sortActs([...filtered, act]);
    });
  }

  private removeAct(actId: number): void {
    this.acts.update((items) => items.filter((act) => act.actId !== actId));
  }

  private sortActs(items: ApplicableAct[]): ApplicableAct[] {
    return [...items].sort((a, b) => a.actName.localeCompare(b.actName));
  }
}
