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
  FormGroup,
} from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { ApplicationRegistrationService } from '../../core/services/application-registration.service';
import {
  ApplicationCommonFieldsRequest,
  ApplicationRegistrationSummary,
  ApplicationSocietyFormDataRequest,
  ApplicationSubmissionRequest,
  ConfirmPaymentRequest,
  DocumentsAndFeeRequest,
  InitiatePaymentRequest,
  MemberDetailRequest,
  MembersUpsertRequest,
  RegistrationDocumentInput,
  RegistrationMemberInput,
  isDraftLikeStatus,
} from '../../core/models/application-registration.models';
import {
  NCD_SECTOR_LABELS,
  NcdSectorCode,
  NcdSocietyFormData,
} from '../../core/models/ncd-society-forms.models';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';
import { AuthService } from '../../core/services/auth.service';
import { LocationService } from '../../core/services/location.service';
import { BlockOption, DistrictOption } from '../../core/models/location.models';
import { PrimaryActivity } from '../../core/models/primary-activity.models';
import { PrimaryActivityService } from '../../core/services/primary-activity.service';
import { SectorOperation } from '../../core/models/sector-operation.models';
import { SectorOperationService } from '../../core/services/sector-operation.service';
import { RegistrationAuthority } from '../../core/models/registration-authority.models';
import { RegistrationAuthorityService } from '../../core/services/registration-authority.service';
import { ApplicableAct } from '../../core/models/applicable-act.models';
import { ApplicableActService } from '../../core/services/applicable-act.service';
import {
  Designation,
  DesignationService,
} from '../../core/services/designation.service';
import {
  UrbanLocalBodyService,
  UrbanLocalBodyCategory,
  UrbanLocalBody,
  UlbWard,
} from '../../core/services/urban-local-body.service';
import {
  AuditTypeMasterService,
  AuditTypeMaster,
} from '../../core/services/audit-type-master.service';
import {
  AreaOfOperation,
  AreaOfOperationService,
} from '../../core/services/area-of-operation.service';
import { environment } from '../../../environments/environment';
import {
  SOCIETY_BASE_FIELDS,
  SOCIETY_DYNAMIC_FIELDS,
  FormFieldConfig,
} from '../../core/models/society-form-config';

// ─── Types ───────────────────────────────────────────────────────────────────

type DocumentRequirement = {
  key: string;
  label: string;
  helper?: string;
  required?: boolean;
  documentTypeId: number;
};

type StepKey =
  | 'common-fields'
  | 'society-form'
  | 'members'
  | 'documents'
  | 'fees'
  | 'review'
  | 'submit';

type Step = {
  key: StepKey;
  title: string;
  caption: string;
  icon: string;
};

type MemberDesignationOption = { id: number; label: string };

// ─── Component ───────────────────────────────────────────────────────────────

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
  private readonly primaryActivityService = inject(PrimaryActivityService);
  private readonly sectorOperationService = inject(SectorOperationService);
  private readonly registrationAuthorityService = inject(
    RegistrationAuthorityService,
  );
  private readonly applicableActService = inject(ApplicableActService);
  private readonly designationService = inject(DesignationService);
  private readonly urbanLocalBodyService = inject(UrbanLocalBodyService);
  private readonly areaOfOperationService = inject(AreaOfOperationService);
  private readonly auditTypeMasterService = inject(AuditTypeMasterService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly apiBase = environment.rcsapiBaseUrl.replace(/\/$/, '');

  // ── Constants ─────────────────────────────────────────────────────────────

  readonly PROCESSING_FEE_AMOUNT = 600;
  readonly ncdSectorLabels = NCD_SECTOR_LABELS;
  readonly minMembersRequired = 1;

  // ── Steps ─────────────────────────────────────────────────────────────────

  readonly steps: Step[] = [
    {
      key: 'common-fields',
      title: 'Registration Common Form',
      caption: 'Society identity, location & contact',
      icon: 'description',
    },
    {
      key: 'society-form',
      title: '2.0 Society Form',
      caption: 'Sector-specific NCD fields',
      icon: 'ballot',
    },
    {
      key: 'members',
      title: 'S3: Member Details',
      caption: 'Promoter / member information',
      icon: 'groups',
    },
    {
      key: 'documents',
      title: 'S4: Documents',
      caption: 'Upload supporting documents',
      icon: 'file_present',
    },
    {
      key: 'fees',
      title: 'S5: Fees & Payment',
      caption: 'Pay processing & registration fees',
      icon: 'payments',
    },
    {
      key: 'review',
      title: 'S6: Review',
      caption: 'Verify application details',
      icon: 'fact_check',
    },
    {
      key: 'submit',
      title: 'S7: Submit',
      caption: 'Submit to District Registrar',
      icon: 'send',
    },
  ];

  // Generate audit years descending from CurrentYear to 1904
  readonly auditYears = Array.from({ length: 2026 - 1904 + 1 }, (_, i) => {
    const endYear = 2026 - i;
    const startYear = endYear - 1;
    return `${startYear}-${endYear}`;
  });

  readonly memberDesignations: MemberDesignationOption[] = [
    { id: 1, label: 'Promoter Member' },
    { id: 2, label: 'Chief Promoter' },
    { id: 3, label: 'Member' },
    { id: 4, label: 'President' },
    { id: 5, label: 'Secretary' },
    { id: 6, label: 'Treasurer' },
  ];

  readonly documentRequirements: DocumentRequirement[] = [
    {
      key: 'proofOfAddress',
      label: 'Proof of Office Address',
      required: true,
      documentTypeId: 2,
      helper: 'Electricity bill, rent agreement, or property papers',
    },
    {
      key: 'bankCertificate',
      label: 'Bank Certificate (Share Capital)',
      required: true,
      documentTypeId: 4,
      helper: 'Bank certificate showing share capital deposited',
    },
    {
      key: 'draftByeLaws',
      label: 'Draft Bye-Laws',
      required: true,
      documentTypeId: 1,
      helper: 'Signed draft bye-laws of the proposed society',
    },
    {
      key: 'noticeBoardPhoto',
      label: 'Photo of Notice Board',
      required: true,
      documentTypeId: 5,
      helper: 'Photo showing 14-day notice board',
    },
    {
      key: 'memberList',
      label: 'Member List with Signatures',
      required: true,
      documentTypeId: 5,
    },
    {
      key: 'resolution',
      label: "Promoters' Meeting Resolution",
      required: true,
      documentTypeId: 3,
      helper: 'Resolution passed in promoters meeting',
    },
    {
      key: 'aadhaarCopies',
      label: 'Aadhaar Copies (Members)',
      required: false,
      documentTypeId: 6,
      helper: 'Self-attested Aadhaar copies of all members',
    },
  ];

  // ── Step 1 Form: Common Details ─────────────────────────────────────────────

  readonly commonFieldsForm = this.fb.group({
    cooperativeSocietyName: [
      '',
      [Validators.required, Validators.maxLength(256)],
    ],
    localLangaugeSocietyName: [''],
    registrationAuthoritieId: [''],
    referenceYear: [''],
    dateRegistration: [''],
    registrationNumber: [''],
    cooperativeSocietyTypeId: ['', [Validators.required]],
    areaOfOperationId: [''],
    waterBodyTypeId: [''],
    sectorOfOperationType: [''],
    sectorOfOperation: [''],
    functionalStatus: [''],
    locationOfHeadQuarter: [''],
    stateCode: ['3'],
    districtCode: ['', [Validators.required]],
    blockCode: ['', [Validators.required]],
    gramPanchayatCode: [''],
    isCoastal: [''],
    villageCode: [''],
    urbanLocalBodyTypeCode: [''],
    urbanLocalBodyCode: [''],
    localityWardCode: [''],
    pincode: ['', [Validators.required, Validators.pattern(/^\d{6}$/)]],
    fullAddress: ['', [Validators.required]],
    contactPerson: ['', [Validators.required]],
    designation: [''],
    mobile: ['', [Validators.required, Validators.pattern(/^\d{10}$/)]],
    landline: [''],
    email: ['', [Validators.required, Validators.email]],
    membersOfSociety: [''],
    financialAudit: [''],
    auditCompleteYear: [''],
    categoryAudit: [''],
    isProfitMaking: [''],
    annualTurnover: [''],
    annualLoss: [''],
    isDividendPaid: [''],
    dividendRate: [''],
    operationAreaLocation: [''],
    bankType: [''],
    cooperativeSocietyBankId: [''],
    otherBank: [''],
    isMsmeRegistered: [''],
    cooperativeId: [''],
    pacsId: [''],
    panNo: [''],
    gstNo: [''],
    howManyBranches: [''],
    fullTimeSecretary: [''],
    mobileNumberOfSecretary: [''],
    alternateContactNoForPacs: [''],
    isAffiliatedUnion: [''],
    affiliatedUnionLevel: [''],
    affiliatedUnionName: [''],
    memberMaleGeneral: [0],
    memberMaleSc: [0],
    memberMaleSt: [0],
    memberMaleObc: [0],
    memberFemaleGeneral: [0],
    memberFemaleSc: [0],
    memberFemaleSt: [0],
    memberFemaleObc: [0],
    memberTransGeneral: [0],
    memberTransSc: [0],
    memberTransSt: [0],
    memberTransObc: [0],
  });

  getMemberCount(field: string): number {
    return +(this.commonFieldsForm.get(field)?.value || 0);
  }

  // ── Step 2 Form: Society-Specific (dynamic JSON) ───────────────────────────

  societyFormData = signal<NcdSocietyFormData>({} as NcdSocietyFormData);

  readonly societyBaseFields = SOCIETY_BASE_FIELDS;
  readonly societyDynamicFieldsMap = SOCIETY_DYNAMIC_FIELDS;

  readonly currentSectorSchema = computed<FormFieldConfig[]>(() => {
    const sectorId = this.selectedSectorId();
    if (!sectorId) return [];
    const fields = this.societyDynamicFieldsMap[sectorId] || [];
    return [...this.societyBaseFields, ...fields];
  });

  // ── Step 3 Form: Members ───────────────────────────────────────────────────

  readonly newMemberForm = this.fb.group({
    name: ['', [Validators.required]],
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
    category: ['General', [Validators.required]],
    photoFile: [null as File | null, [Validators.required]],
    signatureFile: [null as File | null, [Validators.required]],
  });

  // ── Signals ───────────────────────────────────────────────────────────────

  readonly sectorOperations = signal<SectorOperation[]>([]);
  readonly sectorOperationsLoading = signal(true);
  readonly sectorOperationsError = signal('');

  readonly registrationAuthorities = signal<RegistrationAuthority[]>([]);
  readonly registrationAuthoritiesLoading = signal(true);
  readonly registrationAuthoritiesError = signal('');

  readonly sectors = signal<PrimaryActivity[]>([]);
  readonly sectorsLoading = signal(true);
  readonly sectorsError = signal('');
  readonly applicableActs = signal<ApplicableAct[]>([]);
  readonly applicableActsLoading = signal(true);
  readonly applicableActsError = signal('');
  readonly districtOptions = signal<DistrictOption[]>([]);
  readonly districtsLoading = signal(true);
  readonly districtsError = signal('');
  readonly blockOptions = signal<BlockOption[]>([]);
  readonly blocksLoading = signal(true);
  readonly blocksError = signal('');

  readonly ulbCategories = signal<UrbanLocalBodyCategory[]>([]);
  readonly ulbCategoriesLoading = signal(false);
  readonly ulbCategoriesError = signal('');

  readonly ulbLocalBodies = signal<UrbanLocalBody[]>([]);
  readonly ulbLocalBodiesLoading = signal(false);
  readonly ulbLocalBodiesError = signal('');

  readonly ulbWards = signal<UlbWard[]>([]);
  readonly ulbWardsLoading = signal(false);
  readonly ulbWardsError = signal('');

  readonly designations = signal<Designation[]>([]);
  readonly designationsLoading = signal(true);
  readonly designationsError = signal('');

  readonly auditCategories = signal<AuditTypeMaster[]>([]);
  readonly auditCategoriesLoading = signal(true);
  readonly auditCategoriesError = signal('');

  readonly areaOfOperationsUrban = signal<AreaOfOperation[]>([]);
  readonly areaOfOperationsRural = signal<AreaOfOperation[]>([]);
  readonly areaOfOperationsLoading = signal(true);
  readonly areaOfOperationsError = signal('');

  readonly members = signal<RegistrationMemberInput[]>([]);
  readonly documents = signal<Record<string, RegistrationDocumentInput | null>>(
    this.createEmptyDocumentMap(),
  );
  readonly memberCsvFile = signal<File | null>(null);

  // Payment state
  readonly processingFeePaid = signal(false);
  readonly processingFeeTxId = signal<string | null>(null);
  readonly registrationFeeUnlocked = signal(false); // true after DR approves
  readonly registrationFeePaid = signal(false);
  readonly registrationFeeAmount = signal(0);
  readonly paymentProcessing = signal(false);
  readonly paymentMessage = signal('');
  readonly paymentError = signal('');

  // General state
  readonly statusMessage = signal('');
  readonly errorMessage = signal('');
  readonly isSubmitting = signal(false);
  readonly currentStepIndex = signal(0);
  readonly applicationId = signal<string | null>(null);
  readonly isEditMode = signal(false);
  readonly draftLoading = signal(false);
  readonly draftLoadError = signal('');
  readonly submittedApplicationNumber = signal<string | null>(null);

  // ── Computed ──────────────────────────────────────────────────────────────

  readonly currentStep = computed<StepKey>(
    () => this.steps[this.currentStepIndex()]?.key ?? 'common-fields',
  );

  readonly selectedSectorId = computed(() => {
    const val = this.commonFieldsForm.get('cooperativeSocietyTypeId')?.value;
    return val ? Number(val) : null;
  });

  readonly selectedSectorLabel = computed(() => {
    const id = this.selectedSectorId();
    return id ? (this.ncdSectorLabels[id] ?? 'Unknown Society Type') : null;
  });

  readonly selectedApplicableAct = computed(() => {
    const actId = Number(this.commonFieldsForm.get('applicableActId')?.value);
    return this.applicableActs().find((a) => a.actId === actId) ?? null;
  });

  // ── Computed member stats (gender × category) ───────────────────────────
  readonly memberStats = computed(() => {
    const list = this.members();
    const cats = ['General', 'SC', 'ST', 'OBC'] as const;
    const genders = ['Male', 'Female', 'Other'] as const;
    const count = (gender: string, cat: string) =>
      list.filter(
        (m) =>
          (m.gender ?? '').toLowerCase() === gender.toLowerCase() &&
          (m.category ?? 'General').toLowerCase() === cat.toLowerCase(),
      ).length;
    const rowTotal = (gender: string) =>
      cats.reduce((s, c) => s + count(gender, c), 0);
    const colTotal = (cat: string) =>
      genders.reduce((s, g) => s + count(g, cat), 0);
    const grandTotal = list.length;
    return { cats, genders, count, rowTotal, colTotal, grandTotal };
  });

  readonly selectedSectorTypeSig = toSignal(
    this.commonFieldsForm.controls.sectorOfOperationType.valueChanges,
    { initialValue: this.commonFieldsForm.value.sectorOfOperationType ?? '' },
  );

  readonly selectedActivityTypeSig = toSignal(
    this.commonFieldsForm.controls.cooperativeSocietyTypeId.valueChanges,
    {
      initialValue: this.commonFieldsForm.value.cooperativeSocietyTypeId ?? '',
    },
  );

  readonly filteredSectors = computed(() => {
    const selectedSectorStr = this.selectedSectorTypeSig();
    const allActivities = this.sectors();
    if (!selectedSectorStr) return allActivities;

    const selectedSectorId = Number(selectedSectorStr);
    return allActivities.filter(
      (a) => a.sectorOfOperation === selectedSectorId,
    );
  });

  readonly filteredRegistrationAuthorities = computed(() => {
    const activityIdStr = this.selectedActivityTypeSig();
    const allAuthorities = this.registrationAuthorities();
    if (!activityIdStr) return [];

    const activityId = Number(activityIdStr);
    return allAuthorities.filter(
      (a) => a.primaryActivityId === 0 || a.primaryActivityId === activityId,
    );
  });

  readonly totalShareCapital = computed(() =>
    this.members().reduce((sum, m) => sum + (m.shareCapital || 0), 0),
  );

  readonly memberCountClasses = computed(() => ({
    'text-rose-600': this.members().length < this.minMembersRequired,
    'text-emerald-600': this.members().length >= this.minMembersRequired,
    'font-semibold': true,
  }));

  readonly documentStates = computed(() =>
    this.documentRequirements.map((req) => ({
      ...req,
      value: this.documents()[req.key],
    })),
  );

  readonly pendingDocumentsCount = computed(
    () =>
      this.documentRequirements.filter(
        (req) => req.required && !this.documents()[req.key],
      ).length,
  );

  readonly canPayProcessingFee = computed(
    () =>
      !!this.applicationId() &&
      !this.processingFeePaid() &&
      !this.paymentProcessing(),
  );

  readonly canPayRegistrationFee = computed(
    () =>
      !!this.applicationId() &&
      this.processingFeePaid() &&
      this.registrationFeeUnlocked() &&
      !this.registrationFeePaid() &&
      !this.paymentProcessing(),
  );

  readonly canSubmit = computed(
    () =>
      !!this.applicationId() &&
      this.processingFeePaid() &&
      !this.isSubmitting(),
  );

  // Step validation – used to lock "Next" button
  readonly currentStepValid = computed(() => {
    switch (this.currentStep()) {
      case 'common-fields':
        return this.commonFieldsForm.valid;
      case 'society-form':
        return true; // dynamic – always allow next
      case 'members':
        return this.members().length >= this.minMembersRequired;
      case 'documents':
        return this.pendingDocumentsCount() === 0;
      case 'fees':
        return this.processingFeePaid();
      case 'review':
        return true;
      case 'submit':
        return true;
      default:
        return true;
    }
  });

  // ── Lifecycle ─────────────────────────────────────────────────────────────

  ngOnInit(): void {
    this.loadDistricts();
    this.loadSectorOperations();
    this.loadRegistrationAuthorities();
    this.loadSectors();
    this.loadApplicableActs();
    this.loadDesignations();
    this.loadAreaOfOperations();
    this.loadAuditCategories();

    // Auto-load blocks when district changes
    this.commonFieldsForm
      .get('districtCode')
      ?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((val) => {
        if (val) this.loadBlocks(val);
      });

    // Auto-load ULB Categories when state changes
    this.commonFieldsForm
      .get('stateCode')
      ?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((val) => {
        if (val) this.loadUlbCategories(Number(val));
      });

    // Initial load for State=3 (PUNJAB)
    this.loadUlbCategories(3);

    // Auto-load Urban Local Bodies when ULB Category changes
    this.commonFieldsForm
      .get('urbanLocalBodyTypeCode')
      ?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((val) => {
        const stateCode = this.commonFieldsForm.get('stateCode')?.value || '3';
        if (val && stateCode) {
          this.loadUlbLocalBodies(Number(stateCode), Number(val));
        }
      });

    // Auto-load Wards when Urban Local Body changes
    this.commonFieldsForm
      .get('urbanLocalBodyCode')
      ?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((val) => {
        if (val) this.loadUlbWards(Number(val));
      });

    // Load draft if editing
    this.route.params
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((params) => {
        const id = params['applicationId'];
        if (id) {
          this.applicationId.set(id);
          this.isEditMode.set(true);
          this.loadDraft(id);
        }
      });
  }

  // ── Data Loading ──────────────────────────────────────────────────────────

  private loadDistricts(): void {
    this.districtsLoading.set(true);
    this.locationService
      .getDistricts()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (districts) => {
          this.districtOptions.set(districts);
          this.districtsLoading.set(false);
        },
        error: () => {
          this.districtsError.set('Failed to load districts.');
          this.districtsLoading.set(false);
        },
      });
  }

  private loadBlocks(districtId?: string): void {
    if (!districtId) return;
    this.blocksLoading.set(true);
    this.locationService
      .getBlocks(districtId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (blocks) => {
          this.blockOptions.set(blocks);
          this.blocksLoading.set(false);
        },
        error: () => {
          this.blocksError.set('Failed to load blocks.');
          this.blocksLoading.set(false);
        },
      });
  }

  private loadSectorOperations(): void {
    this.sectorOperationsLoading.set(true);
    this.sectorOperationService
      .getAll()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (ops) => {
          this.sectorOperations.set(ops);
          this.sectorOperationsLoading.set(false);
        },
        error: () => {
          this.sectorOperationsError.set('Failed to load sector operations.');
          this.sectorOperationsLoading.set(false);
        },
      });
  }

  private loadRegistrationAuthorities(): void {
    this.registrationAuthoritiesLoading.set(true);
    this.registrationAuthorityService
      .getAll()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (auths) => {
          this.registrationAuthorities.set(auths);
          this.registrationAuthoritiesLoading.set(false);
        },
        error: () => {
          this.registrationAuthoritiesError.set(
            'Failed to load registration authorities.',
          );
          this.registrationAuthoritiesLoading.set(false);
        },
      });
  }

  private loadSectors(): void {
    this.sectorsLoading.set(true);
    this.primaryActivityService
      .getAll()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (sectors) => {
          this.sectors.set(sectors);
          this.sectorsLoading.set(false);
        },
        error: () => {
          this.sectorsError.set('Failed to load society types.');
          this.sectorsLoading.set(false);
        },
      });
  }

  private loadUlbCategories(stateCode: number): void {
    this.ulbCategoriesLoading.set(true);
    this.urbanLocalBodyService
      .getCategoriesByState(stateCode)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (cats) => {
          this.ulbCategories.set(cats);
          this.ulbCategoriesLoading.set(false);
        },
        error: () => {
          this.ulbCategoriesError.set('Failed to load ULB categories.');
          this.ulbCategoriesLoading.set(false);
        },
      });
  }

  private loadUlbLocalBodies(stateCode: number, categoryCode: number): void {
    this.ulbLocalBodiesLoading.set(true);
    this.urbanLocalBodyService
      .getLocalBodiesByCategory(stateCode, categoryCode)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (bodies) => {
          this.ulbLocalBodies.set(bodies);
          this.ulbLocalBodiesLoading.set(false);
        },
        error: () => {
          this.ulbLocalBodiesError.set('Failed to load local bodies.');
          this.ulbLocalBodiesLoading.set(false);
        },
      });
  }

  private loadUlbWards(localBodyCode: number): void {
    this.ulbWardsLoading.set(true);
    this.urbanLocalBodyService
      .getWardsByLocalBody(localBodyCode)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (wards) => {
          this.ulbWards.set(wards);
          this.ulbWardsLoading.set(false);
        },
        error: () => {
          this.ulbWardsError.set('Failed to load wards.');
          this.ulbWardsLoading.set(false);
        },
      });
  }

  private loadDesignations(): void {
    this.designationsLoading.set(true);
    this.designationService
      .getAll()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (desigs) => {
          this.designations.set(desigs);
          this.designationsLoading.set(false);
        },
        error: () => {
          this.designationsError.set('Failed to load designations.');
          this.designationsLoading.set(false);
        },
      });
  }

  private loadAreaOfOperations(): void {
    this.areaOfOperationsLoading.set(true);
    this.areaOfOperationService
      .getAll()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (ops) => {
          this.areaOfOperationsUrban.set(
            ops.filter((o) => o.locationType === 'Urban'),
          );
          this.areaOfOperationsRural.set(
            ops.filter((o) => o.locationType === 'Rural'),
          );
          this.areaOfOperationsLoading.set(false);
        },
        error: () => {
          this.areaOfOperationsError.set('Failed to load area of operations.');
          this.areaOfOperationsLoading.set(false);
        },
      });
  }

  private loadApplicableActs(): void {
    this.applicableActsLoading.set(true);
    this.applicableActService
      .getAll()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (acts) => {
          this.applicableActs.set(acts);
          this.applicableActsLoading.set(false);
        },
        error: () => {
          this.applicableActsError.set('Failed to load acts.');
          this.applicableActsLoading.set(false);
        },
      });
  }

  private loadAuditCategories(): void {
    this.auditCategoriesLoading.set(true);
    this.auditTypeMasterService
      .getAuditTypes()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (data) => {
          this.auditCategories.set(data);
          this.auditCategoriesError.set('');
          this.auditCategoriesLoading.set(false);
        },
        error: () => {
          this.auditCategoriesError.set('Failed to load audit categories.');
          this.auditCategoriesLoading.set(false);
        },
      });
  }

  private async loadDraft(applicationId: string): Promise<void> {
    this.draftLoading.set(true);
    try {
      const draft = await firstValueFrom(
        this.registrationService.getApplicationById(applicationId),
      );
      // Patch Step 1 form
      if (draft.commonFields) {
        const cf = draft.commonFields;
        // The properties here match ApplicationCommonFieldsDto from the backend exactly.
        this.commonFieldsForm.patchValue({
          cooperativeSocietyName: cf.cooperativeSocietyName ?? '',
          localLangaugeSocietyName: cf.localLangaugeSocietyName ?? '',
          registrationAuthoritieId: cf.registrationAuthoritieId
            ? String(cf.registrationAuthoritieId)
            : '',
          referenceYear: cf.referenceYear ? String(cf.referenceYear) : '',
          dateRegistration: cf.dateRegistration ?? '',
          registrationNumber: cf.registrationNumber ?? '',
          cooperativeSocietyTypeId: cf.cooperativeSocietyTypeId
            ? String(cf.cooperativeSocietyTypeId)
            : '',
          areaOfOperationId: cf.areaOfOperationId
            ? String(cf.areaOfOperationId)
            : '',
          waterBodyTypeId: cf.waterBodyTypeId ? String(cf.waterBodyTypeId) : '',
          sectorOfOperationType: cf.sectorOfOperationType
            ? String(cf.sectorOfOperationType)
            : '',
          sectorOfOperation: cf.sectorOfOperation
            ? String(cf.sectorOfOperation)
            : '',
          functionalStatus: cf.functionalStatus
            ? String(cf.functionalStatus)
            : '',
          locationOfHeadQuarter: cf.locationOfHeadQuarter
            ? String(cf.locationOfHeadQuarter)
            : '',
          stateCode: cf.stateCode ? String(cf.stateCode) : '',
          districtCode: cf.districtCode ? String(cf.districtCode) : '',
          blockCode: cf.blockCode ? String(cf.blockCode) : '',
          gramPanchayatCode: cf.gramPanchayatCode
            ? String(cf.gramPanchayatCode)
            : '',
          isCoastal: cf.isCoastal ? String(cf.isCoastal) : '',
          villageCode: cf.villageCode ? String(cf.villageCode) : '',
          urbanLocalBodyTypeCode: cf.urbanLocalBodyTypeCode
            ? String(cf.urbanLocalBodyTypeCode)
            : '',
          urbanLocalBodyCode: cf.urbanLocalBodyCode
            ? String(cf.urbanLocalBodyCode)
            : '',
          localityWardCode: cf.localityWardCode
            ? String(cf.localityWardCode)
            : '',
          pincode: cf.pincode ? String(cf.pincode) : '',
          fullAddress: cf.fullAddress ?? '',
          contactPerson: cf.contactPerson ?? '',
          designation: cf.designation ? String(cf.designation) : '',
          mobile: cf.mobile ?? '',
          landline: cf.landline ?? '',
          email: cf.email ?? '',
          membersOfSociety: cf.membersOfSociety
            ? String(cf.membersOfSociety)
            : '',
          financialAudit: cf.financialAudit ? String(cf.financialAudit) : '',
          auditCompleteYear: cf.auditCompleteYear
            ? String(cf.auditCompleteYear)
            : '',
          categoryAudit: cf.categoryAudit ? String(cf.categoryAudit) : '',
          isProfitMaking: cf.isProfitMaking ? String(cf.isProfitMaking) : '',
          annualTurnover: cf.annualTurnover ? String(cf.annualTurnover) : '',
          annualLoss: cf.annualLoss ? String(cf.annualLoss) : '',
          isDividendPaid: cf.isDividendPaid ? String(cf.isDividendPaid) : '',
          dividendRate: cf.dividendRate ? String(cf.dividendRate) : '',
          operationAreaLocation: cf.operationAreaLocation
            ? String(cf.operationAreaLocation)
            : '',
          bankType: cf.bankType ?? '',
          cooperativeSocietyBankId: cf.cooperativeSocietyBankId ?? '',
          otherBank: cf.otherBank ?? '',
          cooperativeId: cf.cooperativeId ?? '',
          pacsId: cf.pacsId ?? '',
          panNo: cf.panNo ?? '',
          gstNo: cf.gstNo ?? '',
          howManyBranches: cf.howManyBranches ? String(cf.howManyBranches) : '',
          fullTimeSecretary: cf.fullTimeSecretary ?? '',
          mobileNumberOfSecretary: cf.mobileNumberOfSecretary ?? '',
          alternateContactNoForPacs: cf.alternateContactNoForPacs ?? '',
        });
      }
      // Patch Step 2 form data
      if (draft.societyFormData) {
        try {
          const parsed = JSON.parse(draft.societyFormData.formData);
          this.societyFormData.set(parsed);
        } catch {
          /* ignore */
        }
      }
      // Patch members
      if (draft.members?.length) {
        this.members.set(
          draft.members.map((m) => ({
            id: m.memberId,
            name: m.fullName,
            aadhaar: m.aadhaar,
            address: m.fullAddress ?? '',
            shareCapital: m.shareCapital,
            designationId: m.designationId,
            designation: m.designationName,
            fathersName: m.fathersName,
            age: m.age,
            occupation: m.occupation,
            gender: m.gender,
          })),
        );
      }
      // Payment state
      if (draft.paymentSummary) {
        this.processingFeePaid.set(draft.paymentSummary.processingFeePaid);
        this.processingFeeTxId.set(
          draft.paymentSummary.processingFeeTransactionId ?? null,
        );
        this.registrationFeePaid.set(draft.paymentSummary.registrationFeePaid);
        this.registrationFeeUnlocked.set(
          draft.paymentSummary.registrationFeeUnlocked,
        );
        this.registrationFeeAmount.set(
          draft.paymentSummary.registrationFeeAmount,
        );
      }
    } catch {
      this.draftLoadError.set(
        'Failed to load draft application. Please try again.',
      );
    } finally {
      this.draftLoading.set(false);
    }
  }

  // ── Navigation ────────────────────────────────────────────────────────────

  async handleNextStep(): Promise<void> {
    const step = this.currentStep();
    this.clearMessages();

    switch (step) {
      case 'common-fields':
        await this.saveCommonFields();
        break;
      case 'society-form':
        await this.saveSocietyFormData();
        break;
      case 'members':
        await this.saveMembers();
        break;
      case 'documents':
        await this.saveDocuments();
        break;
      case 'fees':
        this.goToStep('review');
        break;
      case 'review':
        this.goToStep('submit');
        break;
      case 'submit':
        await this.submitApplication();
        break;
    }
  }

  goToPrevStep(): void {
    if (this.currentStepIndex() > 0) {
      this.currentStepIndex.set(this.currentStepIndex() - 1);
      this.clearMessages();
    }
  }

  jumpToStep(index: number): void {
    // Allow jumping back only
    if (index < this.currentStepIndex()) {
      this.currentStepIndex.set(index);
      this.clearMessages();
    }
  }

  private goToStep(key: StepKey): void {
    const idx = this.steps.findIndex((s) => s.key === key);
    if (idx >= 0) this.currentStepIndex.set(idx);
  }

  // ── Step 1: Save Common Details ────────────────────────────────────────────

  private async saveCommonFields(): Promise<void> {
    if (this.commonFieldsForm.invalid) {
      this.commonFieldsForm.markAllAsTouched();
      this.errorMessage.set('Please fill in all required fields.');
      return;
    }
    const user = this.authService.currentUser;
    if (!user) return;

    const f = this.commonFieldsForm.value;
    const payload: ApplicationCommonFieldsRequest = {
      applicationId: this.applicationId() ?? null,
      applicantUserId: user.id,
      updatedByUserId: user.id,
      cooperativeSocietyName: f.cooperativeSocietyName || null,
      localLangaugeSocietyName: f.localLangaugeSocietyName || null,
      registrationAuthoritieId: f.registrationAuthoritieId
        ? Number(f.registrationAuthoritieId)
        : null,
      referenceYear: f.referenceYear ? Number(f.referenceYear) : null,
      dateRegistration: f.dateRegistration || null,
      registrationNumber: f.registrationNumber || null,
      cooperativeSocietyTypeId: f.cooperativeSocietyTypeId
        ? Number(f.cooperativeSocietyTypeId)
        : null,
      areaOfOperationId: f.areaOfOperationId
        ? Number(f.areaOfOperationId)
        : null,
      waterBodyTypeId: f.waterBodyTypeId ? Number(f.waterBodyTypeId) : null,
      sectorOfOperationType: f.sectorOfOperationType
        ? Number(f.sectorOfOperationType)
        : null,
      sectorOfOperation: f.sectorOfOperation
        ? Number(f.sectorOfOperation)
        : null,
      functionalStatus: f.functionalStatus ? Number(f.functionalStatus) : null,
      locationOfHeadQuarter: f.locationOfHeadQuarter
        ? Number(f.locationOfHeadQuarter)
        : null,
      stateCode: f.stateCode ? Number(f.stateCode) : null,
      districtCode: f.districtCode ? Number(f.districtCode) : null,
      blockCode: f.blockCode ? Number(f.blockCode) : null,
      gramPanchayatCode: f.gramPanchayatCode
        ? Number(f.gramPanchayatCode)
        : null,
      isCoastal: f.isCoastal ? Number(f.isCoastal) : null,
      villageCode: f.villageCode ? Number(f.villageCode) : null,
      urbanLocalBodyTypeCode: f.urbanLocalBodyTypeCode
        ? Number(f.urbanLocalBodyTypeCode)
        : null,
      urbanLocalBodyCode: f.urbanLocalBodyCode
        ? Number(f.urbanLocalBodyCode)
        : null,
      localityWardCode: f.localityWardCode ? Number(f.localityWardCode) : null,
      pincode: f.pincode ? Number(f.pincode) : null,
      fullAddress: f.fullAddress || null,
      contactPerson: f.contactPerson || null,
      designation: f.designation ? Number(f.designation) : null,
      mobile: f.mobile || null,
      landline: f.landline || null,
      email: f.email || null,
      membersOfSociety: f.membersOfSociety ? Number(f.membersOfSociety) : null,
      financialAudit: f.financialAudit ? Number(f.financialAudit) : null,
      auditCompleteYear: f.auditCompleteYear
        ? Number(f.auditCompleteYear)
        : null,
      categoryAudit: f.categoryAudit ? Number(f.categoryAudit) : null,
      isProfitMaking: f.isProfitMaking ? Number(f.isProfitMaking) : null,
      annualTurnover: f.annualTurnover ? Number(f.annualTurnover) : null,
      annualLoss: f.annualLoss ? Number(f.annualLoss) : null,
      isDividendPaid: f.isDividendPaid ? Number(f.isDividendPaid) : null,
      dividendRate: f.dividendRate ? Number(f.dividendRate) : null,
      operationAreaLocation: f.operationAreaLocation
        ? Number(f.operationAreaLocation)
        : null,
      bankType: f.bankType || null,
      cooperativeSocietyBankId: f.cooperativeSocietyBankId || null,
      otherBank: f.otherBank || null,
      cooperativeId: f.cooperativeId || null,
      pacsId: f.pacsId || null,
      panNo: f.panNo || null,
      gstNo: f.gstNo || null,
      howManyBranches: f.howManyBranches ? Number(f.howManyBranches) : null,
      fullTimeSecretary: f.fullTimeSecretary || null,
      mobileNumberOfSecretary: f.mobileNumberOfSecretary || null,
      alternateContactNoForPacs: f.alternateContactNoForPacs || null,
      isAffiliatedUnion: f.isAffiliatedUnion
        ? Number(f.isAffiliatedUnion)
        : null,
      affiliatedUnionLevel: f.affiliatedUnionLevel || null,
      affiliatedUnionName: f.affiliatedUnionName || null,
      memberMaleGeneral: f.memberMaleGeneral ? Number(f.memberMaleGeneral) : 0,
      memberMaleSc: f.memberMaleSc ? Number(f.memberMaleSc) : 0,
      memberMaleSt: f.memberMaleSt ? Number(f.memberMaleSt) : 0,
      memberMaleObc: f.memberMaleObc ? Number(f.memberMaleObc) : 0,
      memberFemaleGeneral: f.memberFemaleGeneral
        ? Number(f.memberFemaleGeneral)
        : 0,
      memberFemaleSc: f.memberFemaleSc ? Number(f.memberFemaleSc) : 0,
      memberFemaleSt: f.memberFemaleSt ? Number(f.memberFemaleSt) : 0,
      memberFemaleObc: f.memberFemaleObc ? Number(f.memberFemaleObc) : 0,
      memberTransGeneral: f.memberTransGeneral
        ? Number(f.memberTransGeneral)
        : 0,
      memberTransSc: f.memberTransSc ? Number(f.memberTransSc) : 0,
      memberTransSt: f.memberTransSt ? Number(f.memberTransSt) : 0,
      memberTransObc: f.memberTransObc ? Number(f.memberTransObc) : 0,
    };

    try {
      const result = await firstValueFrom(
        this.registrationService.saveCommonFields(payload),
      );
      if (result.applicationId) {
        this.applicationId.set(result.applicationId);
      }
      this.statusMessage.set('Step 1 saved successfully.');
      this.goToStep('society-form');
    } catch (err: unknown) {
      this.errorMessage.set('Failed to save common Details. Please try again.');
    }
  }

  // ── Step 2: Save Society Form Data ────────────────────────────────────────

  private async saveSocietyFormData(): Promise<void> {
    const appId = this.applicationId();
    if (!appId) {
      this.errorMessage.set(
        'Application ID missing. Please complete Step 1 first.',
      );
      return;
    }

    const user = this.authService.currentUser;
    if (!user) return;

    const sectorId = this.selectedSectorId();
    const payload: ApplicationSocietyFormDataRequest = {
      applicationId: appId,
      societyTypeId: sectorId ?? 0,
      societyTypeCode:
        Object.keys(NcdSectorCode).find(
          (k) => NcdSectorCode[k as keyof typeof NcdSectorCode] === sectorId,
        ) ?? 'UNKNOWN',
      formData: this.societyFormData() as Record<string, unknown>,
      updatedByUserId: user.id,
    };

    try {
      await firstValueFrom(
        this.registrationService.saveSocietyFormData(payload),
      );
      this.statusMessage.set('Step 2 saved successfully.');
      this.goToStep('members');
    } catch {
      this.errorMessage.set('Failed to save society form. Please try again.');
    }
  }

  // ── Step 3: Members ───────────────────────────────────────────────────────

  addMember(): void {
    if (this.newMemberForm.invalid) {
      this.newMemberForm.markAllAsTouched();
      return;
    }
    const f = this.newMemberForm.value;
    const designation = this.memberDesignations.find(
      (d) => d.id === Number(f.designationId),
    );
    const editId = this.editingMemberId();
    const member: RegistrationMemberInput = {
      id: editId ?? crypto.randomUUID(),
      name: f.name!,
      address: f.address,
      shareCapital: Number(f.shareCapital),
      designationId: Number(f.designationId),
      designation: designation?.label ?? '',
      fathersName: f.fathersName,
      age: Number(f.age),
      occupation: f.occupation,
      gender: f.gender,
      category: f.category ?? 'General',
      photoFile: f.photoFile,
      signatureFile: f.signatureFile,
    };

    if (editId) {
      // Replace the existing member in-place
      this.members.update((list) =>
        list.map((m) => (m.id === editId ? member : m)),
      );
      this.editingMemberId.set(null);
    } else {
      this.members.update((list) => [...list, member]);
    }

    this.newMemberForm.reset({
      designationId: String(this.memberDesignations[0].id),
      category: 'General',
    });

    // Reset the file inputs manually if needed by the DOM
    const photoInput = document.querySelector(
      'input[type="file"][accept="image/*"]:first-of-type',
    ) as HTMLInputElement;
    const signInput = document.querySelector(
      'input[type="file"][accept="image/*"]:last-of-type',
    ) as HTMLInputElement;
    if (photoInput) photoInput.value = '';
    if (signInput) signInput.value = '';
  }

  onFileChange(event: Event, controlName: 'photoFile' | 'signatureFile'): void {
    const input = event.target as HTMLInputElement;
    if (input.files && input.files.length > 0) {
      const file = input.files[0];
      this.newMemberForm.patchValue({ [controlName]: file });
      this.newMemberForm.get(controlName)?.markAsTouched();
    } else {
      this.newMemberForm.patchValue({ [controlName]: null });
    }
  }

  removeMember(id: string): void {
    this.members.update((list) => list.filter((m) => m.id !== id));
    if (this.editingMemberId() === id) this.cancelEdit();
  }

  // ── Edit / view helpers ───────────────────────────────────────────────────

  readonly editingMemberId = signal<string | null>(null);

  editMember(m: RegistrationMemberInput): void {
    this.editingMemberId.set(m.id);
    this.newMemberForm.patchValue({
      name: m.name ?? '',
      shareCapital: m.shareCapital?.toString() ?? '',
      address: m.address ?? '',
      designationId:
        m.designationId?.toString() ?? String(this.memberDesignations[0].id),
      fathersName: m.fathersName ?? '',
      age: m.age?.toString() ?? '',
      occupation: m.occupation ?? '',
      gender: m.gender ?? '',
      category: m.category ?? 'General',
      photoFile: m.photoFile ?? null,
      signatureFile: m.signatureFile ?? null,
    });
    // Scroll to form
    document
      .querySelector('[formGroupName]')
      ?.scrollIntoView({ behavior: 'smooth', block: 'start' });
  }

  cancelEdit(): void {
    this.editingMemberId.set(null);
    this.newMemberForm.reset({
      designationId: String(this.memberDesignations[0].id),
      category: 'General',
    });
  }

  viewFile(file: File, title: string): void {
    const url = URL.createObjectURL(file);
    const win = window.open('', '_blank');
    if (win) {
      win.document.title = title;
      if (file.type.startsWith('image/')) {
        win.document.body.style.cssText =
          'margin:0;background:#000;display:flex;align-items:center;justify-content:center;min-height:100vh;';
        const img = win.document.createElement('img');
        img.src = url;
        img.style.cssText =
          'max-width:100%;max-height:100vh;object-fit:contain;';
        img.onload = () => URL.revokeObjectURL(url);
        win.document.body.appendChild(img);
      } else {
        win.location.href = url;
        setTimeout(() => URL.revokeObjectURL(url), 500);
      }
    }
  }

  private async saveMembers(): Promise<void> {
    const appId = this.applicationId();
    if (!appId) {
      this.errorMessage.set('Application ID missing.');
      return;
    }
    if (this.members().length < this.minMembersRequired) {
      this.errorMessage.set(
        `Please add at least ${this.minMembersRequired} members.`,
      );
      return;
    }
    const user = this.authService.currentUser;
    if (!user) return;

    const payload: MembersUpsertRequest = {
      applicationId: appId,
      updatedByUserId: user.id,
      members: this.members().map<MemberDetailRequest>((m) => ({
        memberId: m.id,
        fullName: m.name,
        fullAddress: m.address,
        shareCapital: m.shareCapital,
        designationId: m.designationId!,
        fathersName: m.fathersName,
        age: m.age,
        occupation: m.occupation,
        gender: m.gender,
      })),
    };

    try {
      await firstValueFrom(this.registrationService.saveMembers(payload));
      this.statusMessage.set('Step 3 saved successfully.');
      this.goToStep('documents');
    } catch {
      this.errorMessage.set('Failed to save members. Please try again.');
    }
  }

  handleMemberCsvChange(event: Event): void {
    const input = event.target as HTMLInputElement;
    if (input.files?.length) {
      this.memberCsvFile.set(input.files[0]);
    }
  }

  clearMemberCsv(): void {
    this.memberCsvFile.set(null);
  }

  downloadSampleCsv(): void {
    const header =
      'Full Name,ShareCapital,Address,Designation,FathersName,Age,Occupation,Gender';
    const sample =
      'Rajinder Singh,1000,Village X Punjab,Promoter Member,Hardev Singh,35,Farmer,Male';
    const blob = new Blob([header + '\n' + sample], { type: 'text/csv' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = 'members_sample.csv';
    a.click();
    URL.revokeObjectURL(url);
  }

  // ── Step 4: Documents ─────────────────────────────────────────────────────

  handleDocumentChange(key: string, event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    const req = this.documentRequirements.find((r) => r.key === key);
    if (!file || !req) return;
    this.documents.update((docs) => ({
      ...docs,
      [key]: {
        key,
        name: file.name,
        type: file.type,
        status: 'Pending',
        file,
        sizeBytes: file.size,
        documentTypeId: req.documentTypeId,
      },
    }));
  }

  clearDocument(key: string): void {
    this.documents.update((docs) => ({ ...docs, [key]: null }));
  }

  private async saveDocuments(): Promise<void> {
    const appId = this.applicationId();
    if (!appId) {
      this.errorMessage.set('Application ID missing.');
      return;
    }
    const user = this.authService.currentUser;
    if (!user) return;

    // Upload new files
    let hasUploads = false;
    const updatedDocs = { ...this.documents() };

    for (const [key, doc] of Object.entries(updatedDocs)) {
      if (doc?.file) {
        hasUploads = true;
        const uploadResponse = await firstValueFrom(
          this.registrationService.uploadDocument(
            appId,
            user.id,
            doc.documentTypeId!,
            doc.file,
            doc.documentId,
          ),
        );
        updatedDocs[key] = {
          ...doc,
          documentId: uploadResponse.documentId,
          storagePath: uploadResponse.storagePath,
          name: uploadResponse.originalFileName,
          url: this.generateDownloadUrl(appId, uploadResponse.documentId),
          file: undefined,
          status: 'Uploaded',
        };
      }
    }

    if (hasUploads) {
      this.documents.set(updatedDocs);
    }

    this.statusMessage.set('Step 4 saved successfully.');
    this.goToStep('fees');
  }

  private generateDownloadUrl(
    applicationId: string,
    documentId: string,
  ): string {
    return `${this.apiBase}/registrations/${applicationId}/documents/${documentId}`;
  }

  // ── Step 5: Process Fee Payment ───────────────────────────────────────────

  async initiateProcessingFeePayment(): Promise<void> {
    const appId = this.applicationId();
    if (!appId) return;
    const user = this.authService.currentUser;
    if (!user) return;

    this.paymentProcessing.set(true);
    this.paymentError.set('');

    const payload: InitiatePaymentRequest = {
      applicationId: appId,
      paymentType: 'PROCESSING_FEE',
      initiatedByUserId: user.id,
      paymentMethod: 'ONLINE',
    };

    try {
      const result = await firstValueFrom(
        this.registrationService.initiateProcessingFee(payload),
      );
      // Simulate successful payment (integrate with actual gateway in prod)
      if (result.paymentId) {
        const confirmPayload: ConfirmPaymentRequest = {
          applicationId: appId,
          paymentType: 'PROCESSING_FEE',
          transactionId: result.paymentId,
          confirmedByUserId: user.id,
        };
        await firstValueFrom(
          this.registrationService.confirmPayment(confirmPayload),
        );
        this.processingFeePaid.set(true);
        this.processingFeeTxId.set(result.paymentId);
        this.paymentMessage.set(
          `₹${this.PROCESSING_FEE_AMOUNT} processing fee paid. Transaction ID: ${result.paymentId}`,
        );
      }
    } catch {
      // DEV BYPASS: gateway not integrated yet — simulate a successful payment
      const mockTxId = `DEV-PROC-${Date.now()}`;
      try {
        const confirmPayload: ConfirmPaymentRequest = {
          applicationId: appId,
          paymentType: 'PROCESSING_FEE',
          transactionId: mockTxId,
          confirmedByUserId: user.id,
        };
        await firstValueFrom(
          this.registrationService.confirmPayment(confirmPayload),
        );
      } catch {
        /* ignore confirm error in dev */
      }
      this.processingFeePaid.set(true);
      this.processingFeeTxId.set(mockTxId);
      this.paymentMessage.set(
        `₹${this.PROCESSING_FEE_AMOUNT} processing fee paid. Tx: ${mockTxId}`,
      );
    } finally {
      this.paymentProcessing.set(false);
    }
  }

  async initiateRegistrationFeePayment(): Promise<void> {
    const appId = this.applicationId();
    if (!appId) return;
    const user = this.authService.currentUser;
    if (!user) return;

    this.paymentProcessing.set(true);
    this.paymentError.set('');

    const payload: InitiatePaymentRequest = {
      applicationId: appId,
      paymentType: 'REGISTRATION_FEE',
      initiatedByUserId: user.id,
      paymentMethod: 'ONLINE',
    };

    try {
      const result = await firstValueFrom(
        this.registrationService.initiateRegistrationFee(payload),
      );
      if (result.paymentId) {
        const confirmPayload: ConfirmPaymentRequest = {
          applicationId: appId,
          paymentType: 'REGISTRATION_FEE',
          transactionId: result.paymentId,
          confirmedByUserId: user.id,
        };
        await firstValueFrom(
          this.registrationService.confirmPayment(confirmPayload),
        );
        this.registrationFeePaid.set(true);
        this.paymentMessage.set(
          `Registration fee paid. Transaction ID: ${result.paymentId}`,
        );
      }
    } catch {
      this.paymentError.set('Payment initiation failed. Please try again.');
    } finally {
      this.paymentProcessing.set(false);
    }
  }

  // ── Step 7: Submit ────────────────────────────────────────────────────────

  private async submitApplication(): Promise<void> {
    const appId = this.applicationId();
    if (!appId) {
      this.errorMessage.set('Application ID missing.');
      return;
    }
    if (!this.processingFeePaid()) {
      this.errorMessage.set(
        'Please complete the processing fee payment before submitting.',
      );
      return;
    }

    this.isSubmitting.set(true);
    const user = this.authService.currentUser;
    if (!user) return;

    const payload: ApplicationSubmissionRequest = {
      applicationId: appId,
      submittedByUserId: user.id,
    };

    try {
      const result = await firstValueFrom(
        this.registrationService.submitApplication(payload),
      );
      this.submittedApplicationNumber.set(result.applicationNumber);
      this.statusMessage.set(
        `Application ${result.applicationNumber} submitted successfully!`,
      );
      await this.router.navigate(['/dashboard']);
    } catch {
      this.errorMessage.set('Submission failed. Please try again.');
    } finally {
      this.isSubmitting.set(false);
    }
  }

  // ── Society Form Field Helpers ────────────────────────────────────────────

  /** Update a single key in the societyFormData JSON */
  updateSocietyField(key: string, value: any, type?: string): void {
    let parsedValue = value;
    if (type === 'number' || type === 'select' || type === 'boolean') {
      parsedValue = value === '' ? null : Number(value);
    }
    this.societyFormData.update((data) => ({ ...data, [key]: parsedValue }));
  }

  getSocietyFieldValue(key: string): unknown {
    return (this.societyFormData() as Record<string, unknown>)[key];
  }

  // ── Helpers ───────────────────────────────────────────────────────────────

  hasCommonFieldError(field: string): boolean {
    const ctrl = this.commonFieldsForm.get(field);
    return !!(ctrl?.invalid && (ctrl.dirty || ctrl.touched));
  }

  hasMemberError(field: string): boolean {
    const ctrl = this.newMemberForm.get(field);
    return !!(ctrl?.invalid && (ctrl.dirty || ctrl.touched));
  }

  trackMember(index: number, member: RegistrationMemberInput): string {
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

  private clearMessages(): void {
    this.statusMessage.set('');
    this.errorMessage.set('');
    this.paymentError.set('');
    this.paymentMessage.set('');
  }

  // Expose for template
  readonly ncdSectorLabelKeys = Object.entries(NCD_SECTOR_LABELS);
}
