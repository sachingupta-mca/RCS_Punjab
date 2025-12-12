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
import {
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';
import {
  CircleOption,
  DistrictOption,
  LocationHierarchy,
  TehsilOption,
} from '../../core/models/location.models';
import { LocationAdminService } from '../../core/services/location-admin.service';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';

interface TehsilContext {
  districtId: string;
  tehsilId: string;
}

interface CircleContext extends TehsilContext {
  circleId: string;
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

  readonly hierarchy = signal<LocationHierarchy | null>(null);
  readonly hierarchyLoading = signal(true);
  readonly hierarchyError = signal('');
  readonly refreshingHierarchy = signal(false);
  readonly refreshErrorMessage = signal('');

  readonly districts = computed(() => this.hierarchy()?.districts ?? []);
  readonly totalTehsilCount = computed(() =>
    this.districts().reduce(
      (total, district) => total + (district.tehsils?.length ?? 0),
      0
    )
  );
  readonly totalCircleCount = computed(() =>
    this.districts().reduce(
      (total, district) => total + this.getCircleCount(district),
      0
    )
  );
  readonly tehsilDistrictSelection = signal<string | null>(null);
  readonly circleDistrictSelection = signal<string | null>(null);
  readonly circleTehsilSelection = signal<string | null>(null);

  readonly tehsilsForSelection = computed(() => {
    const districtId = this.tehsilDistrictSelection();
    return (
      this.districts().find((district) => district.id === districtId)
        ?.tehsils ?? []
    );
  });

  readonly circleTehsilOptions = computed(() => {
    const districtId = this.circleDistrictSelection();
    return (
      this.districts().find((district) => district.id === districtId)
        ?.tehsils ?? []
    );
  });

  readonly circlesForSelection = computed(() => {
    const districtId = this.circleDistrictSelection();
    const tehsilId = this.circleTehsilSelection();
    if (!districtId || !tehsilId) {
      return [];
    }
    const district = this.districts().find(
      (entry) => entry.id === districtId
    );
    const tehsil =
      district?.tehsils?.find((entry) => entry.id === tehsilId) ?? null;
    return tehsil?.circles ?? [];
  });

  readonly districtForm = this.fb.group({
    districtCode: [
      null as number | null,
      [Validators.required, Validators.min(1)],
    ],
    districtName: ['', [Validators.required, Validators.maxLength(150)]],
    isActive: [true],
  });
  readonly tehsilForm = this.fb.group({
    districtId: ['', [Validators.required]],
    tehsilCode: [
      null as number | null,
      [Validators.required, Validators.min(1)],
    ],
    tehsilName: ['', [Validators.required, Validators.maxLength(150)]],
    isActive: [true],
  });
  readonly circleForm = this.fb.group({
    districtId: ['', [Validators.required]],
    tehsilId: ['', [Validators.required]],
    circleCode: ['', [Validators.required, Validators.maxLength(50)]],
    circleName: ['', [Validators.required, Validators.maxLength(150)]],
    isActive: [true],
  });

  readonly editingDistrictId = signal<string | null>(null);
  readonly editingTehsil = signal<TehsilContext | null>(null);
  readonly editingCircle = signal<CircleContext | null>(null);

  readonly districtSaving = signal(false);
  readonly districtStatusMessage = signal('');
  readonly districtErrorMessage = signal('');
  readonly tehsilSaving = signal(false);
  readonly tehsilStatusMessage = signal('');
  readonly tehsilErrorMessage = signal('');
  readonly circleSaving = signal(false);
  readonly circleStatusMessage = signal('');
  readonly circleErrorMessage = signal('');

  readonly deletingDistrictId = signal<string | null>(null);
  readonly deletingTehsilKey = signal<string | null>(null);
  readonly deletingCircleKey = signal<string | null>(null);

  readonly isTehsilEditing = computed(() => this.editingTehsil() !== null);
  readonly isCircleEditing = computed(() => this.editingCircle() !== null);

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
                : 'Unable to load location hierarchy right now.'
            );
          } else {
            this.refreshingHierarchy.set(false);
            this.refreshErrorMessage.set(
              typeof message === 'string'
                ? message
                : 'Refresh failed. Please try again.'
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
        'State context is unavailable. Refresh and try again.'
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
            : 'District created successfully.'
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
            : 'Unable to save district right now.'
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
      `Delete the district "${district.name}"? This will remove its tehsils and circles.`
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

  submitTehsilForm(): void {
    this.tehsilStatusMessage.set('');
    this.tehsilErrorMessage.set('');
    if (this.tehsilForm.invalid) {
      this.tehsilForm.markAllAsTouched();
      return;
    }
    const formValue = this.tehsilForm.getRawValue();
    const payload = {
      tehsilCode: Number(formValue.tehsilCode),
      tehsilName: formValue.tehsilName.trim(),
      isActive: !!formValue.isActive,
    };
    const editingContext = this.editingTehsil();
    const districtId = editingContext?.districtId ?? formValue.districtId;
    if (!districtId) {
      this.tehsilForm.controls.districtId.markAsTouched();
      return;
    }
    this.tehsilSaving.set(true);
    const request$ = editingContext
      ? this.locationAdminService.updateTehsil(editingContext.tehsilId, payload)
      : this.locationAdminService.createTehsil(districtId, payload);
    request$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.tehsilSaving.set(false);
        this.tehsilStatusMessage.set(
          editingContext
            ? 'Tehsil updated successfully.'
            : 'Tehsil created successfully.'
        );
        if (editingContext) {
          this.editingTehsil.set(null);
          this.tehsilForm.controls.districtId.enable();
        }
        this.resetTehsilForm();
        this.loadHierarchy({ silent: true });
      },
      error: (error) => {
        this.tehsilSaving.set(false);
        const message =
          error?.error?.message ??
          error?.error ??
          'Unable to save tehsil right now.';
        this.tehsilErrorMessage.set(
          typeof message === 'string'
            ? message
            : 'Unable to save tehsil right now.'
        );
      },
    });
  }

  editTehsil(districtId: string, tehsil: TehsilOption): void {
    this.editingTehsil.set({ districtId, tehsilId: tehsil.id });
    this.tehsilDistrictSelection.set(districtId);
    this.tehsilForm.reset({
      districtId,
      tehsilCode: tehsil.tehsilCode ?? null,
      tehsilName: tehsil.name,
      isActive: tehsil.isActive ?? true,
    });
    this.tehsilForm.controls.districtId.disable();
    this.tehsilStatusMessage.set('');
    this.tehsilErrorMessage.set('');
  }

  cancelTehsilEditing(): void {
    this.editingTehsil.set(null);
    this.tehsilForm.controls.districtId.enable();
    this.resetTehsilForm();
  }

  deleteTehsil(districtId: string, tehsil: TehsilOption): void {
    if (this.deletingTehsilKey()) {
      return;
    }
    const confirmed = confirm(
      `Delete the tehsil "${tehsil.name}" from its district? Circles within it will also be removed.`
    );
    if (!confirmed) {
      return;
    }
    const key = this.buildTehsilKey(districtId, tehsil.id);
    this.deletingTehsilKey.set(key);
    this.locationAdminService
      .deleteTehsil(tehsil.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.deletingTehsilKey.set(null);
          this.loadHierarchy({ silent: true });
        },
        error: () => {
          this.deletingTehsilKey.set(null);
        },
      });
  }

  submitCircleForm(): void {
    this.circleStatusMessage.set('');
    this.circleErrorMessage.set('');
    if (this.circleForm.invalid) {
      this.circleForm.markAllAsTouched();
      return;
    }
    const formValue = this.circleForm.getRawValue();
    const payload = {
      circleCode: formValue.circleCode.trim(),
      circleName: formValue.circleName.trim(),
      isActive: !!formValue.isActive,
    };
    const editingContext = this.editingCircle();
    const districtId = editingContext?.districtId ?? formValue.districtId;
    const tehsilId = editingContext?.tehsilId ?? formValue.tehsilId;
    if (!districtId || !tehsilId) {
      if (!districtId) {
        this.circleForm.controls.districtId.markAsTouched();
      }
      if (!tehsilId) {
        this.circleForm.controls.tehsilId.markAsTouched();
      }
      return;
    }
    this.circleSaving.set(true);
    const request$ = editingContext
      ? this.locationAdminService.updateCircle(editingContext.circleId, payload)
      : this.locationAdminService.createCircle(tehsilId, payload);
    request$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.circleSaving.set(false);
          this.circleStatusMessage.set(
            editingContext
              ? 'Circle updated successfully.'
              : 'Circle created successfully.'
          );
          if (editingContext) {
            this.editingCircle.set(null);
            this.circleForm.controls.districtId.enable();
            this.circleForm.controls.tehsilId.enable();
          }
          this.resetCircleForm();
          this.loadHierarchy({ silent: true });
        },
        error: (error) => {
          this.circleSaving.set(false);
          const message =
            error?.error?.message ??
            error?.error ??
            'Unable to save circle right now.';
          this.circleErrorMessage.set(
            typeof message === 'string'
              ? message
              : 'Unable to save circle right now.'
          );
        },
      });
  }

  editCircle(districtId: string, tehsilId: string, circle: CircleOption): void {
    this.editingCircle.set({ districtId, tehsilId, circleId: circle.id });
    this.circleDistrictSelection.set(districtId);
    this.circleTehsilSelection.set(tehsilId);
    this.circleForm.reset({
      districtId,
      tehsilId,
      circleCode: circle.circleCode ?? '',
      circleName: circle.name,
      isActive: circle.isActive ?? true,
    });
    this.circleForm.controls.districtId.disable();
    this.circleForm.controls.tehsilId.disable();
    this.circleStatusMessage.set('');
    this.circleErrorMessage.set('');
  }

  cancelCircleEditing(): void {
    this.editingCircle.set(null);
    this.circleForm.controls.districtId.enable();
    this.circleForm.controls.tehsilId.enable();
    this.resetCircleForm();
  }

  deleteCircle(
    districtId: string,
    tehsilId: string,
    circle: CircleOption
  ): void {
    if (this.deletingCircleKey()) {
      return;
    }
    const confirmed = confirm(
      `Delete the circle "${circle.name}" from its tehsil?`
    );
    if (!confirmed) {
      return;
    }
    const key = this.buildCircleKey(districtId, tehsilId, circle.id);
    this.deletingCircleKey.set(key);
    this.locationAdminService
      .deleteCircle(circle.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.deletingCircleKey.set(null);
          this.loadHierarchy({ silent: true });
        },
        error: () => {
          this.deletingCircleKey.set(null);
        },
      });
  }

  handleTehsilDistrictChange(districtId: string): void {
    this.tehsilDistrictSelection.set(districtId || null);
    if (!this.editingTehsil()) {
      this.tehsilForm.patchValue({ districtId });
    }
  }

  handleCircleDistrictChange(districtId: string): void {
    this.circleDistrictSelection.set(districtId || null);
    const district = this.districts().find((entry) => entry.id === districtId);
    const firstTehsilId = district?.tehsils?.[0]?.id ?? null;
    this.circleTehsilSelection.set(firstTehsilId);
    if (!this.editingCircle()) {
      this.circleForm.patchValue({
        districtId,
        tehsilId: firstTehsilId ?? '',
      });
    }
  }

  handleCircleTehsilChange(tehsilId: string): void {
    this.circleTehsilSelection.set(tehsilId || null);
    if (!this.editingCircle()) {
      this.circleForm.patchValue({ tehsilId });
    }
  }

  getCircleCount(district: DistrictOption): number {
    return (
      district.tehsils?.reduce(
        (count, tehsil) => count + (tehsil.circles?.length ?? 0),
        0
      ) ?? 0
    );
  }

  getDistrictName(districtId: string | null): string {
    if (!districtId) {
      return '';
    }
    return this.districts().find((district) => district.id === districtId)?.name ?? '';
  }

  getTehsilName(districtId: string | null, tehsilId: string | null): string {
    if (!districtId || !tehsilId) {
      return '';
    }
    const district = this.districts().find((entry) => entry.id === districtId);
    return (
      district?.tehsils?.find((entry) => entry.id === tehsilId)?.name ?? ''
    );
  }

  private syncSelections(hierarchy: LocationHierarchy): void {
    const districts = hierarchy.districts ?? [];
    const firstDistrictId = districts[0]?.id ?? null;
    if (!districts.some((district) => district.id === this.tehsilDistrictSelection())) {
      this.tehsilDistrictSelection.set(firstDistrictId);
    }
    if (!this.editingTehsil()) {
      this.tehsilForm.patchValue({
        districtId: this.tehsilDistrictSelection() ?? '',
      });
    }
    if (!districts.some((district) => district.id === this.circleDistrictSelection())) {
      this.circleDistrictSelection.set(firstDistrictId);
    }
    const circleDistrict = districts.find(
      (district) => district.id === this.circleDistrictSelection()
    );
    const firstTehsilId = circleDistrict?.tehsils?.[0]?.id ?? null;
    if (
      !circleDistrict?.tehsils?.some(
        (tehsil) => tehsil.id === this.circleTehsilSelection()
      )
    ) {
      this.circleTehsilSelection.set(firstTehsilId);
    }
    if (!this.editingCircle()) {
      this.circleForm.patchValue({
        districtId: this.circleDistrictSelection() ?? '',
        tehsilId: this.circleTehsilSelection() ?? '',
      });
    }
  }

  private resetDistrictForm(): void {
    this.districtForm.reset({
      districtCode: null,
      districtName: '',
      isActive: true,
    });
  }

  private resetTehsilForm(): void {
    this.tehsilForm.reset({
      districtId: this.tehsilDistrictSelection() ?? '',
      tehsilCode: null,
      tehsilName: '',
      isActive: true,
    });
  }

  private resetCircleForm(): void {
    this.circleForm.reset({
      districtId: this.circleDistrictSelection() ?? '',
      tehsilId: this.circleTehsilSelection() ?? '',
      circleCode: '',
      circleName: '',
      isActive: true,
    });
  }

  buildTehsilKey(districtId: string, tehsilId: string): string {
    return `${districtId}::${tehsilId}`;
  }

  buildCircleKey(
    districtId: string,
    tehsilId: string,
    circleId: string
  ): string {
    return `${districtId}::${tehsilId}::${circleId}`;
  }
}
