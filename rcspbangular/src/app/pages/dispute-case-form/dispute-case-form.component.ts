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
import { finalize, forkJoin, firstValueFrom } from 'rxjs';
import { AuthService } from '../../core/services/auth.service';
import { PaymentGatewayService } from '../../core/services/payment-gateway.service';
import {
  CreatePaymentRequest,
  CreatePaymentResponse,
} from '../../core/models/payment-gateway.models';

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
  private readonly paymentGatewayService = inject(PaymentGatewayService);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);

  readonly loading = signal(false);
  readonly error = signal('');
  readonly paymentDetails = signal<CreatePaymentResponse | null>(null);
  readonly paymentMessage = signal('');
  readonly paymentProcessing = signal(false);
  readonly submitSuccessOpen = signal(false);
  readonly submitConfirmationOpen = signal(false);
  readonly submittedCaseNumber = signal<string | null>(null);
  readonly isSubmitting = signal(false);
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
      title: 'Verification & Payment',
      caption: 'Verify details and pay fee',
    },
    {
      key: 'submit',
      title: 'Submit Case',
      caption: 'Finalize submission',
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
      this.tryResumeDraft(id);
    }
  }

  private tryResumeDraft(id: string): void {
    this.loading.set(true);
    forkJoin({
      details: this.disputeService.getCaseById(id),
      documents: this.disputeService.getDocuments(id),
    })
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loading.set(false)),
      )
      .subscribe({
        next: ({ details, documents }) => {
          if (!details) {
            this.error.set('Unable to load the requested dispute case.');
            return;
          }
          this.prefillDraft(details, documents);
        },
        error: (err) => {
          console.error('Failed to load draft', err);
          this.error.set('Failed to load draft case. Please try again.');
        },
      });
  }

  private prefillDraft(
    details: DisputeCaseRegistration,
    documents: any[],
  ): void {
    // 1. Patch Forms
    this.patchForms(details);

    // 2. Map Documents
    this.documents.set(this.mapDocuments(documents));

    // 3. Determine Step
    const stepIndex = this.determineResumeStep(details, this.documents());
    this.currentStepIndex.set(stepIndex);
  }

  private patchForms(details: DisputeCaseRegistration): void {
    this.detailsForm.patchValue({
      courtLevel: details.courtLevel,
      disputeCategory: details.disputeCategory,
      disputeType: details.disputeType,
    });

    if (details.petitionerDetails) {
      this.partiesForm
        .get('petitionerDetails')
        ?.patchValue(details.petitionerDetails);
    }
    if (details.respondentDetails) {
      this.partiesForm
        .get('respondentDetails')
        ?.patchValue(details.respondentDetails);
    }

    this.particularsForm.patchValue({
      subject: details.subject || '',
      descriptionOfDispute: details.descriptionOfDispute || '',
      causeOfAction: details.causeOfAction || '',
      reliefClaimed: details.reliefClaimed || '',
      listOfDocumentsReliedUpon: details.listOfDocumentsReliedUpon || '',
    });

    this.verificationForm.patchValue({
      isVerified: details.isVerified,
    });
  }

  private mapDocuments(
    docs: any[],
  ): Record<string, DisputeDocumentUpload | null> {
    const docMap: Record<string, DisputeDocumentUpload | null> = {};
    if (!docs || docs.length === 0) {
      return docMap;
    }

    const assignedIds = new Set<string>();

    for (const req of this.documentRequirements) {
      // Find a document matching the type ID
      const match = docs.find(
        (d) =>
          d.documentTypeId === req.documentTypeId &&
          !assignedIds.has(d.documentId),
      );

      if (match) {
        docMap[req.key] = {
          key: req.key,
          name: match.originalFileName || match.fileName || 'Document',
          type: match.contentType || 'application/octet-stream',
          status: 'Uploaded',
          sizeBytes: match.fileSizeBytes || 0,
          documentId: match.documentId,
          documentTypeId: match.documentTypeId,
          storagePath: match.storagePath,
          url: null, // Ensure URL logic if needed
        };
        assignedIds.add(match.documentId);
      }
    }
    return docMap;
  }

  private determineResumeStep(
    details: DisputeCaseRegistration,
    docMap: Record<string, DisputeDocumentUpload | null>,
  ): number {
    // Step 0: Details
    // Check if critical details are present.
    // Assuming defaults (AR, New, Other) might be prefilled, so maybe check validity?
    // But since we just patched, form validity check is better but we don't want to show errors immediately.
    // Let's check for Petitioner Name as indicator of Step 1 started.
    // Actually, let's use the explicit checks.

    // If details are completely empty/default, stay at 0?
    // But this is "Resume", so assume user wants to go to the first INCOMPLETE step.

    // 1. Details
    // If we have an ID, we assume details were saved at least once (since saveDetails creates the case).
    // So go to at least Step 1.

    // 2. Parties
    const petitionerName = details.petitionerDetails?.name;
    const respondentName = details.respondentDetails?.name;
    if (!petitionerName || !respondentName) {
      return 1;
    }

    // 3. Particulars
    if (
      !details.subject ||
      !details.descriptionOfDispute ||
      !details.causeOfAction ||
      !details.reliefClaimed
    ) {
      return 2;
    }

    // 4. Documents
    const missingDocs = this.documentRequirements.filter(
      (req) => req.required && !docMap[req.key],
    );
    if (missingDocs.length > 0) {
      return 3;
    }

    // 5. Verification
    if (!details.isVerified) {
      return 4;
    }

    // 6. Submit
    return 5;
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

  readonly canInitiatePayment = computed(
    () =>
      !!this.caseId() &&
      this.pendingDocumentsCount() === 0 &&
      this.verificationForm.valid,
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
            status: 'Pending',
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
      if (this.verificationForm.invalid) {
        this.verificationForm.markAllAsTouched();
        this.error.set('Please complete the verification step.');
        return;
      }
      // Allow proceeding to submit step without payment
      // Payment can be initiated via "Proceed to Pay Online" button or at final submission
      this.goNext();
    } else if (this.currentStep().key === 'submit') {
      this.openSubmitConfirmation();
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

  openSubmitConfirmation(): void {
    this.submitConfirmationOpen.set(true);
  }

  closeSubmitConfirmation(): void {
    this.submitConfirmationOpen.set(false);
  }

  confirmSubmit(): void {
    this.closeSubmitConfirmation();

    if (this.verificationForm.invalid) {
      this.verificationForm.markAllAsTouched();
      return;
    }

    const caseId = this.caseId();
    if (!caseId) {
      this.error.set('Case ID is missing.');
      return;
    }

    const currentUserId =
      this.authService.currentUser?.id ?? this.authService.userId;
    if (!currentUserId) {
      this.error.set(
        'Unable to identify the logged-in user. Please sign in again.',
      );
      return;
    }

    // Prepare submission payload matching DisputeCaseSubmissionDto
    const submissionPayload = {
      caseId: caseId,
      isVerified: this.verificationForm.get('isVerified')?.value === true,
      submittedByUserId: currentUserId,
    };

    this.isSubmitting.set(true);

    this.disputeService
      .submitCase(submissionPayload)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.isSubmitting.set(false)),
      )
      .subscribe({
        next: (res) => {
          // Show success message with case number
          this.submittedCaseNumber.set(
            res.caseNumber || res.disputeNumber || caseId,
          );
          this.submitSuccessOpen.set(true);
        },
        error: (err) => {
          this.error.set(
            err?.error?.message || 'Failed to submit case. Please try again.',
          );
        },
      });
  }

  closeSubmitSuccess(): void {
    this.submitSuccessOpen.set(false);
    this.router.navigate(['/dashboard/disputes']);
  }

  async initiateOnlinePayment(): Promise<void> {
    this.error.set('');
    this.paymentMessage.set('');

    const caseId = this.caseId();
    if (!caseId) {
      this.error.set('Case ID is missing. Please save details first.');
      return;
    }

    if (this.pendingDocumentsCount() > 0) {
      this.error.set(
        'Upload all mandatory documents before continuing to payment.',
      );
      return;
    }

    if (this.verificationForm.invalid) {
      this.verificationForm.markAllAsTouched();
      this.error.set('Please complete the verification step.');
      return;
    }

    const currentUserId =
      this.authService.currentUser?.id ?? this.authService.userId;
    if (!currentUserId) {
      this.error.set(
        'Unable to identify the logged-in user. Please sign in again.',
      );
      return;
    }

    // Fixed fee for dispute
    const amount = 500;

    const paymentPayload: CreatePaymentRequest = {
      orderId: caseId,
      userId: currentUserId,
      amount,
      paymentMethod: 'ONLINE',
      gateway: 'Razorpay',
    };

    this.paymentProcessing.set(true);
    try {
      const response = await firstValueFrom(
        this.paymentGatewayService.createPayment(paymentPayload),
      );
      this.paymentDetails.set(response);
      this.paymentMessage.set(
        `Payment initiated via ${response.gateway}. Transaction reference ${response.transactionId}. Complete the payment in the gateway popup.`,
      );
    } catch (error: any) {
      const invalidResponse =
        error instanceof Error &&
        error.message === 'PAYMENT_GATEWAY_INVALID_RESPONSE';
      let message =
        error?.error?.message ||
        error?.error ||
        error?.message ||
        'Unable to initiate payment. Please try again.';
      if (invalidResponse) {
        message =
          'Payment gateway responded with unexpected data. Ensure the PaymentGatewayService is running and reachable.';
      } else if (error?.status === 0) {
        message =
          'Unable to reach the payment gateway service. Check your network or backend.';
      }
      this.error.set(message);
    } finally {
      this.paymentProcessing.set(false);
    }
  }
}
