import {
  ChangeDetectionStrategy,
  ChangeDetectorRef,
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
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';
import {
  LocationHierarchy,
  DistrictOption,
  BlockOption,
} from '../../core/models/location.models';
import { LocationAdminService } from '../../core/services/location-admin.service';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';

interface BlockContext {
  districtId: string;
  blockId: string;
}

@Component({
  selector: 'app-location-management',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, PortalShellComponent],
  templateUrl: './location-management.component.html',
  styleUrl: './location-management.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LocationManagementComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly locationAdminService = inject(LocationAdminService);
  private readonly cdr = inject(ChangeDetectorRef);

  readonly hierarchy = signal<LocationHierarchy | null>(null);
  readonly hierarchyLoading = signal(true);
  readonly hierarchyError = signal('');
  readonly refreshingHierarchy = signal(false);
  readonly refreshErrorMessage = signal('');

  readonly districts = computed(() => this.hierarchy()?.districts ?? []);
  readonly totalBlockCount = computed(() =>
    this.districts().reduce(
      (total, district) => total + (district.blocks?.length ?? 0),
      0,
    ),
  );

  // The selected districtId is read directly from the blockForm reactive control
  readonly blockDistrictSelection = signal<string | null>(null);

  readonly blocksForSelection = computed(() => {
    const districtId = this.blockDistrictSelection();
    if (!districtId) return [];
    return (
      this.districts().find((district) => district.id === districtId)?.blocks ??
      []
    );
  });

  readonly districtForm = this.fb.group({
    districtCode: [
      null as number | null,
      [Validators.required, Validators.min(1)],
    ],
    districtName: ['', [Validators.required, Validators.maxLength(150)]],
    isActive: [true],
  });

  readonly blockForm = this.fb.group({
    districtId: ['', [Validators.required]],
    blockCode: [
      null as number | null,
      [Validators.required, Validators.min(1)],
    ],
    blockName: ['', [Validators.required, Validators.maxLength(150)]],
    isActive: [true],
  });

  readonly editingDistrictId = signal<string | null>(null);
  readonly editingBlock = signal<BlockContext | null>(null);

  readonly districtSaving = signal(false);
  readonly districtStatusMessage = signal('');
  readonly districtErrorMessage = signal('');
  readonly blockSaving = signal(false);
  readonly blockStatusMessage = signal('');
  readonly blockErrorMessage = signal('');

  readonly deletingDistrictId = signal<string | null>(null);
  readonly deletingBlockKey = signal<string | null>(null);

  readonly isBlockEditing = computed(() => this.editingBlock() !== null);

  constructor() {
    // React to districtId form control changes → update blockDistrictSelection signal
    this.blockForm.controls.districtId.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((id) => {
        this.blockDistrictSelection.set(id || null);
        this.cdr.markForCheck();
      });
  }

  ngOnInit(): void {
    this.loadHierarchy();
  }

  loadHierarchy(options?: { silent?: boolean }): void {
    const silent = options?.silent ?? false;
    if (!silent) {
      this.hierarchyLoading.set(true);
      this.hierarchyError.set('');
    } else {
      this.refreshingHierarchy.set(true);
      this.refreshErrorMessage.set('');
    }

    this.locationAdminService
      .getHierarchy()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (hierarchy) => {
          this.hierarchy.set(hierarchy);
          this.hierarchyLoading.set(false);
          this.refreshingHierarchy.set(false);
          this.refreshErrorMessage.set('');
          this.syncSelections(hierarchy);
        },
        error: (error) => {
          const message =
            error?.error?.message ??
            error?.error ??
            'Unable to load location hierarchy right now.';
          if (!silent) {
            this.hierarchyLoading.set(false);
            this.hierarchyError.set(
              typeof message === 'string'
                ? message
                : 'Unable to load location hierarchy right now.',
            );
          } else {
            this.refreshingHierarchy.set(false);
            this.refreshErrorMessage.set(
              typeof message === 'string'
                ? message
                : 'Refresh failed. Please try again.',
            );
          }
        },
      });
  }

  submitDistrictForm(): void {
    this.districtStatusMessage.set('');
    this.districtErrorMessage.set('');
    if (this.districtForm.invalid) {
      this.districtForm.markAllAsTouched();
      return;
    }

    const districtValue = this.districtForm.getRawValue();
    const payload = {
      districtCode: Number(districtValue.districtCode),
      districtName: districtValue.districtName.trim(),
      isActive: !!districtValue.isActive,
    };
    const editingId = this.editingDistrictId();
    const stateId = this.hierarchy()?.stateId;
    if (!editingId && !stateId) {
      this.districtErrorMessage.set(
        'State context is unavailable. Refresh and try again.',
      );
      return;
    }
    this.districtSaving.set(true);
    const request$ = editingId
      ? this.locationAdminService.updateDistrict(editingId, payload)
      : this.locationAdminService.createDistrict(stateId!, payload);

    request$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.districtSaving.set(false);
        this.districtStatusMessage.set(
          editingId
            ? 'District updated successfully.'
            : 'District created successfully.',
        );
        this.editingDistrictId.set(null);
        this.resetDistrictForm();
        this.loadHierarchy({ silent: true });
      },
      error: (error) => {
        this.districtSaving.set(false);
        const message =
          error?.error?.message ??
          error?.error ??
          'Unable to save district right now.';
        this.districtErrorMessage.set(
          typeof message === 'string'
            ? message
            : 'Unable to save district right now.',
        );
      },
    });
  }

  editDistrict(district: DistrictOption): void {
    this.editingDistrictId.set(district.id);
    this.districtForm.reset({
      districtCode: district.districtCode ?? null,
      districtName: district.name,
      isActive: district.isActive ?? true,
    });
    this.districtStatusMessage.set('');
    this.districtErrorMessage.set('');
  }

  cancelDistrictEditing(): void {
    this.editingDistrictId.set(null);
    this.resetDistrictForm();
  }

  deleteDistrict(district: DistrictOption): void {
    if (this.deletingDistrictId()) {
      return;
    }
    const confirmed = confirm(
      `Delete the district "${district.name}"? This will remove its blocks and circles.`,
    );
    if (!confirmed) {
      return;
    }
    this.deletingDistrictId.set(district.id);
    this.locationAdminService
      .deleteDistrict(district.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.deletingDistrictId.set(null);
          this.loadHierarchy({ silent: true });
        },
        error: () => {
          this.deletingDistrictId.set(null);
        },
      });
  }

  submitBlockForm(): void {
    this.blockStatusMessage.set('');
    this.blockErrorMessage.set('');
    if (this.blockForm.invalid) {
      this.blockForm.markAllAsTouched();
      return;
    }
    const formValue = this.blockForm.getRawValue();
    const payload = {
      blockCode: Number(formValue.blockCode),
      blockName: formValue.blockName.trim(),
      isActive: !!formValue.isActive,
    };
    const editingContext = this.editingBlock();
    const districtId = editingContext?.districtId ?? formValue.districtId;
    if (!districtId) {
      this.blockForm.controls.districtId.markAsTouched();
      return;
    }
    this.blockSaving.set(true);
    const request$ = editingContext
      ? this.locationAdminService.updateBlock(editingContext.blockId, payload)
      : this.locationAdminService.createBlock(districtId, payload);
    request$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.blockSaving.set(false);
        this.blockStatusMessage.set(
          editingContext
            ? 'Block updated successfully.'
            : 'Block created successfully.',
        );
        if (editingContext) {
          this.editingBlock.set(null);
          this.blockForm.controls.districtId.enable();
        }
        this.resetBlockForm();
        this.loadHierarchy({ silent: true });
      },
      error: (error) => {
        this.blockSaving.set(false);
        const message =
          error?.error?.message ??
          error?.error ??
          'Unable to save block right now.';
        this.blockErrorMessage.set(
          typeof message === 'string'
            ? message
            : 'Unable to save block right now.',
        );
      },
    });
  }

  editBlock(districtId: string, block: BlockOption): void {
    this.editingBlock.set({ districtId, blockId: block.id });
    this.blockForm.reset({
      districtId,
      blockCode: block.blockCode ?? null,
      blockName: block.name,
      isActive: block.isActive ?? true,
    });
    this.blockForm.controls.districtId.disable();
    this.blockStatusMessage.set('');
    this.blockErrorMessage.set('');
  }

  cancelBlockEditing(): void {
    this.editingBlock.set(null);
    this.blockForm.controls.districtId.enable();
    this.resetBlockForm();
  }

  deleteBlock(districtId: string, block: BlockOption): void {
    if (this.deletingBlockKey()) {
      return;
    }
    const confirmed = confirm(
      `Delete the block "${block.name}" from its district?`,
    );
    if (!confirmed) {
      return;
    }
    const key = this.buildBlockKey(districtId, block.id);
    this.deletingBlockKey.set(key);
    this.locationAdminService
      .deleteBlock(block.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.deletingBlockKey.set(null);
          this.loadHierarchy({ silent: true });
        },
        error: () => {
          this.deletingBlockKey.set(null);
        },
      });
  }

  /** Called only from the top standalone filter dropdown (not the form's districtId) */
  handleFilterDistrictChange(districtId: string): void {
    // Patch the form's districtId — valueChanges will fire and update blockDistrictSelection
    if (!this.editingBlock()) {
      this.blockForm.patchValue({ districtId: districtId || '' });
    } else {
      // In edit mode the form is locked; update signal directly
      this.blockDistrictSelection.set(districtId || null);
      this.cdr.markForCheck();
    }
  }

  getDistrictName(districtId: string | null): string {
    if (!districtId) {
      return '';
    }
    return (
      this.districts().find((district) => district.id === districtId)?.name ??
      ''
    );
  }

  getBlockName(districtId: string | null, blockId: string | null): string {
    if (!districtId || !blockId) {
      return '';
    }
    const district = this.districts().find((entry) => entry.id === districtId);
    return district?.blocks?.find((entry) => entry.id === blockId)?.name ?? '';
  }

  private syncSelections(hierarchy: LocationHierarchy): void {
    const districts = hierarchy.districts ?? [];
    const firstDistrictId = districts[0]?.id ?? null;
    const current = this.blockDistrictSelection();
    const selectionStillValid = districts.some((d) => d.id === current);
    const nextId = selectionStillValid ? current : firstDistrictId;

    // Patch the form — this triggers valueChanges → updates blockDistrictSelection
    if (!this.editingBlock() && nextId) {
      this.blockForm.patchValue({ districtId: nextId });
    } else if (!nextId) {
      this.blockDistrictSelection.set(null);
      this.cdr.markForCheck();
    }
  }

  private resetDistrictForm(): void {
    this.districtForm.reset({
      districtCode: null,
      districtName: '',
      isActive: true,
    });
  }

  private resetBlockForm(): void {
    this.blockForm.reset({
      districtId: this.blockDistrictSelection() ?? '',
      blockCode: null,
      blockName: '',
      isActive: true,
    });
  }

  buildBlockKey(districtId: string, blockId: string): string {
    return `${districtId}::${blockId}`;
  }
}
