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
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';
import { AuthService } from '../../core/services/auth.service';
import { environment } from '../../../environments/environment';
import { SocietyAmendmentService } from '../../core/services/society-amendment.service';
import {
  AmendmentDocument,
  SaveDraftAmendmentRequest,
} from '../../core/models/society-amendment.models';

type DocumentRequirement = {
  key: keyof Pick<
    SaveDraftAmendmentRequest,
    'resolutionPdf' | 'noticePdf' | 'amendmentPdf' | 'rule10Certificate'
  >;
  label: string;
  helper?: string;
  required?: boolean;
};

@Component({
  selector: 'app-society-amendment-form',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    RouterLink,
    PortalShellComponent,
  ],
  templateUrl: './society-amendment-form.component.html',
  styleUrl: './society-amendment-form.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SocietyAmendmentFormComponent implements OnInit {
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly amendmentService = inject(SocietyAmendmentService);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly apiBase = environment.rcsapiBaseUrl.replace(/\/$/, '');

  readonly amendmentForm = this.fb.group({
    existingClauseText: ['', [Validators.required]],
    proposedClauseText: ['', [Validators.required]],
    justificationText: ['', [Validators.required]],
    generalMeetingDate: ['', [Validators.required]],
  });

  readonly documentRequirements: DocumentRequirement[] = [
    { key: 'resolutionPdf', label: 'Resolution Copy *', required: true },
    { key: 'noticePdf', label: 'Notice Copy *', required: true },
    { key: 'amendmentPdf', label: 'Amendment Copy *', required: true },
    {
      key: 'rule10Certificate',
      label: 'Rule 10 Certificate *',
      required: true,
    },
  ];

  // Store file objects for upload
  readonly fileUploads = signal<Record<string, File | null>>({});
  // Store existing document metadata (if editing)
  readonly existingDocuments = signal<Record<string, AmendmentDocument | null>>(
    {},
  );

  readonly isSubmitting = signal(false);
  readonly errorMessage = signal('');
  readonly statusMessage = signal('');
  readonly amendmentId = signal<string | null>(null);

  readonly isReadOnly = signal(false);

  ngOnInit(): void {
    // Check for ID in route to load existing
    const id = this.route.snapshot.paramMap.get('amendmentId');
    if (id) {
      this.amendmentId.set(id);
      this.loadAmendment(id);
    }
  }

  private loadAmendment(id: string) {
    firstValueFrom(this.amendmentService.getById(id))
      .then((data) => {
        this.amendmentForm.patchValue({
          existingClauseText: data.existingClauseText,
          proposedClauseText: data.proposedClauseText,
          justificationText: data.justificationText,
          generalMeetingDate: data.generalMeetingDate
            ? data.generalMeetingDate.split('T')[0]
            : '',
        });

        // Check status for Read-Only mode
        const s = data.status?.toUpperCase() || '';
        const editable =
          s === 'DRAFT' || s === 'RETURNED' || s === 'AMEND_RETURNED_SOCIETY';
        if (!editable) {
          this.isReadOnly.set(true);
          this.amendmentForm.disable(); // Disable all form controls
        }

        // Load documents
        this.loadDocuments(id);
      })
      .catch((err) => {
        this.errorMessage.set('Failed to load amendment details.');
      });
  }

  private loadDocuments(id: string) {
    firstValueFrom(this.amendmentService.getDocuments(id)).then((docs) => {
      const map: Record<string, AmendmentDocument> = {};
      docs.forEach((d) => {
        let key = '';
        switch (d.documentType?.toUpperCase()) {
          case 'RESOLUTION':
            key = 'resolutionPdf';
            break;
          case 'NOTICE':
            key = 'noticePdf';
            break;
          case 'AMENDMENT':
            key = 'amendmentPdf';
            break;
          case 'RULE10_CERT':
            key = 'rule10Certificate';
            break;
          default:
            return;
        }
        if (key) {
          // We might want to construct a viewing URL if not provided.
          // However, the backend DTO says 'OriginalFileName', 'StoredFileName', etc.
          // If we have a download endpoint, we can construct the URL here.
          // Assuming download endpoint is like /api/society-amendments/documents/{id}/download or similar.
          // For now, let's just store the object.
          map[key] = d;
        }
      });
      this.existingDocuments.set(map);
    });
  }

  handleFileChange(key: string, event: Event): void {
    const target = event.target as HTMLInputElement;
    const file = target.files?.[0] ?? null;
    this.fileUploads.update((current) => ({ ...current, [key]: file }));
  }

  getUploadedFile(key: string): File | null {
    return this.fileUploads()[key] ?? null;
  }

  async submitApplication(): Promise<void> {
    this.errorMessage.set('');
    this.statusMessage.set('');

    if (this.amendmentForm.invalid) {
      this.errorMessage.set('Please fill in all required fields.');
      this.amendmentForm.markAllAsTouched();
      window.scrollTo({ top: 0, behavior: 'smooth' });
      return;
    }

    const missingDocs = this.documentRequirements.filter(
      (r) =>
        r.required &&
        !this.getUploadedFile(r.key) &&
        !this.hasExistingDoc(r.key),
    );
    if (missingDocs.length > 0) {
      this.errorMessage.set(
        `Please upload all required documents: ${missingDocs.map((d) => d.label).join(', ')}`,
      );
      window.scrollTo({ top: 0, behavior: 'smooth' });
      return;
    }

    await this.saveDraft('AMEND_SUBMIT');
  }

  async saveAsDraft(): Promise<void> {
    await this.saveDraft('SAVE');
  }

  hasExistingDoc(key: string): boolean {
    return !!this.existingDocuments()[key];
  }

  getExistingDocName(key: string): string {
    return this.existingDocuments()[key]?.originalFileName || 'Existing File';
  }

  getDocUrl(key: string): string {
    const doc = this.existingDocuments()[key];
    if (!doc) return '#';
    return this.amendmentService.getDocumentUrl(
      doc.amendmentId,
      doc.documentType,
    );
  }

  async saveDraft(actionCode: string = 'SAVE'): Promise<void> {
    this.isSubmitting.set(true);
    this.errorMessage.set('');

    const formVal = this.amendmentForm.getRawValue();
    const payload: SaveDraftAmendmentRequest = {
      amendmentId: this.amendmentId() ?? undefined,
      actionCode: actionCode, // SAVE or AMEND_SUBMIT
      existingClauseText: formVal.existingClauseText,
      proposedClauseText: formVal.proposedClauseText,
      justificationText: formVal.justificationText,
      generalMeetingDate: formVal.generalMeetingDate,
      resolutionPdf: this.getUploadedFile('resolutionPdf') ?? undefined,
      noticePdf: this.getUploadedFile('noticePdf') ?? undefined,
      amendmentPdf: this.getUploadedFile('amendmentPdf') ?? undefined,
      rule10Certificate: this.getUploadedFile('rule10Certificate') ?? undefined,
    };

    try {
      const res = await firstValueFrom(
        this.amendmentService.saveAndExecute(payload),
      );
      if (res.amendmentId) {
        this.amendmentId.set(res.amendmentId);
      }
      if (actionCode === 'AMEND_SUBMIT') {
        this.statusMessage.set('Application Submitted Successfully!');
        // Redirect or show success
      }
    } catch (err: any) {
      console.error(err);
      this.errorMessage.set(
        'Failed to save. ' + (err.error?.message || err.message),
      );
      if (actionCode === 'AMEND_SUBMIT') {
        // Stay on submit step
      } else {
        // block progress?
        throw err;
      }
    } finally {
      this.isSubmitting.set(false);
    }
  }

  // Helpers for template
  hasError(controlName: string): boolean {
    const ctrl = this.amendmentForm.get(controlName);
    return !!(ctrl && ctrl.invalid && (ctrl.touched || ctrl.dirty));
  }
}
