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
  AbstractControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  ValidatorFn,
  Validators,
} from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AuthService } from '../../core/services/auth.service';
import { UserService } from '../../core/services/user.service';
import { OtpChannel } from '../../core/models/auth.models';
import { UserProfile, UserUpdatePayload } from '../../core/models/user.models';
import { LocationService } from '../../core/services/location.service';
import {
  DivisionOption,
  DistrictOption,
  BlockOption,
} from '../../core/models/location.models';
import { SystemRole } from '../../core/models/role.models';
import { RoleService } from '../../core/services/role.service';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';

@Component({
  selector: 'app-profile',
  standalone: true,
  imports: [
    CommonModule,
    RouterLink,
    ReactiveFormsModule,
    PortalShellComponent,
  ],
  templateUrl: './profile.component.html',
  styleUrl: './profile.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProfileComponent implements OnInit {
  private readonly authService = inject(AuthService);
  private readonly userService = inject(UserService);
  private readonly locationService = inject(LocationService);
  private readonly roleService = inject(RoleService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly resetPasswordForm = this.fb.group({
    oldPassword: ['', [Validators.required, Validators.minLength(8)]],
    password: ['', [Validators.required, Validators.minLength(8)]],
    confirmPassword: ['', [Validators.required, Validators.minLength(8)]],
  });

  readonly profileForm = this.fb.group({
    name: ['', [Validators.required]],
    district: [{ value: '', disabled: true }],
    block: [{ value: '', disabled: true }],
  });

  /** Block options driven by the selected district */
  readonly profileBlockOptions = signal<BlockOption[]>([]);

  readonly showResetPanel = signal(false);
  readonly resetSubmitting = signal(false);
  readonly resetStatusMessage = signal('');
  readonly resetErrorMessage = signal('');

  readonly numberResetForm = this.fb.group({
    newMobileNumber: [
      '',
      [Validators.required, Validators.pattern(/^[0-9]{10,15}$/)],
    ],
    confirmMobileNumber: [
      '',
      [
        Validators.required,
        this.matchOtherControlValidator('newMobileNumber', 'mobileMismatch'),
      ],
    ],
    mobileOtp: ['', [Validators.required, Validators.pattern(/^[0-9]{4,6}$/)]],
  });

  readonly emailResetForm = this.fb.group({
    newEmail: ['', [Validators.required, Validators.email]],
    confirmEmail: [
      '',
      [
        Validators.required,
        Validators.email,
        this.matchOtherControlValidator('newEmail', 'emailMismatch'),
      ],
    ],
    emailOtp: ['', [Validators.required, Validators.pattern(/^[0-9]{4,6}$/)]],
  });

  readonly numberResetSubmitting = signal(false);
  readonly numberResetStatusMessage = signal('');
  readonly numberResetErrorMessage = signal('');
  readonly numberOtpSending = signal(false);
  readonly numberOtpStatusMessage = signal('');
  readonly numberOtpErrorMessage = signal('');
  readonly mobileOtpVisible = signal(false);

  readonly emailResetSubmitting = signal(false);
  readonly emailResetStatusMessage = signal('');
  readonly emailResetErrorMessage = signal('');
  readonly emailOtpSending = signal(false);
  readonly emailOtpStatusMessage = signal('');
  readonly emailOtpErrorMessage = signal('');
  readonly emailOtpVisible = signal(false);

  readonly profileLoading = signal(true);
  readonly profileSaving = signal(false);
  readonly profileStatusMessage = signal('');
  readonly profileErrorMessage = signal('');

  // ── Stored raw profile for read-only jurisdiction display ─────────────
  private readonly storedProfile = signal<UserProfile | null>(null);

  // All location options for name lookups
  private readonly allDivisions = signal<DivisionOption[]>([]);
  readonly allDistricts = signal<DistrictOption[]>([]);
  readonly allBlocks = signal<BlockOption[]>([]);
  private readonly allRoles = signal<SystemRole[]>([]);

  readonly locationLoading = signal(true);
  readonly locationError = signal('');
  readonly stateLabel = 'Punjab';
  readonly countryLabel = 'India';

  // Scope rank map (mirrors managed-users component)
  private readonly scopeRank: Record<string, number> = {
    state: 0,
    division: 1,
    district: 2,
    block: 3,
  };

  /** The scope level derived from the logged-in user's first role */
  readonly profileScopeLevel = computed<string>(() => {
    const profile = this.storedProfile();
    const roleNames = (profile as unknown as { roles?: string[] | null })
      ?.roles;
    if (!roleNames?.length) return 'state';
    const firstName = roleNames[0];
    const match = this.allRoles().find(
      (r) =>
        r.roleName?.toLowerCase() === firstName?.toLowerCase() ||
        r.roleKey?.toLowerCase() === firstName?.toLowerCase(),
    );
    return match?.scopeLevel ?? 'state';
  });

  readonly profileShowDistrict = computed(
    () => (this.scopeRank[this.profileScopeLevel()] ?? 0) >= 2,
  );
  readonly profileShowBlock = computed(
    () => (this.scopeRank[this.profileScopeLevel()] ?? 0) >= 3,
  );

  // ── Main & Additional jurisdiction resolved names ────────────────────
  readonly profileMainDivisionName = computed<string>(() => {
    const div = (
      this.storedProfile() as unknown as { division?: string | null }
    )?.division;
    const id = div?.split(',')[0]?.trim();
    return id ? (this.allDivisions().find((d) => d.id === id)?.name ?? id) : '';
  });

  readonly profileMainDistrictName = computed<string>(() => {
    const id = this.storedProfile()?.district?.split(',')[0]?.trim();
    return id ? (this.allDistricts().find((d) => d.id === id)?.name ?? id) : '';
  });

  readonly profileMainBlockName = computed<string>(() => {
    const id = this.storedProfile()?.block?.split(',')[0]?.trim();
    return id ? (this.allBlocks().find((b) => b.id === id)?.name ?? id) : '';
  });

  readonly profileAdditionalJurisdictions = computed<string>(() => {
    const rest = (codes: string | null | undefined) =>
      codes
        ? codes
            .split(',')
            .slice(1)
            .map((s) => s.trim())
            .filter(Boolean)
        : [];
    const divRest = rest(
      (this.storedProfile() as unknown as { division?: string | null })
        ?.division,
    );
    const distRest = rest(this.storedProfile()?.district);
    const blkRest = rest(this.storedProfile()?.block);
    const parts: string[] = [];
    for (const id of divRest) {
      const n = this.allDivisions().find((d) => d.id === id)?.name;
      if (n) parts.push(n);
    }
    for (const id of distRest) {
      const n = this.allDistricts().find((d) => d.id === id)?.name;
      if (n) parts.push(n);
    }
    for (const id of blkRest) {
      const n = this.allBlocks().find((b) => b.id === id)?.name;
      if (n) parts.push(n);
    }
    return parts.join(', ');
  });

  ngOnInit(): void {
    this.loadLocationHierarchy();
    this.loadAllRoles();
    this.registerOtpListeners();
    this.authService
      .loadCurrentUser()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe();
    this.loadUserProfile();
    this.route.queryParamMap
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((params) => {
        const shouldReset = params.get('reset');
        this.showResetPanel.set(shouldReset === '1' || shouldReset === 'true');
      });

    // Update block list whenever district changes
    this.profileForm.controls.district.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((districtId) => this.onProfileDistrictChange(districtId));
  }

  /** Called when district dropdown changes — refreshes block options */
  private onProfileDistrictChange(districtId: string | null): void {
    const district = this.allDistricts().find((d) => d.id === districtId);
    const blocks = district?.blocks ?? [];
    this.profileBlockOptions.set(blocks);
    const blockControl = this.profileForm.controls.block;
    if (!blocks.some((b) => b.id === blockControl.value)) {
      blockControl.setValue('', { emitEvent: false });
    }
    this.updateBlockEditState(blocks);
  }

  private updateDistrictEditState(): void {
    const canEdit =
      !this.locationLoading() && this.allDistricts().length > 0;
    this.setControlDisabledState(this.profileForm.controls.district, !canEdit);
  }

  private updateBlockEditState(blocks: BlockOption[]): void {
    const canEdit = !this.locationLoading() && blocks.length > 0;
    this.setControlDisabledState(this.profileForm.controls.block, !canEdit);
  }

  toggleResetPanel(): void {
    const nextState = !this.showResetPanel();
    this.showResetPanel.set(nextState);
    this.router.navigate([], {
      queryParams: { reset: nextState ? '1' : null },
      queryParamsHandling: 'merge',
    });
    if (!nextState) {
      this.resetPasswordForm.reset({
        oldPassword: '',
        password: '',
        confirmPassword: '',
      });
      this.resetStatusMessage.set('');
      this.resetErrorMessage.set('');
    }
  }

  submitResetPassword(): void {
    this.resetStatusMessage.set('');
    this.resetErrorMessage.set('');

    if (this.resetPasswordForm.invalid || this.passwordMismatch) {
      this.resetPasswordForm.markAllAsTouched();
      if (this.passwordMismatch) {
        this.resetErrorMessage.set('New password and confirmation must match.');
      }
      return;
    }

    this.resetSubmitting.set(true);
    this.authService
      .resetPassword(this.resetPasswordForm.getRawValue())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.resetSubmitting.set(false);
          this.resetStatusMessage.set(
            res?.message ?? 'Password updated successfully.',
          );
          this.toggleResetPanel();
        },
        error: (error) => {
          this.resetSubmitting.set(false);
          this.resetErrorMessage.set(
            error?.error ?? 'Unable to reset password. Please try again.',
          );
        },
      });
  }

  sendMobileOtp(): void {
    this.numberOtpStatusMessage.set('');
    this.numberOtpErrorMessage.set('');

    const mobile =
      this.numberResetForm.get('newMobileNumber')?.value?.trim() ?? '';
    if (!mobile || this.numberResetForm.get('newMobileNumber')?.invalid) {
      this.numberOtpErrorMessage.set(
        'Please enter a valid mobile number first.',
      );
      this.numberResetForm.get('newMobileNumber')?.markAsTouched();
      return;
    }
    if (this.numberResetMismatch) {
      this.numberOtpErrorMessage.set(
        'Mobile numbers must match before requesting OTP.',
      );
      this.numberResetForm.get('confirmMobileNumber')?.markAsTouched();
      return;
    }

    this.numberOtpSending.set(true);
    this.authService
      .sendOtp({ target: mobile, channel: OtpChannel.Mobile })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (response) => {
          this.numberOtpSending.set(false);
          this.numberOtpStatusMessage.set(
            response?.message ?? 'OTP sent to the provided number.',
          );
          this.mobileOtpVisible.set(true);
          this.numberResetForm.controls.mobileOtp.reset('');
        },
        error: (error) => {
          this.numberOtpSending.set(false);
          this.numberOtpErrorMessage.set(
            error?.error ?? 'Unable to send OTP right now.',
          );
        },
      });
  }

  sendEmailOtp(): void {
    this.emailOtpStatusMessage.set('');
    this.emailOtpErrorMessage.set('');

    const email = this.emailResetForm.get('newEmail')?.value?.trim() ?? '';
    if (!email || this.emailResetForm.get('newEmail')?.invalid) {
      this.emailOtpErrorMessage.set(
        'Please enter a valid email address first.',
      );
      this.emailResetForm.get('newEmail')?.markAsTouched();
      return;
    }
    if (this.emailResetMismatch) {
      this.emailOtpErrorMessage.set(
        'Email addresses must match before requesting OTP.',
      );
      this.emailResetForm.get('confirmEmail')?.markAsTouched();
      return;
    }

    this.emailOtpSending.set(true);
    this.authService
      .sendOtp({ target: email, channel: OtpChannel.Email })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (response) => {
          this.emailOtpSending.set(false);
          this.emailOtpStatusMessage.set(
            response?.message ?? 'OTP sent to the provided email.',
          );
          this.emailOtpVisible.set(true);
          this.emailResetForm.controls.emailOtp.reset('');
        },
        error: (error) => {
          this.emailOtpSending.set(false);
          this.emailOtpErrorMessage.set(
            error?.error ?? 'Unable to send OTP right now.',
          );
        },
      });
  }

  get passwordMismatch(): boolean {
    const { password, confirmPassword } = this.resetPasswordForm.getRawValue();
    return !!password && !!confirmPassword && password !== confirmPassword;
  }

  hasProfileFieldError(controlName: string): boolean {
    const control = this.profileForm.get(controlName);
    return !!control && control.invalid && (control.dirty || control.touched);
  }

  syncProfile(): void {
    if (this.profileSaving()) {
      return;
    }
    this.loadUserProfile();
  }

  saveProfile(): void {
    this.profileStatusMessage.set('');
    this.profileErrorMessage.set('');

    if (this.profileForm.invalid || this.profileLoading()) {
      this.profileForm.markAllAsTouched();
      return;
    }

    this.profileSaving.set(true);
    const payload = this.buildProfilePayload();

    this.userService
      .updateUser(payload)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (response) => {
          this.profileSaving.set(false);
          this.profileStatusMessage.set(
            response?.message ?? 'Profile updated successfully.',
          );
          this.populateProfileForm(response.usersResult);
          this.authService
            .loadCurrentUser()
            .pipe(takeUntilDestroyed(this.destroyRef))
            .subscribe();
        },
        error: (error) => {
          this.profileSaving.set(false);
          this.profileErrorMessage.set(
            error?.error ?? 'Unable to update profile at the moment.',
          );
        },
      });
  }

  private buildProfilePayload(): UserUpdatePayload {
    const raw = this.profileForm.getRawValue();
    const payload: UserUpdatePayload = {
      name: raw.name.trim(),
      district: raw.district ?? '',
      block: raw.block ?? '',
    };
    return payload;
  }

  private loadUserProfile(): void {
    this.profileLoading.set(true);
    this.profileErrorMessage.set('');

    const userId = this.route.snapshot.queryParamMap.get('userId');

    const source$ = userId
      ? this.userService.getUserById(userId)
      : this.authService.loadCurrentUser();

    source$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (profile) => {
        if (profile) {
          this.populateProfileForm(profile as UserProfile);
          this.profileStatusMessage.set(
            'Profile synced with latest information.',
          );
        } else {
          this.profileErrorMessage.set('Unable to load profile information.');
        }
        this.profileLoading.set(false);
      },
      error: (error) => {
        this.profileLoading.set(false);
        this.profileErrorMessage.set(
          error?.error ?? 'Unable to load profile information.',
        );
      },
    });
  }

  private populateProfileForm(profile: UserProfile): void {
    this.storedProfile.set(profile);
    this.profileForm.patchValue({
      name: profile.name ?? '',
      district: profile.district ?? '',
      block: profile.block ?? '',
    });
    // Trigger block list update based on loaded district
    this.onProfileDistrictChange(profile.district ?? null);
    this.updateDistrictEditState();
  }

  private registerOtpListeners(): void {
    this.numberResetForm.controls.newMobileNumber.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.mobileOtpVisible.set(false);
        this.numberResetForm.controls.mobileOtp.reset('', { emitEvent: false });
        this.numberResetForm.controls.confirmMobileNumber.updateValueAndValidity(
          {
            onlySelf: true,
          },
        );
      });

    this.emailResetForm.controls.newEmail.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.emailOtpVisible.set(false);
        this.emailResetForm.controls.emailOtp.reset('', { emitEvent: false });
        this.emailResetForm.controls.confirmEmail.updateValueAndValidity({
          onlySelf: true,
        });
      });
  }

  private loadLocationHierarchy(): void {
    this.locationLoading.set(true);
    this.locationService
      .getFullHierarchy()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (hierarchy) => {
          this.locationLoading.set(false);
          this.locationError.set('');
          this.allDivisions.set(hierarchy.divisions ?? []);
          this.allDistricts.set(hierarchy.districts ?? []);
          this.allBlocks.set(
            (hierarchy.divisions ?? [])
              .flatMap((d) => d.districts)
              .flatMap((d) => d.blocks),
          );
          // Re-evaluate control states now that location data is available
          this.updateDistrictEditState();
          const currentDistrict = this.profileForm.controls.district.value;
          this.onProfileDistrictChange(currentDistrict || null);
        },
        error: () => {
          this.locationLoading.set(false);
          this.locationError.set(
            'Unable to load Punjab location options right now.',
          );
        },
      });
  }

  private loadAllRoles(): void {
    this.roleService
      .getAllRoles()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (roles) => this.allRoles.set(roles),
        error: () => {},
      });
  }

  submitNumberReset(): void {
    this.numberResetStatusMessage.set('');
    this.numberResetErrorMessage.set('');

    if (this.numberResetForm.invalid || this.numberResetMismatch) {
      this.numberResetForm.markAllAsTouched();
      if (this.numberResetMismatch) {
        this.numberResetErrorMessage.set('Number fields must match.');
      }
      return;
    }

    const userId = this.authService.userId;
    if (!userId) {
      this.numberResetErrorMessage.set(
        'Missing user identifier. Please login.',
      );
      return;
    }

    this.numberResetSubmitting.set(true);
    const mobile = (
      this.numberResetForm.get('newMobileNumber')?.value ?? ''
    ).trim();
    const otp = (this.numberResetForm.get('mobileOtp')?.value ?? '').trim();

    this.authService
      .resetMobileNumber({
        target: mobile,
        channel: OtpChannel.Mobile,
        otp,
        mobile,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (response) => {
          this.numberResetSubmitting.set(false);
          this.numberResetStatusMessage.set(
            response?.message ?? 'Mobile number updated successfully.',
          );
          this.numberResetForm.reset({
            newMobileNumber: '',
            confirmMobileNumber: '',
            mobileOtp: '',
          });
          this.mobileOtpVisible.set(false);
          this.authService
            .loadCurrentUser()
            .pipe(takeUntilDestroyed(this.destroyRef))
            .subscribe();
        },
        error: (error) => {
          this.numberResetSubmitting.set(false);
          this.numberResetErrorMessage.set(
            error?.error ?? 'Unable to update number. Please try again.',
          );
        },
      });
  }

  submitEmailReset(): void {
    this.emailResetStatusMessage.set('');
    this.emailResetErrorMessage.set('');

    if (this.emailResetForm.invalid || this.emailResetMismatch) {
      this.emailResetForm.markAllAsTouched();
      if (this.emailResetMismatch) {
        this.emailResetErrorMessage.set('Email fields must match.');
      }
      return;
    }

    const userId = this.authService.userId;
    if (!userId) {
      this.emailResetErrorMessage.set('Missing user identifier. Please login.');
      return;
    }

    this.emailResetSubmitting.set(true);
    const email = (this.emailResetForm.get('newEmail')?.value ?? '').trim();
    const otp = (this.emailResetForm.get('emailOtp')?.value ?? '').trim();

    this.authService
      .resetEmailId({
        target: email,
        channel: OtpChannel.Email,
        otp,
        emailId: email,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (response) => {
          this.emailResetSubmitting.set(false);
          this.emailResetStatusMessage.set(
            response?.message ?? 'Email updated successfully.',
          );
          this.emailResetForm.reset({
            newEmail: '',
            confirmEmail: '',
            emailOtp: '',
          });
          this.emailOtpVisible.set(false);
          this.authService
            .loadCurrentUser()
            .pipe(takeUntilDestroyed(this.destroyRef))
            .subscribe();
        },
        error: (error) => {
          this.emailResetSubmitting.set(false);
          this.emailResetErrorMessage.set(
            error?.error ?? 'Unable to update email. Please try again.',
          );
        },
      });
  }

  get numberResetMismatch(): boolean {
    const { newMobileNumber, confirmMobileNumber } =
      this.numberResetForm.getRawValue();
    return (
      !!newMobileNumber &&
      !!confirmMobileNumber &&
      newMobileNumber !== confirmMobileNumber
    );
  }

  get emailResetMismatch(): boolean {
    const { newEmail, confirmEmail } = this.emailResetForm.getRawValue();
    return !!newEmail && !!confirmEmail && newEmail !== confirmEmail;
  }

  private matchOtherControlValidator(
    matchTo: string,
    errorKey: string,
  ): ValidatorFn {
    return (control: AbstractControl): ValidationErrors | null => {
      if (!control.parent) {
        return null;
      }
      const matchControl = control.parent.get(matchTo);
      if (!matchControl) {
        return null;
      }
      return matchControl.value === control.value ? null : { [errorKey]: true };
    };
  }

  private setControlDisabledState(
    control: AbstractControl,
    shouldDisable: boolean,
  ): void {
    if (shouldDisable && control.enabled) {
      control.disable({ emitEvent: false });
    } else if (!shouldDisable && control.disabled) {
      control.enable({ emitEvent: false });
    }
  }
}
