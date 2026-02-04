import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import {
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';

import { DisputeCaseService } from '../../core/services/dispute-case.service';
import {
  CourtLevel,
  DisputeCategory,
  DisputeType,
  DisputeCaseRegistration,
} from '../../core/models/dispute-case.models';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';

@Component({
  selector: 'app-dispute-case-form',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    RouterLink,
    PortalShellComponent,
  ],
  templateUrl: './dispute-case-form.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DisputeCaseFormComponent implements OnInit {
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly disputeService = inject(DisputeCaseService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);

  readonly loading = signal(false);
  readonly error = signal('');
  readonly isEditMode = signal(false);
  readonly caseId = signal<string | null>(null);

  // Enums for dropdowns
  readonly courtLevels = Object.values(CourtLevel);
  readonly disputeCategories = Object.values(DisputeCategory);
  readonly disputeTypes = Object.values(DisputeType);

  readonly form = this.fb.group({
    courtLevel: [CourtLevel.AR, [Validators.required]],
    disputeCategory: [DisputeCategory.New, [Validators.required]],
    disputeType: [DisputeType.Other, [Validators.required]],
    subject: ['', [Validators.required]],
    descriptionOfDispute: ['', [Validators.required]],
    causeOfAction: ['', [Validators.required]],
    reliefClaimed: ['', [Validators.required]],
    isVerified: [false, [Validators.requiredTrue]],
    // Simple objects for now, can be expanded to nested groups if needed
    petitionerDetails: this.fb.group({
      name: ['', Validators.required],
      address: [''],
    }),
    respondentDetails: this.fb.group({
      name: ['', Validators.required],
      address: [''],
    }),
  });

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('caseId');
    if (id) {
      this.isEditMode.set(true);
      this.caseId.set(id);
      this.loadCase(id);
    }
  }

  private loadCase(id: string): void {
    this.loading.set(true);
    this.disputeService
      .getDispute(id)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loading.set(false)),
      )
      .subscribe({
        next: (data) => {
          this.form.patchValue(data);
        },
        error: (err) => {
          this.error.set('Failed to load case details.');
        },
      });
  }

  onSubmit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.loading.set(true);
    this.error.set('');

    const payload =
      this.form.getRawValue() as unknown as DisputeCaseRegistration;
    const request$ =
      this.isEditMode() && this.caseId()
        ? this.disputeService.updateDispute(this.caseId()!, payload)
        : this.disputeService.registerDispute(payload);

    request$
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loading.set(false)),
      )
      .subscribe({
        next: () => {
          this.router.navigate(['/dashboard/disputes']);
        },
        error: (err) => {
          console.error(err);
          this.error.set(err?.error?.message || 'Failed to save dispute case.');
        },
      });
  }
}
