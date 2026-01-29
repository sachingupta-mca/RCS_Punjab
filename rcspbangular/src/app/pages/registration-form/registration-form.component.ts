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
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import {
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ApplicationRegistrationService } from '../../core/services/application-registration.service';
import {
  ApplicationRegistrationDetail,
  ApplicationSubmissionRequest,
  DocumentsAndFeeRequest,
  MemberDetailRequest,
  MembersUpsertRequest,
  DocumentUpload,
  RegistrationDocumentInput,
  RegistrationMemberInput,
  SocietyContactDetailsRequest,
  isDraftLikeStatus,
  isReturnedToApplicantStatus,
} from '../../core/models/application-registration.models';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';
import { AuthService } from '../../core/services/auth.service';
import { LocationService } from '../../core/services/location.service';
import { BlockOption, DistrictOption } from '../../core/models/location.models';
import { TypeOfSociety } from '../../core/models/type-of-society.models';
import { TypeOfSocietyService } from '../../core/services/type-of-society.service';
import { PaymentGatewayService } from '../../core/services/payment-gateway.service';
import {
  CreatePaymentRequest,
  CreatePaymentResponse,
} from '../../core/models/payment-gateway.models';
import { ApplicableAct } from '../../core/models/applicable-act.models';
import { ApplicableActService } from '../../core/services/applicable-act.service';
import { environment } from '../../../environments/environment';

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
  private readonly applicableActService = inject(ApplicableActService);
  private readonly paymentGatewayService = inject(PaymentGatewayService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly apiBase = environment.rcsapiBaseUrl.replace(/\/$/, '');

  readonly minMembersRequired = 21;
  readonly sectors = signal<SectorOption[]>([]);
  readonly sectorsLoading = signal(true);
  readonly sectorsError = signal('');
  readonly applicableActs = signal<ApplicableAct[]>([]);
  readonly applicableActsLoading = signal(true);
  readonly applicableActsError = signal('');
  readonly selectedApplicableActId = signal<number | null>(null);
  readonly selectedApplicableAct = computed(() => {
    const actId = this.selectedApplicableActId();
    if (!actId) {
      return null;
    }
    return this.applicableActs().find((act) => act.actId === actId) ?? null;
  });
  readonly selectedApplicableActFee = computed(
    () => this.selectedApplicableAct()?.registrationFee ?? 0,
  );
  readonly memberContributionFee = computed(() =>
    Number((this.members().length * 10).toFixed(2)),
  );
  readonly shareCapitalAssessmentFee = computed(() =>
    Number((this.totalShareCapital() * 0.001).toFixed(2)),
  );
  readonly applicableActFeeAmount = computed(() =>
    Number(this.selectedApplicableActFee().toFixed(2)),
  );

  readonly documentRequirements: DocumentRequirement[] = [
    {
      key: 'proofOfAddress',
      label: 'Proof of Office Address',
      required: true,
      documentTypeId: 2, // AddressProof in DB seed
    },
    {
      key: 'bankCertificate',
      label: 'Bank Certificate (Share Capital)',
      required: true,
      documentTypeId: 4, // BankCertificate in DB seed
    },
    {
      key: 'draftByeLaws',
      label: 'Draft Bye-Laws',
      required: true,
      documentTypeId: 1, // ByeLaws in DB seed
    },
    {
      key: 'noticeBoardPhoto',
      label: 'Photo of Notice Board',
      required: true,
      documentTypeId: 5, // NoticeBoardPhoto in DB seed
    },
    {
      key: 'memberListCSV',
      label: 'Member List with Signatures',
      required: true,
      documentTypeId: 5, // reuse existing type to stay within seeded IDs
    },
    {
      key: 'resolutionUpload',
      label: `Promoters' Meeting Resolution`,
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
    applicableActId: ['', [Validators.required]],
    districtId: ['', [Validators.required]],
    blockId: ['', [Validators.required]],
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
    fathersName: ['', [Validators.required, Validators.maxLength(256)]],
    age: [
      '',
      [
        Validators.required,
        Validators.min(18),
        Validators.max(120),
        Validators.pattern(/^\d+$/),
      ],
    ],
    occupation: ['', [Validators.required, Validators.maxLength(256)]],
    gender: ['', [Validators.required]],
  });

  readonly members = signal<RegistrationMemberInput[]>([]);
  readonly documents = signal<Record<string, RegistrationDocumentInput | null>>(
    this.createEmptyDocumentMap(),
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
    () => this.steps[this.currentStepIndex()]?.key ?? 'details',
  );
  readonly applicationId = signal<string | null>(null);
  readonly isEditMode = signal(false);
  readonly draftLoading = signal(false);
  readonly draftLoadError = signal('');
  readonly submitConfirmationOpen = signal(false);
  readonly submitSuccessOpen = signal(false);
  readonly submittedApplicationNumber = signal<string | null>(null);

  readonly totalShareCapital = computed(() =>
    this.members().reduce((sum, member) => sum + (member.shareCapital || 0), 0),
  );
  readonly estimatedRegistrationFee = computed(() =>
    this.calculateRegistrationFee(),
  );

  readonly documentStates = computed(() =>
    this.documentRequirements.map((req) => ({
      ...req,
      value: this.documents()[req.key],
    })),
  );
  readonly uploadedDocumentsCount = computed(
    () =>
      this.documentRequirements.filter((req) => !!this.documents()[req.key])
        .length,
  );
  readonly pendingDocumentsCount = computed(
    () =>
      this.documentRequirements.filter(
        (req) => req.required && !this.documents()[req.key],
      ).length,
  );
  readonly canInitiatePayment = computed(
    () =>
      !!this.applicationId() &&
      this.pendingDocumentsCount() === 0 &&
      !this.paymentProcessing(),
  );
  readonly districtOptions = signal<DistrictOption[]>([]);
  readonly districtsLoading = signal(true);
  readonly districtsError = signal('');

  readonly blockOptions = signal<BlockOption[]>([]);

  readonly blocksLoading = signal(true);
  readonly blocksError = signal('');

  ngOnInit(): void {
    this.loadDistricts();
    this.loadBlocks();
    const districtControl = this.societyForm.get('districtId');
    if (districtControl) {
      districtControl.valueChanges
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe(() => {
          this.loadBlocks();
          this.societyForm.patchValue({ blockId: '' });
        });
    }
    this.loadSocietyTypes();
    this.loadApplicableActs();
    const applicableActControl = this.societyForm.get('applicableActId');
    if (applicableActControl) {
      applicableActControl.valueChanges
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe(() => this.syncSelectedApplicableAct());
      this.syncSelectedApplicableAct();
    }
    this.tryResumeDraft();
  }

  addMember(): void {
    this.errorMessage.set('');

    // Normalize inputs so minor formatting (spaces, commas) doesn't block validation.
    const nameCtrl = this.newMemberForm.get('name');
    const aadhaarCtrl = this.newMemberForm.get('aadhaar');
    const shareCapitalCtrl = this.newMemberForm.get('shareCapital');
    const addressCtrl = this.newMemberForm.get('address');
    const designationCtrl = this.newMemberForm.get('designationId');
    const fathersNameCtrl = this.newMemberForm.get('fathersName');
    const ageCtrl = this.newMemberForm.get('age');
    const occupationCtrl = this.newMemberForm.get('occupation');
    const genderCtrl = this.newMemberForm.get('gender');

    if (nameCtrl) {
      nameCtrl.setValue(nameCtrl.value.trim());
    }
    if (fathersNameCtrl) {
      fathersNameCtrl.setValue(fathersNameCtrl.value.trim());
    }
    if (occupationCtrl) {
      occupationCtrl.setValue(occupationCtrl.value.trim());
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
        'Please fill all required member fields before adding.',
      );
      return;
    }
    const value = this.newMemberForm.getRawValue();
    const designationId = Number(value.designationId);
    const designation = this.memberDesignations.find(
      (option) => option.id === designationId,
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
      fathersName: value.fathersName.trim(),
      age: Number(value.age),
      occupation: value.occupation.trim(),
      gender: value.gender,
    };

    this.members.update((current) => [...current, member]);
    this.newMemberForm.reset({
      name: '',
      aadhaar: '',
      shareCapital: '',
      address: '',
      designationId: String(this.memberDesignations[0].id),
      fathersName: '',
      age: '',
      occupation: '',
      gender: '',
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
          'Unable to load society types. Please try again.',
        );
        this.sectors.set([]);
      })
      .finally(() => this.sectorsLoading.set(false));
  }

  private loadApplicableActs(): void {
    this.applicableActsLoading.set(true);
    this.applicableActsError.set('');
    firstValueFrom(this.applicableActService.getAll())
      .then((acts) => {
        const activeActs = (acts ?? []).filter((act) => act.isActive);
        this.applicableActs.set(activeActs);
      })
      .catch((error) => {
        console.error('Failed to load applicable acts', error);
        this.applicableActsError.set(
          'Unable to load applicable acts. Please try again.',
        );
        this.applicableActs.set([]);
      })
      .finally(() => this.applicableActsLoading.set(false));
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
  private loadBlocks(): void {
    const districtId = this.societyForm.get('districtId')?.value;
    if (!districtId) {
      this.blockOptions.set([]);
      return;
    }

    this.blocksLoading.set(true);
    this.blocksError.set('');
    firstValueFrom(this.locationService.getBlocks(districtId))
      .then((blocks) => {
        this.blockOptions.set(blocks ?? []);
      })
      .catch((error) => {
        console.error('Failed to load blocks', error);
        this.blocksError.set('Unable to load blocks. Please try again.');
        this.blockOptions.set([]);
      })
      .finally(() => this.blocksLoading.set(false));
  }

  removeMember(memberId: string): void {
    this.members.update((current) =>
      current.filter((member) => member.id !== memberId),
    );
  }

  handleDocumentChange(key: string, event: Event): void {
    const target = event.target as HTMLInputElement;
    const file = target.files?.[0] ?? null;
    const requirement = this.getDocumentRequirement(key);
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

  downloadSampleCsv(): void {
    const csvContent =
      'FullName,Aadhaar,FullAddress,ShareCapital,DesignationId,FathersName,Age,Occupation,Gender\n' +
      'Aarav Singh,123456789012,123 Main St Punjab,1000,1,Rohan Singh,35,Farmer,Male\n';

    const blob = new Blob([csvContent], { type: 'text/csv' });
    const url = window.URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = 'member_list_sample.csv';
    link.click();
    window.URL.revokeObjectURL(url);
  }

  handleMemberCsvChange(event: Event): void {
    const target = event.target as HTMLInputElement;
    const file = target.files?.[0] ?? null;
    this.memberCsvFile.set(file);

    if (file) {
      const reader = new FileReader();
      reader.onload = (e) => {
        const text = e.target?.result as string;
        this.parseMemberCsv(text);
      };
      reader.readAsText(file);
    }
  }

  private parseMemberCsv(csvText: string): void {
    const lines = csvText.split(/\r\n|\n/);
    if (lines.length < 2) {
      this.errorMessage.set('The CSV file appears to be empty or invalid.');
      return;
    }

    const newMembers: RegistrationMemberInput[] = [];
    // Start from index 1 to skip header
    for (let i = 1; i < lines.length; i++) {
      const line = lines[i].trim();
      if (!line) {
        continue;
      }

      // Simple CSV split handling - assumes no commas in fields for now
      // For robust parsing, a library or regex is better, but this suffices for the sample
      const columns = line.split(',');
      if (columns.length < 5) {
        continue; // Skip invalid lines
      }

      const [
        fullName,
        aadhaar,
        fullAddress,
        shareCapital,
        designationIdStr,
        fathersName,
        ageStr,
        occupation,
        gender,
      ] = columns.map((c) => c.trim());

      const designationId = Number(designationIdStr);
      const designation = this.memberDesignations.find(
        (d) => d.id === designationId,
      );

      if (
        fullName &&
        /^\d{12}$/.test(aadhaar) &&
        !isNaN(Number(shareCapital)) &&
        designation
      ) {
        newMembers.push({
          id: `mem-csv-${Date.now()}-${i}`,
          name: fullName,
          aadhaar: aadhaar,
          address: fullAddress || '',
          shareCapital: Number(shareCapital),
          designationId: designation.id,
          designation: designation.label,
          fathersName: fathersName,
          age: Number(ageStr) || 18,
          occupation: occupation,
          gender: gender,
        });
      }
    }

    if (newMembers.length > 0) {
      this.members.update((current) => [...current, ...newMembers]);
      // Clear file input so same file can be selected again if needed,
      // though user might want to keep the name visible.
      // We will keep the file set in signal for display but maybe we don't need to clear it?
      // Logic for removing is already in the UI.
      this.errorMessage.set('');
    } else {
      this.errorMessage.set(
        'No valid members found in CSV. Please check the format.',
      );
    }
  }

  clearMemberCsv(): void {
    this.memberCsvFile.set(null);
  }

  private tryResumeDraft(): void {
    const routeParamId =
      this.route.snapshot.paramMap.get('applicationId')?.trim() ?? '';
    const queryParamId =
      this.route.snapshot.queryParamMap.get('applicationId')?.trim() ?? '';
    const applicationId = routeParamId || queryParamId;
    if (!applicationId) {
      return;
    }

    this.draftLoading.set(true);
    this.draftLoadError.set('');
    firstValueFrom(this.registrationService.getApplicationById(applicationId))
      .then((detail) => {
        if (!detail) {
          this.draftLoadError.set(
            'Unable to load the requested application draft.',
          );
          return;
        }
        this.prefillDraft(detail);
      })
      .catch((error: any) => {
        console.error('Failed to load draft application', error);
        const message =
          error?.error?.message ||
          error?.error ||
          error?.message ||
          'Unable to load the requested draft application.';
        this.draftLoadError.set(message);
        this.errorMessage.set(message);
      })
      .finally(() => this.draftLoading.set(false));
  }

  private prefillDraft(detail: ApplicationRegistrationDetail): void {
    const statusHints = this.extractStatusLabels(detail);
    if (!isDraftLikeStatus(detail.statusId, ...statusHints)) {
      const message =
        'Only draft or returned applications can be edited. The selected application is already under review.';
      this.draftLoadError.set(message);
      this.errorMessage.set(message);
      return;
    }

    this.draftLoadError.set('');
    this.isEditMode.set(true);
    this.applicationId.set(detail.applicationId);
    this.patchSocietyForm(detail);
    this.members.set(this.mapMembersFromDetail(detail));
    this.documents.set(this.mapDocumentsFromDetail(detail.documents));
    this.memberCsvFile.set(null);
    this.resetPaymentState();
    const resumeMessage = this.findReturnedLabel(statusHints)
      ? `Returned application ${
          detail.applicationNumber || detail.applicationId
        } loaded. Update the draft and resubmit once corrections are done.`
      : `Draft ${
          detail.applicationNumber || detail.applicationId
        } loaded. Continue where you left off.`;
    this.statusMessage.set(resumeMessage);
    this.currentStepIndex.set(this.determineResumeStep(detail));
  }

  private patchSocietyForm(detail: ApplicationRegistrationDetail): void {
    const contact = detail.societyContactDetails;
    if (!contact) {
      return;
    }

    this.societyForm.patchValue({
      proposedSocietyName: contact.proposedSocietyName || '',
      sector: contact.typeOfSocietyId ? String(contact.typeOfSocietyId) : '',
      applicableActId: contact.applicableActId
        ? String(contact.applicableActId)
        : '',
      districtId: contact.districtId ? String(contact.districtId) : '',
      blockId: contact.blockId ? String(contact.blockId) : '',
      areaOfOperations: contact.areaOfOperations || '',
      officeAddress: contact.proposedRegisteredAddress || '',
      pinCode: contact.pinCode || '',
      contactEmail: contact.societyEmail || '',
      contactMobile: contact.contactMobile || '',
      primaryContactPerson: contact.primaryContactPersonName || '',
    });

    if (contact.applicableActId) {
      this.selectedApplicableActId.set(contact.applicableActId);
    }
  }

  private mapMembersFromDetail(
    detail: ApplicationRegistrationDetail,
  ): RegistrationMemberInput[] {
    if (!detail.members?.length) {
      return [];
    }

    return detail.members.map((member) => ({
      id: member.memberId,
      name: member.fullName,
      aadhaar: member.aadhaar,
      address: member.fullAddress,
      designation: member.designationName || 'Member',
      designationId: member.designationId,
      shareCapital: member.shareCapital,
      fathersName: member.fathersName,
      age: member.age,
      occupation: member.occupation,
      gender: member.gender,
    }));
  }

  private generateDownloadUrl(
    applicationId: string,
    documentId: string,
  ): string {
    return `${this.apiBase}/registrations/${applicationId}/documents/${documentId}/download`;
  }

  private resolveDocumentUrl(path?: string | null): string | null {
    const trimmed = path?.trim();
    if (!trimmed) {
      return null;
    }
    if (/^https?:\/\//i.test(trimmed)) {
      return trimmed;
    }
    const normalized = trimmed.startsWith('/') ? trimmed : `/${trimmed}`;
    return `${this.apiBase}${normalized}`;
  }

  // Update mapDocumentsFromDetail to use generateDownloadUrl
  private mapDocumentsFromDetail(
    documents: DocumentUpload[] | undefined,
  ): Record<string, RegistrationDocumentInput | null> {
    const docMap = this.createEmptyDocumentMap();
    if (!documents?.length) {
      return docMap;
    }

    const assignedDocuments = new Set<string>();
    const appId = this.applicationId();

    for (const requirement of this.documentRequirements) {
      const match = documents.find(
        (doc) =>
          doc.documentTypeId === requirement.documentTypeId &&
          !assignedDocuments.has(doc.documentId),
      );
      if (!match) {
        continue;
      }

      docMap[requirement.key] = {
        key: requirement.key,
        name: match.originalFileName,
        type: match.documentTypeName || 'document',
        status: 'Uploaded',
        sizeBytes: match.fileSizeBytes,
        url: appId
          ? this.generateDownloadUrl(appId, match.documentId)
          : this.resolveDocumentUrl(match.storagePath),
        storagePath: match.storagePath,
        documentId: match.documentId,
        documentTypeId: match.documentTypeId,
      };
      assignedDocuments.add(match.documentId);
    }

    return docMap;
  }

  private determineResumeStep(detail: ApplicationRegistrationDetail): number {
    if (!detail.societyContactDetails) {
      return 0;
    }
    if (!detail.members?.length) {
      return 1;
    }
    if (!detail.documents?.length) {
      return 2;
    }
    return 3;
  }

  private getDocumentRequirement(key: string): DocumentRequirement | undefined {
    return this.documentRequirements.find((doc) => doc.key === key);
  }

  async initiateOnlinePayment(): Promise<void> {
    this.paymentError.set('');
    this.paymentMessage.set('');

    const applicationId = this.applicationId();
    if (!applicationId) {
      this.paymentError.set(
        'Generate an application ID before initiating payment.',
      );
      this.currentStepIndex.set(0);
      return;
    }

    if (this.pendingDocumentsCount() > 0) {
      this.paymentError.set(
        'Upload all mandatory documents before continuing to payment.',
      );
      return;
    }

    const currentUserId =
      this.authService.currentUser?.id ?? this.authService.userId;
    if (!currentUserId) {
      this.paymentError.set(
        'Unable to identify the logged-in user. Please sign in again.',
      );
      return;
    }

    const amount = this.estimatedRegistrationFee();
    if (amount <= 0) {
      this.paymentError.set(
        'Registration fee could not be calculated. Verify member data.',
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
        this.openSubmitConfirmation();
        break;
    }
  }

  openSubmitConfirmation(): void {
    this.statusMessage.set('');
    this.errorMessage.set('');

    if (!this.applicationId()) {
      this.errorMessage.set(
        'Save society details first to generate an application ID.',
      );
      this.currentStepIndex.set(0);
      return;
    }

    const currentUserId =
      this.authService.currentUser?.id ?? this.authService.userId;
    if (!currentUserId) {
      this.errorMessage.set(
        'Unable to identify the logged-in user. Please sign in again.',
      );
      return;
    }

    this.submitConfirmationOpen.set(true);
  }

  closeSubmitConfirmation(): void {
    this.submitConfirmationOpen.set(false);
  }

  async confirmSubmitApplication(): Promise<void> {
    if (this.isSubmitting()) {
      return;
    }
    this.submitConfirmationOpen.set(false);
    await this.submitApplication();
  }

  closeSubmitSuccess(): void {
    this.submitSuccessOpen.set(false);
    this.submittedApplicationNumber.set(null);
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
        'Please fill in the highlighted fields to continue.',
      );
      return;
    }

    const currentUserId =
      this.authService.currentUser?.id ?? this.authService.userId;
    if (!currentUserId) {
      this.errorMessage.set(
        'Unable to identify the logged-in user. Please sign in again.',
      );
      return;
    }

    const formValue = this.societyForm.getRawValue();
    const typeOfSocietyId = Number(formValue.sector);
    const selectedSector = this.sectors().find(
      (sector) => sector.typeId === typeOfSocietyId,
    );
    const applicableActId = Number(formValue.applicableActId);
    const selectedAct = this.applicableActs().find(
      (act) => act.actId === applicableActId,
    );
    const districtId = Number(formValue.districtId);
    const blockId = Number(formValue.blockId);
    if (
      !selectedSector ||
      !selectedAct ||
      typeOfSocietyId <= 0 ||
      applicableActId <= 0 ||
      Number.isNaN(typeOfSocietyId) ||
      Number.isNaN(applicableActId) ||
      Number.isNaN(districtId) ||
      Number.isNaN(blockId)
    ) {
      console.error('Society Details Validation Failed', {
        typeOfSocietyId,
        selectedSector,
        applicableActId,
        selectedAct,
        districtId,
        blockId,
        formValue,
      });
      this.errorMessage.set(
        'Select a valid society type, applicable act, district, and block before continuing.',
      );
      return;
    }

    const societyPayload: SocietyContactDetailsRequest = {
      applicationId: this.applicationId(),
      applicantUserId: currentUserId,
      createdByUserId: currentUserId,
      proposedSocietyName: formValue.proposedSocietyName.trim(),
      typeOfSocietyId,
      applicableActId,
      areaOfOperations: formValue.areaOfOperations.trim(),
      districtId,
      blockId,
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
        this.registrationService.saveSocietyContactDetails(societyPayload),
      );
      this.applicationId.set(contactResponse.applicationId);
      this.statusMessage.set(
        'Society & contact details saved. Continue to add promoter members.',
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
        'Save society details first to generate an application ID.',
      );
      this.currentStepIndex.set(0);
      return;
    }

    if (!this.members().length) {
      this.errorMessage.set(
        'Add at least one promoter member before continuing.',
      );
      return;
    }

    const currentUserId =
      this.authService.currentUser?.id ?? this.authService.userId;
    if (!currentUserId) {
      this.errorMessage.set(
        'Unable to identify the logged-in user. Please sign in again.',
      );
      return;
    }

    const membersPayload: MemberDetailRequest[] = this.members().map(
      (member) => {
        const derivedDesignationId =
          member.designationId ??
          this.memberDesignations.find(
            (option) => option.label === member.designation,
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
          fathersName: member.fathersName,
          age: member.age,
          occupation: member.occupation,
          gender: member.gender,
        };
      },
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
        this.registrationService.saveMembers(membersRequest),
      );
      this.statusMessage.set(
        'Members saved successfully. Continue to upload documents.',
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
        'Save society details first to generate an application ID.',
      );
      this.currentStepIndex.set(0);
      return;
    }

    const missingDocuments = this.documentRequirements.filter(
      (doc) => doc.required && !this.documents()[doc.key],
    );
    if (missingDocuments.length) {
      this.errorMessage.set(
        'Upload all mandatory documents before continuing.',
      );
      return;
    }

    const currentUserId =
      this.authService.currentUser?.id ?? this.authService.userId;
    if (!currentUserId) {
      this.errorMessage.set(
        'Unable to identify the logged-in user. Please sign in again.',
      );
      return;
    }

    this.isSubmitting.set(true);

    // 1. Upload Pending Files
    try {
      const currentDocs = this.documents();
      const updatedDocs = { ...currentDocs };
      let hasUploads = false;

      for (const key of Object.keys(updatedDocs)) {
        const doc = updatedDocs[key];
        // Only upload if there is a file object
        if (doc && doc.file) {
          hasUploads = true;
          const requirement = this.getDocumentRequirement(doc.key);
          const documentTypeId =
            doc.documentTypeId ?? requirement?.documentTypeId ?? 0;

          const uploadResponse = await firstValueFrom(
            this.registrationService.uploadDocument(
              this.applicationId()!,
              currentUserId,
              documentTypeId,
              doc.file,
              doc.documentId,
            ),
          );

          // Update local state with server response
          updatedDocs[key] = {
            ...doc,
            documentId: uploadResponse.documentId,
            storagePath: uploadResponse.storagePath,
            name: uploadResponse.originalFileName,
            url: this.generateDownloadUrl(
              this.applicationId()!,
              uploadResponse.documentId,
            ),
            file: undefined, // Clear file to prevent re-upload
            status: 'Uploaded',
          };
        }
      }

      if (hasUploads) {
        this.documents.set(updatedDocs);
      }

      // 2. Save Documents Metadata & Fee
      const documentsPayload = Object.values(this.documents())
        .filter((doc): doc is RegistrationDocumentInput => !!doc)
        .map((doc) => {
          const requirement = this.getDocumentRequirement(doc.key);
          const documentTypeId =
            doc.documentTypeId ?? requirement?.documentTypeId ?? 0;
          return {
            documentId: doc.documentId ?? null,
            documentTypeId,
            originalFileName: doc.name,
            storagePath: doc.storagePath ?? '',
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

      await firstValueFrom(
        this.registrationService.saveDocumentsAndFees(documentsAndFeesPayload),
      );
      this.statusMessage.set(
        'Documents saved. Review and submit your application.',
      );
      this.currentStepIndex.set(3);
      this.errorMessage.set('');
    } catch (error: any) {
      console.error('Document save failed', error);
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
    const total =
      this.memberContributionFee() +
      this.shareCapitalAssessmentFee() +
      this.applicableActFeeAmount();
    return Number(total.toFixed(2));
  }

  private async submitApplication(): Promise<void> {
    this.statusMessage.set('');
    this.errorMessage.set('');

    if (!this.applicationId()) {
      this.errorMessage.set(
        'Save society details first to generate an application ID.',
      );
      this.currentStepIndex.set(0);
      return;
    }

    const currentUserId =
      this.authService.currentUser?.id ?? this.authService.userId;
    if (!currentUserId) {
      this.errorMessage.set(
        'Unable to identify the logged-in user. Please sign in again.',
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
        this.registrationService.submitApplication(submissionPayload),
      );
      this.statusMessage.set(
        `Application ${submissionResult.applicationNumber} submitted successfully.`,
      );
      this.submittedApplicationNumber.set(
        submissionResult.applicationNumber || null,
      );
      this.submitSuccessOpen.set(true);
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
      applicableActId: '',
      districtId: '',
      blockId: '',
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
    this.syncSelectedApplicableAct();
  }

  handleResetRequest(): void {
    this.resetForms();
    this.statusMessage.set('');
    this.errorMessage.set('');
  }

  private extractStatusLabels(
    detail: ApplicationRegistrationDetail,
  ): (string | null | undefined)[] {
    const anyDetail = detail as any;
    return [
      detail.statusName,
      (anyDetail?.workflowStatus as string | null | undefined) ?? null,
      (anyDetail?.workflowStatusName as string | null | undefined) ?? null,
      (anyDetail?.currentWorkflowStatus as string | null | undefined) ?? null,
      (anyDetail?.currentStatus as string | null | undefined) ?? null,
      (anyDetail?.status as string | null | undefined) ?? null,
    ];
  }

  private findReturnedLabel(
    labels: (string | null | undefined)[],
  ): string | null {
    return labels.find((label) => isReturnedToApplicantStatus(label)) ?? null;
  }

  hasSocietyError(
    controlName: keyof typeof this.societyForm.controls,
  ): boolean {
    const control = this.societyForm.get(controlName);
    return !!control && control.invalid && (control.dirty || control.touched);
  }

  hasMemberError(
    controlName: keyof typeof this.newMemberForm.controls,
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
      value,
    );
  }

  private resetPaymentState(): void {
    this.paymentDetails.set(null);
    this.paymentMessage.set('');
    this.paymentError.set('');
    this.paymentProcessing.set(false);
  }

  private syncSelectedApplicableAct(): void {
    const control = this.societyForm.get('applicableActId');
    const parsed = Number(control?.value ?? '');
    if (Number.isFinite(parsed) && parsed > 0) {
      this.selectedApplicableActId.set(parsed);
    } else {
      this.selectedApplicableActId.set(null);
    }
  }
}
