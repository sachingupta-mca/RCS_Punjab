import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  inject,
  signal,
  computed,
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
  DisputeDocumentRequirement,
  DisputeDocumentUpload,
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
  styleUrl: './dispute-case-form.component.scss',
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

  readonly steps = [
    {
      key: 'details',
      title: 'Case Details',
      caption: 'Basic classification of the dispute',
    },
    {
      key: 'parties',
      title: 'Party Details',
      caption: 'Petitioner & Respondent info',
    },
    {
      key: 'particulars',
      title: 'Dispute Particulars',
      caption: 'Subject, cause & relief claimed',
    },
    {
      key: 'documents',
      title: 'Documents',
      caption: 'Upload supporting evidence',
    },
    {
      key: 'verification',
      title: 'Review & Submit',
      caption: 'Verify and finalize application',
    },
  ];
  readonly currentStepIndex = signal(0);
  readonly currentStep = computed(() => this.steps[this.currentStepIndex()]);

  // Form Groups for each step
  readonly detailsForm = this.fb.group({
    courtLevel: [CourtLevel.AR, [Validators.required]],
    disputeCategory: [DisputeCategory.New, [Validators.required]],
    disputeType: [DisputeType.Other, [Validators.required]],
  });

  readonly partiesForm = this.fb.group({
    petitionerDetails: this.fb.group({
      name: ['', Validators.required],
      address: [''],
    }),
    respondentDetails: this.fb.group({
      name: ['', Validators.required],
      address: [''],
    }),
  });

  readonly particularsForm = this.fb.group({
    subject: ['', [Validators.required]],
    descriptionOfDispute: ['', [Validators.required]],
    causeOfAction: ['', [Validators.required]],
    reliefClaimed: ['', [Validators.required]],
    listOfDocumentsReliedUpon: [''],
  });

  readonly verificationForm = this.fb.group({
    isVerified: [false, [Validators.requiredTrue]],
  });

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('caseId');
    if (id) {
      this.isEditMode.set(true);
      this.caseId.set(id);
      // Logic to load case details will be added here once the endpoint is ready
    }
  }

  // Document Signals
  readonly documentRequirements: DisputeDocumentRequirement[] = [
    {
      key: 'application',
      label: 'Application',
      required: true,
      documentTypeId: 11,
    },
    {
      key: 'vokalatnama',
      label: 'Vokalatnama',
      required: true,
      documentTypeId: 12,
    },
    {
      key: 'resolution',
      label: 'Resolution',
      required: true,
      documentTypeId: 13,
    },
    {
      key: 'other',
      label: 'Other Documents (optional)',
      required: false,
      documentTypeId: 14,
    },
  ];

  readonly documents = signal<Record<string, DisputeDocumentUpload | null>>({});

  readonly uploadedDocumentsCount = computed(
    () => Object.keys(this.documents()).length,
  );

  readonly pendingDocumentsCount = computed(
    () =>
      this.documentRequirements.filter(
        (req) => req.required && !this.documents()[req.key],
      ).length,
  );

  handleDocumentChange(key: string, event: Event): void {
    const target = event.target as HTMLInputElement;
    const file = target.files?.[0] ?? null;
    const requirement = this.documentRequirements.find((d) => d.key === key);

    this.documents.update((current) => ({
      ...current,
      [key]: file
        ? {
            key,
            name: file.name,
            type: file.type || 'document',
            status: 'Uploaded',
            sizeBytes: file.size,
            file,
            documentId: null,
            documentTypeId: requirement?.documentTypeId ?? null,
            storagePath: null,
            url: null,
          }
        : null,
    }));
  }

  clearDocument(key: string): void {
    this.documents.update((current) => ({ ...current, [key]: null }));
  }

  // Navigation Updates
  nextStep(): void {
    if (this.currentStep().key === 'details') {
      if (this.detailsForm.invalid) {
        this.detailsForm.markAllAsTouched();
        return;
      }
      this.saveDetails();
    } else if (this.currentStep().key === 'parties') {
      if (this.partiesForm.invalid) {
        this.partiesForm.markAllAsTouched();
        return;
      }
      this.saveParties();
    } else if (this.currentStep().key === 'particulars') {
      if (this.particularsForm.invalid) {
        this.particularsForm.markAllAsTouched();
        return;
      }
      this.saveParticulars();
    } else if (this.currentStep().key === 'documents') {
      if (this.pendingDocumentsCount() > 0) {
        this.error.set('Please upload all mandatory documents.');
        return;
      }

      const pendingUploads = Object.values(this.documents()).filter(
        (doc) => doc && doc.status === 'Pending' && doc.file,
      ) as DisputeDocumentUpload[];

      if (pendingUploads.length > 0) {
        this.loading.set(true);
        // Simple sequential upload or forkJoin. forkJoin is better but if one fails all fail (unless caught).
        // Using simpler approach: for loop
        this.uploadDocumentsSequentially(pendingUploads);
      } else {
        this.goNext();
      }
    } else if (this.currentStep().key === 'verification') {
      this.submitCase();
    } else {
      this.goNext();
    }
  }

  private uploadDocumentsSequentially(docs: DisputeDocumentUpload[]): void {
    if (docs.length === 0) {
      this.loading.set(false);
      this.goNext();
      return;
    }

    const doc = docs[0];
    const remaining = docs.slice(1);

    this.disputeService.uploadDocument(this.caseId()!, doc).subscribe({
      next: () => {
        // Mark as uploaded
        this.documents.update((current) => ({
          ...current,
          [doc.key]: { ...current[doc.key]!, status: 'Uploaded' },
        }));
        this.uploadDocumentsSequentially(remaining);
      },
      error: (err) => {
        this.error.set(`Failed to upload ${doc.name}. Please try again.`);
        this.loading.set(false);
      },
    });
  }

  private goNext(): void {
    this.error.set(''); // Clear errors
    if (this.currentStepIndex() < this.steps.length - 1) {
      this.currentStepIndex.update((i) => i + 1);
    }
  }

  goPrevious(): void {
    if (this.currentStepIndex() > 0) {
      this.currentStepIndex.update((i) => i - 1);
    }
  }

  saveDetails(): void {
    this.loading.set(true);
    const payload = {
      ...this.detailsForm.getRawValue(),
      caseId: this.caseId(),
    };
    this.disputeService
      .saveCaseDetails(payload)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loading.set(false)),
      )
      .subscribe({
        next: (res) => {
          if (res.caseId) {
            this.caseId.set(res.caseId);
            this.isEditMode.set(true);
          }
          this.goNext();
        },
        error: (err) => this.error.set('Failed to save details.'),
      });
  }

  saveParties(): void {
    this.loading.set(true);
    const payload = {
      ...this.partiesForm.getRawValue(),
      caseId: this.caseId(),
    };
    this.disputeService
      .savePartyDetails(payload)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loading.set(false)),
      )
      .subscribe({
        next: () => this.goNext(),
        error: () => this.error.set('Failed to save party details.'),
      });
  }

  saveParticulars(): void {
    this.loading.set(true);
    const payload = {
      ...this.particularsForm.getRawValue(),
      caseId: this.caseId(),
    };
    this.disputeService
      .saveParticulars(payload)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loading.set(false)),
      )
      .subscribe({
        next: () => this.goNext(),
        error: () => this.error.set('Failed to save particulars.'),
      });
  }

  saveDraft(): void {
    this.nextStep();
  }

  submitCase(): void {
    if (this.verificationForm.invalid) {
      this.verificationForm.markAllAsTouched();
      return;
    }

    this.loading.set(true);
    const payload = {
      ...this.verificationForm.getRawValue(),
      caseId: this.caseId(),
    };

    this.disputeService
      .submitCase(payload)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loading.set(false)),
      )
      .subscribe({
        next: (res) => {
          this.router.navigate(['/dashboard/disputes']);
          if (this.caseId()) {
            this.initiatePayment(this.caseId()!);
          }
        },
        error: (err) =>
          this.error.set(err?.error?.message || 'Failed to submit case.'),
      });
  }

  initiatePayment(caseId: string): void {
    this.disputeService
      .initiatePayment(caseId, window.location.origin + '/dashboard/disputes')
      .subscribe({
        next: (res) => {
          if (res.redirectUrl) {
            window.location.href = res.redirectUrl;
          } else {
            alert('Payment Initiated: ' + JSON.stringify(res));
          }
        },
      });
  }
}
