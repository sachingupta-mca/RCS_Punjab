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
import { ReactiveFormsModule, Validators, NonNullableFormBuilder } from '@angular/forms';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';
import { TypeOfSocietyService } from '../../core/services/type-of-society.service';
import { TypeOfAudit, TypeOfSociety, TypeOfSocietyPayload } from '../../core/models/type-of-society.models';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';

@Component({
  selector: 'app-type-of-society',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, PortalShellComponent],
  templateUrl: './type-of-society.component.html',
  styleUrl: './type-of-society.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TypeOfSocietyComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  private readonly typeOfSocietyService = inject(TypeOfSocietyService);
  private readonly fb = inject(NonNullableFormBuilder);

  readonly societies = signal<TypeOfSociety[]>([]);
  readonly auditTypes = signal<TypeOfAudit[]>([]);
  readonly loading = signal(true);
  readonly errorMessage = signal('');
  readonly lastUpdatedAt = signal<Date | null>(null);
  readonly editingSocietyId = signal<number | null>(null);
  readonly saveErrorMessage = signal('');
  readonly saveStatusMessage = signal('');
  readonly deletingId = signal<number | null>(null);
  readonly deletingErrorMessage = signal('');
  readonly saving = signal(false);

  readonly activeCount = computed(
    () => this.societies().filter((society) => society.isActive).length
  );

  readonly inactiveCount = computed(
    () => this.societies().filter((society) => !society.isActive).length
  );

  readonly isEditing = computed(() => this.editingSocietyId() !== null);

  readonly societyForm = this.fb.group({
    typeName: ['', [Validators.required, Validators.maxLength(150)]],
    typeOfAudit: [null as number | null, [Validators.required]],
    description: ['', [Validators.maxLength(500)]],
    isActive: [true],
  });

  ngOnInit(): void {
    this.loadSocieties();
    this.loadAuditTypes();
  }

  private loadAuditTypes(): void {
    this.typeOfSocietyService.getAllAuditType().subscribe({
      next: (data) => {
        this.auditTypes.set(data);
      },
      error: (err) => console.error('Failed to load audit types', err),
    });
  }

  loadSocieties(): void {
    this.loading.set(true);
    this.errorMessage.set('');
    this.typeOfSocietyService
      .getAll()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (societies) => {
          this.societies.set(this.sortSocieties(societies ?? []));
          this.lastUpdatedAt.set(new Date());
          this.loading.set(false);
        },
        error: (error) => {
          const message =
            error?.error?.message ??
            error?.error ??
            'Unable to load society types. Please try again.';
          this.errorMessage.set(
            typeof message === 'string'
              ? message
              : 'Unable to load society types. Please try again.'
          );
          this.loading.set(false);
        },
      });
  }

  submitSocietyForm(): void {
    this.saveErrorMessage.set('');
    this.saveStatusMessage.set('');
    if (this.societyForm.invalid) {
      this.societyForm.markAllAsTouched();
      return;
    }

    const formValue = this.societyForm.getRawValue();

    const payload: TypeOfSocietyPayload = {
      typeName: formValue.typeName,
      auditTypeId: Number(formValue.typeOfAudit), 
      description: formValue.description,
      isActive: formValue.isActive,
    };

    const editingId = this.editingSocietyId();
    this.saving.set(true);

    const request$ = editingId
      ? this.typeOfSocietyService.update(editingId, payload)
      : this.typeOfSocietyService.create(payload);

    request$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (saved) => {
        this.saving.set(false);
        this.saveStatusMessage.set(
          editingId ? 'Society type updated successfully.' : 'Society type created successfully.'
        );
        this.upsertSociety(saved);
        this.lastUpdatedAt.set(new Date());
        if (editingId) {
          this.editingSocietyId.set(null);
        } else {
          this.resetForm();
        }
      },
      error: (error) => {
        this.saving.set(false);
        const message =
          error?.error?.message ??
          error?.error ??
          'Unable to save society type. Please try again.';
        this.saveErrorMessage.set(
          typeof message === 'string' ? message : 'Unable to save society type. Please try again.'
        );
      },
    });
  }

  editSociety(society: TypeOfSociety): void {
    this.editingSocietyId.set(society.typeId);
    this.societyForm.reset({
      typeName: society.typeName,
      description: society.description ?? '',
      isActive: society.isActive,
      typeOfAudit: society.auditTypeId,
    });
    this.saveErrorMessage.set('');
    this.saveStatusMessage.set('');
  }

  cancelEditing(): void {
    this.editingSocietyId.set(null);
    this.resetForm();
  }

  deleteSociety(society: TypeOfSociety): void {
    if (this.deletingId()) {
      return;
    }
    const confirmed = confirm(
      `Delete the "${society.typeName}" society type? This action cannot be undone.`
    );
    if (!confirmed) {
      return;
    }
    this.deletingErrorMessage.set('');
    this.deletingId.set(society.typeId);

    this.typeOfSocietyService
      .delete(society.typeId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.deletingId.set(null);
          this.removeSociety(society.typeId);
          this.lastUpdatedAt.set(new Date());
        },
        error: (error) => {
          this.deletingId.set(null);
          const message =
            error?.error?.message ??
            error?.error ??
            'Unable to delete this society type. Please try again.';
          this.deletingErrorMessage.set(
            typeof message === 'string'
              ? message
              : 'Unable to delete this society type. Please try again.'
          );
        },
      });
  }

  private resetForm(): void {
    this.societyForm.reset({
      typeName: '',
      typeOfAudit: null,
      description: '',
      isActive: true,
    });
  }

  private upsertSociety(society: TypeOfSociety): void {
    this.societies.update((items) => {
      const filtered = items.filter((item) => item.typeId !== society.typeId);
      return this.sortSocieties([...filtered, society]);
    });
  }

  private removeSociety(typeId: number): void {
    this.societies.update((items) =>
      items.filter((society) => society.typeId !== typeId)
    );
  }

  private sortSocieties(items: TypeOfSociety[]): TypeOfSociety[] {
    return [...items].sort((a, b) => a.typeName.localeCompare(b.typeName));
  }
}
