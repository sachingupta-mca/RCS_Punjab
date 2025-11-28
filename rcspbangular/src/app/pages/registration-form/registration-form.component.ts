import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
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
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ApplicationRegistrationService } from '../../core/services/application-registration.service';
import {
  RegistrationApplicationDraft,
  RegistrationDocumentInput,
  RegistrationMemberInput,
} from '../../core/models/application-registration.models';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';

type DocumentRequirement = {
  key: string;
  label: string;
  helper?: string;
  required?: boolean;
};

type SectorOption = {
  id: string;
  name: string;
  description: string;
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
export class RegistrationFormComponent {
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly destroyRef = inject(DestroyRef);
  private readonly registrationService = inject(ApplicationRegistrationService);

  readonly minMembersRequired = 21;
  readonly sectors: SectorOption[] = [
    {
      id: 'sec_agri',
      name: 'Agriculture',
      description: 'Farming, cultivation, and allied co-ops.',
    },
    {
      id: 'sec_housing',
      name: 'Housing',
      description: 'Residential and township societies.',
    },
    {
      id: 'sec_credit',
      name: 'Credit',
      description: 'Thrift and credit societies.',
    },
    {
      id: 'sec_producers',
      name: 'Producers',
      description: 'Producer co-ops such as handloom and dairy.',
    },
    {
      id: 'sec_other',
      name: 'Other',
      description: 'For all other society types.',
    },
  ];

  readonly documentRequirements: DocumentRequirement[] = [
    {
      key: 'proofOfAddress',
      label: 'Proof of Office Address *',
      required: true,
    },
    {
      key: 'bankCertificate',
      label: 'Bank Certificate (Share Capital) *',
      required: true,
    },
    { key: 'draftByeLaws', label: 'Draft Bye-Laws *', required: true },
    {
      key: 'noticeBoardPhoto',
      label: 'Photo of Notice Board *',
      required: true,
    },
    {
      key: 'memberListCSV',
      label: 'Member List with Signatures *',
      required: true,
    },
    {
      key: 'resolutionUpload',
      label: `Promoters' Meeting Resolution *`,
      required: true,
    },
  ];

  readonly societyForm = this.fb.group({
    proposedSocietyName: ['', [Validators.required, Validators.maxLength(256)]],
    sector: ['', [Validators.required]],
    district: ['', [Validators.required]],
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
    designation: ['Promoter Member', [Validators.required]],
    address: [''],
  });

  readonly members = signal<RegistrationMemberInput[]>([]);
  readonly documents = signal<Record<string, RegistrationDocumentInput | null>>(
    this.createEmptyDocumentMap()
  );
  readonly statusMessage = signal('');
  readonly errorMessage = signal('');
  readonly isSubmitting = signal(false);

  readonly totalShareCapital = computed(() =>
    this.members().reduce((sum, member) => sum + (member.shareCapital || 0), 0)
  );

  readonly documentStates = computed(() =>
    this.documentRequirements.map((req) => ({
      ...req,
      value: this.documents()[req.key],
    }))
  );

  addMember(): void {
    this.errorMessage.set('');
    if (this.newMemberForm.invalid) {
      this.newMemberForm.markAllAsTouched();
      this.errorMessage.set(
        'Please fill all required member fields before adding.'
      );
      return;
    }
    const value = this.newMemberForm.getRawValue();
    const member: RegistrationMemberInput = {
      id: `mem-${Date.now()}-${Math.random().toString(36).slice(2, 7)}`,
      name: value.name.trim(),
      aadhaar: value.aadhaar.trim(),
      address: value.address?.trim(),
      designation: value.designation?.trim() || 'Promoter Member',
      shareCapital: Number(value.shareCapital),
    };

    this.members.update((current) => [...current, member]);
    this.newMemberForm.reset({
      name: '',
      aadhaar: '',
      shareCapital: '',
      designation: 'Promoter Member',
      address: '',
    });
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
          }
        : null,
    }));
  }

  clearDocument(key: string): void {
    this.documents.update((current) => ({ ...current, [key]: null }));
  }

  submitApplication(): void {
    this.statusMessage.set('');
    this.errorMessage.set('');

    if (this.societyForm.invalid) {
      this.societyForm.markAllAsTouched();
      this.errorMessage.set(
        'Please fill in the highlighted fields to continue.'
      );
      return;
    }

    if (!this.members().length) {
      this.errorMessage.set(
        'Add at least one promoter member before submitting.'
      );
      return;
    }

    this.isSubmitting.set(true);
    const formValue = this.societyForm.getRawValue();
    const payload: RegistrationApplicationDraft = {
      proposedSocietyName: formValue.proposedSocietyName.trim(),
      sector: formValue.sector,
      district: formValue.district.trim(),
      areaOfOperations: formValue.areaOfOperations
        .split(',')
        .map((entry) => entry.trim())
        .filter(Boolean),
      officeAddress: formValue.officeAddress.trim(),
      pinCode: formValue.pinCode.trim(),
      contactEmail: formValue.contactEmail.trim(),
      contactMobile: formValue.contactMobile.trim(),
      primaryContactPerson: formValue.primaryContactPerson.trim(),
      members: this.members(),
      documents: this.documents(),
    };

    this.registrationService
      .createDraftApplication(payload)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (summary) => {
          this.isSubmitting.set(false);
          this.statusMessage.set(
            `Application draft ${summary.applicationNumber} saved successfully. You can continue from the dashboard under Drafts.`
          );
          this.resetForms();
        },
        error: (error) => {
          this.isSubmitting.set(false);
          this.errorMessage.set(
            error?.error ??
              'Unable to submit the application right now. Please try again.'
          );
        },
      });
  }

  resetForms(): void {
    this.societyForm.reset({
      proposedSocietyName: '',
      sector: '',
      district: '',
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
      designation: 'Promoter Member',
      address: '',
    });
    this.members.set([]);
    this.documents.set(this.createEmptyDocumentMap());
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
}
