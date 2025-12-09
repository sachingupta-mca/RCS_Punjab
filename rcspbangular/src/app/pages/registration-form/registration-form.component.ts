import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  inject,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import {
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { ApplicationRegistrationService } from '../../core/services/application-registration.service';
import {
  ApplicationSubmissionRequest,
  DocumentsAndFeeRequest,
  MemberDetailRequest,
  MembersUpsertRequest,
  RegistrationDocumentInput,
  RegistrationMemberInput,
  SocietyContactDetailsRequest,
} from '../../core/models/application-registration.models';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';
import { AuthService } from '../../core/services/auth.service';
import { LocationService } from '../../core/services/location.service';
import { DistrictOption } from '../../core/models/location.models';
import { TypeOfSociety } from '../../core/models/type-of-society.models';
import { TypeOfSocietyService } from '../../core/services/type-of-society.service';
import { PaymentGatewayService } from '../../core/services/payment-gateway.service';
import {
  CreatePaymentRequest,
  CreatePaymentResponse,
} from '../../core/models/payment-gateway.models';

type DocumentRequirement = {
  key: string;
  label: string;
  helper?: string;
  required?: boolean;
  documentTypeId: number;
};

type SectorOption = TypeOfSociety;

type StepKey = 'details' | 'members' | 'documents' | 'submit';

type Step = {
  key: StepKey;
  title: string;
  caption: string;
};

type MemberDesignationOption = {
  id: number;
  label: string;
};

@Component({
  selector: 'app-registration-form',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    RouterLink,
    PortalShellComponent,
  ],
  templateUrl: './registration-form.component.html',
  styleUrl: './registration-form.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RegistrationFormComponent implements OnInit {
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly registrationService = inject(ApplicationRegistrationService);
  private readonly authService = inject(AuthService);
  private readonly locationService = inject(LocationService);
  private readonly typeOfSocietyService = inject(TypeOfSocietyService);
  private readonly paymentGatewayService = inject(PaymentGatewayService);

  readonly minMembersRequired = 21;
  readonly sectors = signal<SectorOption[]>([]);
  readonly sectorsLoading = signal(true);
  readonly sectorsError = signal('');

  readonly documentRequirements: DocumentRequirement[] = [
    {
      key: 'proofOfAddress',
      label: 'Proof of Office Address *',
      required: true,
      documentTypeId: 2, // AddressProof in DB seed
    },
    {
      key: 'bankCertificate',
      label: 'Bank Certificate (Share Capital) *',
      required: true,
      documentTypeId: 4, // BankCertificate in DB seed
    },
    {
      key: 'draftByeLaws',
      label: 'Draft Bye-Laws *',
      required: true,
      documentTypeId: 1, // ByeLaws in DB seed
    },
    {
      key: 'noticeBoardPhoto',
      label: 'Photo of Notice Board *',
      required: true,
      documentTypeId: 5, // NoticeBoardPhoto in DB seed
    },
    {
      key: 'memberListCSV',
      label: 'Member List with Signatures *',
      required: true,
      documentTypeId: 5, // reuse existing type to stay within seeded IDs
    },
    {
      key: 'resolutionUpload',
      label: `Promoters' Meeting Resolution *`,
      required: true,
      documentTypeId: 3, // ResolutionCopy in DB seed
    },
  ];

  readonly steps: Step[] = [
    {
      key: 'details',
      title: 'Society & Contact',
      caption: 'Basic information and contact details',
    },
    {
      key: 'members',
      title: 'Promoter Members',
      caption: 'Add all members with Aadhaar and share capital',
    },
    {
      key: 'documents',
      title: 'Documents & Fees',
      caption: 'Upload mandatory documents',
    },
    {
      key: 'submit',
      title: 'Submit Application',
      caption: 'Review and finalize submission',
    },
  ];

  readonly memberDesignations: MemberDesignationOption[] = [
    { id: 1, label: 'Promoter Member' },
    { id: 2, label: 'Chief Promoter' },
    { id: 3, label: 'Member' },
  ];

  readonly societyForm = this.fb.group({
    proposedSocietyName: ['', [Validators.required, Validators.maxLength(256)]],
    sector: ['', [Validators.required]],
    districtId: ['', [Validators.required]],
    areaOfOperations: ['', [Validators.required]],
    officeAddress: ['', [Validators.required]],
    pinCode: ['', [Validators.required, Validators.pattern(/^\d{6}$/)]],
    contactEmail: ['', [Validators.required, Validators.email]],
    contactMobile: ['', [Validators.required, Validators.pattern(/^\d{10}$/)]],
    primaryContactPerson: ['', [Validators.required]],
  });

  readonly newMemberForm = this.fb.group({
    name: ['', [Validators.required]],
    aadhaar: ['', [Validators.required, Validators.pattern(/^\d{12}$/)]],
    shareCapital: ['', [Validators.required, Validators.min(1)]],
    address: ['', [Validators.required, Validators.maxLength(500)]],
    designationId: [
      String(this.memberDesignations[0].id),
      [Validators.required],
    ],
  });

  readonly members = signal<RegistrationMemberInput[]>([]);
  readonly documents = signal<Record<string, RegistrationDocumentInput | null>>(
    this.createEmptyDocumentMap()
  );
  readonly memberCsvFile = signal<File | null>(null);
  readonly paymentDetails = signal<CreatePaymentResponse | null>(null);
  readonly paymentMessage = signal('');
  readonly paymentError = signal('');
  readonly paymentProcessing = signal(false);
  readonly statusMessage = signal('');
  readonly errorMessage = signal('');
  readonly isSubmitting = signal(false);
  readonly currentStepIndex = signal(0);
  readonly currentStep = computed<StepKey>(
    () => this.steps[this.currentStepIndex()]?.key ?? 'details'
  );
  readonly applicationId = signal<string | null>(null);

  readonly totalShareCapital = computed(() =>
    this.members().reduce((sum, member) => sum + (member.shareCapital || 0), 0)
  );
  readonly estimatedRegistrationFee = computed(() =>
    this.calculateRegistrationFee()
  );

  readonly documentStates = computed(() =>
    this.documentRequirements.map((req) => ({
      ...req,
      value: this.documents()[req.key],
    }))
  );
  readonly uploadedDocumentsCount = computed(
    () =>
      this.documentRequirements.filter((req) => !!this.documents()[req.key])
        .length
  );
  readonly pendingDocumentsCount = computed(
    () =>
      this.documentRequirements.filter(
        (req) => req.required && !this.documents()[req.key]
      ).length
  );
  readonly canInitiatePayment = computed(
    () =>
      !!this.applicationId() &&
      this.pendingDocumentsCount() === 0 &&
      !this.paymentProcessing()
  );
  readonly districtOptions = signal<DistrictOption[]>([]);

  readonly districtsLoading = signal(true);
  readonly districtsError = signal('');

  ngOnInit(): void {
    this.loadDistricts();
    this.loadSocietyTypes();
  }

  addMember(): void {
    this.errorMessage.set('');

    // Normalize inputs so minor formatting (spaces, commas) doesn't block validation.
    const nameCtrl = this.newMemberForm.get('name');
    const aadhaarCtrl = this.newMemberForm.get('aadhaar');
    const shareCapitalCtrl = this.newMemberForm.get('shareCapital');
    const addressCtrl = this.newMemberForm.get('address');
    const designationCtrl = this.newMemberForm.get('designationId');

    if (nameCtrl) {
      nameCtrl.setValue(nameCtrl.value.trim());
    }
    if (aadhaarCtrl) {
      aadhaarCtrl.setValue((aadhaarCtrl.value || '').replace(/\D/g, ''));
    }
    if (shareCapitalCtrl) {
      const parsed = Number(String(shareCapitalCtrl.value).replace(/,/g, ''));
      shareCapitalCtrl.setValue(Number.isFinite(parsed) ? String(parsed) : '');
    }
    if (addressCtrl && addressCtrl.value) {
      addressCtrl.setValue(addressCtrl.value.trim());
    }
    if (designationCtrl && designationCtrl.value) {
      designationCtrl.setValue(String(designationCtrl.value).trim());
    }
    this.newMemberForm.updateValueAndValidity();

    if (this.newMemberForm.invalid) {
      this.newMemberForm.markAllAsTouched();
      this.errorMessage.set(
        'Please fill all required member fields before adding.'
      );
      return;
    }
    const value = this.newMemberForm.getRawValue();
    const designationId = Number(value.designationId);
    const designation = this.memberDesignations.find(
      (option) => option.id === designationId
    );
    if (!designation) {
      this.errorMessage.set('Select a valid member designation to continue.');
      return;
    }
    const member: RegistrationMemberInput = {
      id: `mem-${Date.now()}-${Math.random().toString(36).slice(2, 7)}`,
      name: value.name.trim(),
      aadhaar: value.aadhaar.trim(),
      address: value.address.trim(),
      designation: designation.label,
      designationId: designation.id,
      shareCapital: Number(value.shareCapital),
    };

    this.members.update((current) => [...current, member]);
    this.newMemberForm.reset({
      name: '',
      aadhaar: '',
      shareCapital: '',
      address: '',
      designationId: String(this.memberDesignations[0].id),
    });
  }

  private loadSocietyTypes(): void {
    this.sectorsLoading.set(true);
    this.sectorsError.set('');
    firstValueFrom(this.typeOfSocietyService.getAll())
      .then((types) => {
        const activeTypes = (types ?? []).filter((type) => type.isActive);
        this.sectors.set(activeTypes);
      })
      .catch((error) => {
        console.error('Failed to load society types', error);
        this.sectorsError.set(
          'Unable to load society types. Please try again.'
        );
        this.sectors.set([]);
      })
      .finally(() => this.sectorsLoading.set(false));
  }

  private loadDistricts(): void {
    this.districtsLoading.set(true);
    this.districtsError.set('');
    // console.log(firstValueFrom(this.locationService.getDistricts()));
    firstValueFrom(this.locationService.getDistricts())
      .then((districts) => {
        this.districtOptions.set(districts ?? []);
        // console.log(districts);
      })
      .catch((error) => {
        console.error('Failed to load districts', error);
        this.districtsError.set('Unable to load districts. Please try again.');
        this.districtOptions.set([]);
      })
      .finally(() => this.districtsLoading.set(false));
  }

  removeMember(memberId: string): void {
    this.members.update((current) =>
      current.filter((member) => member.id !== memberId)
    );
  }

  handleDocumentChange(key: string, event: Event): void {
    const target = event.target as HTMLInputElement;
    const file = target.files?.[0] ?? null;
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
          }
        : null,
    }));
  }

  clearDocument(key: string): void {
    this.documents.update((current) => ({ ...current, [key]: null }));
  }

  handleMemberCsvChange(event: Event): void {
    const target = event.target as HTMLInputElement;
    const file = target.files?.[0] ?? null;
    this.memberCsvFile.set(file);
  }

  clearMemberCsv(): void {
    this.memberCsvFile.set(null);
  }

  async initiateOnlinePayment(): Promise<void> {
    this.paymentError.set('');
    this.paymentMessage.set('');

    const applicationId = this.applicationId();
    if (!applicationId) {
      this.paymentError.set(
        'Generate an application ID before initiating payment.'
      );
      this.currentStepIndex.set(0);
      return;
    }

    if (this.pendingDocumentsCount() > 0) {
      this.paymentError.set(
        'Upload all mandatory documents before continuing to payment.'
      );
      return;
    }

    const currentUserId =
      this.authService.currentUser?.id ?? this.authService.userId;
    if (!currentUserId) {
      this.paymentError.set(
        'Unable to identify the logged-in user. Please sign in again.'
      );
      return;
    }

    const amount = this.estimatedRegistrationFee();
    if (amount <= 0) {
      this.paymentError.set(
        'Registration fee could not be calculated. Verify member data.'
      );
      return;
    }

    const paymentPayload: CreatePaymentRequest = {
      orderId: applicationId,
      userId: currentUserId,
      amount,
      paymentMethod: 'ONLINE',
      gateway: 'Razorpay',
    };

    this.paymentProcessing.set(true);
    try {
      const response = await firstValueFrom(
        this.paymentGatewayService.createPayment(paymentPayload)
      );
      this.paymentDetails.set(response);
      this.paymentMessage.set(
        `Payment initiated via ${response.gateway}. Transaction reference ${response.transactionId}. Complete the payment in the gateway popup.`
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
      this.paymentError.set(message);
    } finally {
      this.paymentProcessing.set(false);
    }
  }

  async handleNextStep(): Promise<void> {
    switch (this.currentStep()) {
      case 'details':
        await this.saveSocietyDetailsStep();
        break;
      case 'members':
        await this.saveMembersStep();
        break;
      case 'documents':
        await this.saveDocumentsStep();
        break;
      case 'submit':
        await this.submitApplication();
        break;
    }
  }

  goToPreviousStep(): void {
    if (this.currentStepIndex() === 0) {
      return;
    }
    this.statusMessage.set('');
    this.errorMessage.set('');
    this.currentStepIndex.update((value) => Math.max(0, value - 1));
  }

  private async saveSocietyDetailsStep(): Promise<void> {
    this.statusMessage.set('');
    this.errorMessage.set('');

    if (this.societyForm.invalid) {
      this.societyForm.markAllAsTouched();
      this.errorMessage.set(
        'Please fill in the highlighted fields to continue.'
      );
      return;
    }

    const currentUserId =
      this.authService.currentUser?.id ?? this.authService.userId;
    if (!currentUserId) {
      this.errorMessage.set(
        'Unable to identify the logged-in user. Please sign in again.'
      );
      return;
    }

    const formValue = this.societyForm.getRawValue();
    const typeOfSocietyId = Number(formValue.sector);
    const selectedSector = this.sectors().find(
      (sector) => sector.typeId === typeOfSocietyId
    );
    const districtId = Number(formValue.districtId);
    if (
      !selectedSector ||
      typeOfSocietyId <= 0 ||
      Number.isNaN(typeOfSocietyId) ||
      Number.isNaN(districtId)
    ) {
      this.errorMessage.set(
        'Select a valid society type and district before continuing.'
      );
      return;
    }

    const societyPayload: SocietyContactDetailsRequest = {
      applicationId: this.applicationId(),
      applicantUserId: currentUserId,
      createdByUserId: currentUserId,
      proposedSocietyName: formValue.proposedSocietyName.trim(),
      typeOfSocietyId,
      areaOfOperations: formValue.areaOfOperations.trim(),
      districtId,
      primaryContactPersonName: formValue.primaryContactPerson.trim(),
      contactMobile: formValue.contactMobile.trim(),
      societyEmail: formValue.contactEmail.trim(),
      proposedRegisteredAddress: formValue.officeAddress.trim(),
      pinCode: formValue.pinCode.trim(),
    };

    this.isSubmitting.set(true);
    this.currentStepIndex.set(0);

    try {
      const contactResponse = await firstValueFrom(
        this.registrationService.saveSocietyContactDetails(societyPayload)
      );
      this.applicationId.set(contactResponse.applicationId);
      this.statusMessage.set(
        'Society & contact details saved. Continue to add promoter members.'
      );
      this.currentStepIndex.set(1);
      this.errorMessage.set('');
    } catch (error: any) {
      const message =
        error?.error?.message ||
        error?.error ||
        'Unable to submit the application right now. Please try again.';
      this.errorMessage.set(message);
    } finally {
      this.isSubmitting.set(false);
    }
  }

  private async saveMembersStep(): Promise<void> {
    this.statusMessage.set('');
    this.errorMessage.set('');

    if (!this.applicationId()) {
      this.errorMessage.set(
        'Save society details first to generate an application ID.'
      );
      this.currentStepIndex.set(0);
      return;
    }

    if (!this.members().length) {
      this.errorMessage.set(
        'Add at least one promoter member before continuing.'
      );
      return;
    }

    const currentUserId =
      this.authService.currentUser?.id ?? this.authService.userId;
    if (!currentUserId) {
      this.errorMessage.set(
        'Unable to identify the logged-in user. Please sign in again.'
      );
      return;
    }

    const membersPayload: MemberDetailRequest[] = this.members().map(
      (member) => {
        const derivedDesignationId =
          member.designationId ??
          this.memberDesignations.find(
            (option) => option.label === member.designation
          )?.id ??
          this.memberDesignations[0].id;
        return {
          // new members should send null so backend can create IDs
          memberId: this.isGuid(member.id) ? member.id : null,
          fullName: member.name,
          aadhaar: member.aadhaar,
          fullAddress: member.address?.trim() ?? '',
          shareCapital: member.shareCapital,
          designationId: derivedDesignationId,
        };
      }
    );

    const memberCsv = this.memberCsvFile();
    const membersRequest: MembersUpsertRequest = {
      applicationId: this.applicationId()!,
      updatedByUserId: currentUserId,
      members: membersPayload,
      memberCsvFileUrl: memberCsv ? `/uploads/${memberCsv.name}` : null,
    };

    this.isSubmitting.set(true);
    try {
      await firstValueFrom(
        this.registrationService.saveMembers(membersRequest)
      );
      this.statusMessage.set(
        'Members saved successfully. Continue to upload documents.'
      );
      this.currentStepIndex.set(2);
      this.errorMessage.set('');
    } catch (error: any) {
      const message =
        error?.error?.message ||
        error?.error ||
        'Unable to save members right now. Please try again.';
      this.errorMessage.set(message);
    } finally {
      this.isSubmitting.set(false);
    }
  }

  private async saveDocumentsStep(): Promise<void> {
    this.statusMessage.set('');
    this.errorMessage.set('');

    if (!this.applicationId()) {
      this.errorMessage.set(
        'Save society details first to generate an application ID.'
      );
      this.currentStepIndex.set(0);
      return;
    }

    const missingDocuments = this.documentRequirements.filter(
      (doc) => doc.required && !this.documents()[doc.key]
    );
    if (missingDocuments.length) {
      this.errorMessage.set(
        'Upload all mandatory documents before continuing.'
      );
      return;
    }

    const currentUserId =
      this.authService.currentUser?.id ?? this.authService.userId;
    if (!currentUserId) {
      this.errorMessage.set(
        'Unable to identify the logged-in user. Please sign in again.'
      );
      return;
    }

    const documentsPayload = Object.values(this.documents())
      .filter((doc): doc is RegistrationDocumentInput => !!doc)
      .map((doc) => {
        const requirement = this.documentRequirements.find(
          (req) => req.key === doc.key
        );
        return {
          documentId: null,
          documentTypeId: requirement?.documentTypeId ?? 0,
          originalFileName: doc.name,
          storagePath: `/uploads/${doc.name}`,
          fileSizeBytes: doc.sizeBytes ?? 0,
        };
      });

    const documentsAndFeesPayload: DocumentsAndFeeRequest = {
      applicationId: this.applicationId()!,
      updatedByUserId: currentUserId,
      documents: documentsPayload,
      feeDetail: {
        totalMembers: this.members().length,
        shareCapital: this.totalShareCapital(),
        estimatedRegistrationFee: this.estimatedRegistrationFee(),
        calculatedRegistrationFee: this.estimatedRegistrationFee(),
      },
    };

    this.isSubmitting.set(true);
    try {
      console.log(
        firstValueFrom(
          this.registrationService.saveDocumentsAndFees(documentsAndFeesPayload)
        )
      );
      await firstValueFrom(
        this.registrationService.saveDocumentsAndFees(documentsAndFeesPayload)
      );
      this.statusMessage.set(
        'Documents saved. Review and submit your application.'
      );
      this.currentStepIndex.set(3);
      this.errorMessage.set('');
    } catch (error: any) {
      console.log(
        firstValueFrom(
          this.registrationService.saveDocumentsAndFees(documentsAndFeesPayload)
        )
      );
      const message =
        error?.error?.message ||
        error?.error ||
        'Unable to save documents right now. Please try again.';
      this.errorMessage.set(message);
    } finally {
      this.isSubmitting.set(false);
    }
  }

  private calculateRegistrationFee(): number {
    const memberFee = this.members().length * 10;
    const shareCapitalFee = this.totalShareCapital() * 0.001;
    const total = memberFee + shareCapitalFee;
    return Number.isFinite(total) ? Number(total.toFixed(2)) : 0;
  }

  private async submitApplication(): Promise<void> {
    this.statusMessage.set('');
    this.errorMessage.set('');

    if (!this.applicationId()) {
      this.errorMessage.set(
        'Save society details first to generate an application ID.'
      );
      this.currentStepIndex.set(0);
      return;
    }

    const currentUserId =
      this.authService.currentUser?.id ?? this.authService.userId;
    if (!currentUserId) {
      this.errorMessage.set(
        'Unable to identify the logged-in user. Please sign in again.'
      );
      return;
    }

    const submissionPayload: ApplicationSubmissionRequest = {
      applicationId: this.applicationId()!,
      submittedByUserId: currentUserId,
      remarks: 'Submitted via portal',
    };

    this.isSubmitting.set(true);
    try {
      const submissionResult = await firstValueFrom(
        this.registrationService.submitApplication(submissionPayload)
      );
      this.statusMessage.set(
        `Application ${submissionResult.applicationNumber} submitted successfully.`
      );
      this.resetForms();
    } catch (error: any) {
      const message =
        error?.error?.message ||
        error?.error ||
        'Unable to submit the application right now. Please try again.';
      this.errorMessage.set(message);
    } finally {
      this.isSubmitting.set(false);
    }
  }

  resetForms(): void {
    this.societyForm.reset({
      proposedSocietyName: '',
      sector: '',
      districtId: '',
      areaOfOperations: '',
      officeAddress: '',
      pinCode: '',
      contactEmail: '',
      contactMobile: '',
      primaryContactPerson: '',
    });
    this.newMemberForm.reset({
      name: '',
      aadhaar: '',
      shareCapital: '',
      address: '',
      designationId: String(this.memberDesignations[0].id),
    });
    this.members.set([]);
    this.documents.set(this.createEmptyDocumentMap());
    this.memberCsvFile.set(null);
    this.resetPaymentState();
    this.applicationId.set(null);
    this.currentStepIndex.set(0);
  }

  handleResetRequest(): void {
    this.resetForms();
    this.statusMessage.set('');
    this.errorMessage.set('');
  }

  hasSocietyError(
    controlName: keyof typeof this.societyForm.controls
  ): boolean {
    const control = this.societyForm.get(controlName);
    return !!control && control.invalid && (control.dirty || control.touched);
  }

  hasMemberError(
    controlName: keyof typeof this.newMemberForm.controls
  ): boolean {
    const control = this.newMemberForm.get(controlName);
    return !!control && control.invalid && (control.dirty || control.touched);
  }

  memberCountClasses(): string {
    return this.members().length >= this.minMembersRequired
      ? 'text-emerald-600'
      : 'text-amber-600';
  }

  trackMember(_: number, member: RegistrationMemberInput): string {
    return member.id;
  }

  private createEmptyDocumentMap(): Record<
    string,
    RegistrationDocumentInput | null
  > {
    return this.documentRequirements.reduce<
      Record<string, RegistrationDocumentInput | null>
    >((acc, req) => {
      acc[req.key] = null;
      return acc;
    }, {});
  }

  private isGuid(value: string | null | undefined): boolean {
    if (!value) return false;
    return /^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$/.test(
      value
    );
  }

  private resetPaymentState(): void {
    this.paymentDetails.set(null);
    this.paymentMessage.set('');
    this.paymentError.set('');
    this.paymentProcessing.set(false);
  }
}
