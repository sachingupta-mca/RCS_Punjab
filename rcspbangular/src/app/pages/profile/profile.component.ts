import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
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
import { ApplicantShellComponent } from '../../shared/components/applicant-shell/applicant-shell.component';
import { LocationService } from '../../core/services/location.service';
import {
  CircleOption,
  DistrictOption,
  TehsilOption,
} from '../../core/models/location.models';

@Component({
  selector: 'app-profile',
  standalone: true,
  imports: [
    CommonModule,
    RouterLink,
    ReactiveFormsModule,
    ApplicantShellComponent,
  ],
  templateUrl: './profile.component.html',
  styleUrl: './profile.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProfileComponent implements OnInit {
  private readonly authService = inject(AuthService);
  private readonly userService = inject(UserService);
  private readonly locationService = inject(LocationService);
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
    email: ['', [Validators.email]],
    mobileNumber: ['', [Validators.required]],
    district: ['', [Validators.required]],
    tehsil: ['', [Validators.required]],
    circle: ['', [Validators.required]],
  });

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
  readonly districtOptions = signal<DistrictOption[]>([]);
  readonly tehsilOptions = signal<TehsilOption[]>([]);
  readonly circleOptions = signal<CircleOption[]>([]);
  readonly locationLoading = signal(true);
  readonly locationError = signal('');
  readonly stateLabel = 'Punjab';
  readonly countryLabel = 'India';
  private locationOptionsReady = false;

  ngOnInit(): void {
    this.registerLocationListeners();
    this.registerOtpListeners();
    this.loadLocationHierarchy();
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
            res?.message ?? 'Password updated successfully.'
          );
          this.toggleResetPanel();
        },
        error: (error) => {
          this.resetSubmitting.set(false);
          this.resetErrorMessage.set(
            error?.error ?? 'Unable to reset password. Please try again.'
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
        'Please enter a valid mobile number first.'
      );
      this.numberResetForm.get('newMobileNumber')?.markAsTouched();
      return;
    }
    if (this.numberResetMismatch) {
      this.numberOtpErrorMessage.set(
        'Mobile numbers must match before requesting OTP.'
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
            response?.message ?? 'OTP sent to the provided number.'
          );
          this.mobileOtpVisible.set(true);
          this.numberResetForm.controls.mobileOtp.reset('');
        },
        error: (error) => {
          this.numberOtpSending.set(false);
          this.numberOtpErrorMessage.set(
            error?.error ?? 'Unable to send OTP right now.'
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
        'Please enter a valid email address first.'
      );
      this.emailResetForm.get('newEmail')?.markAsTouched();
      return;
    }
    if (this.emailResetMismatch) {
      this.emailOtpErrorMessage.set(
        'Email addresses must match before requesting OTP.'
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
            response?.message ?? 'OTP sent to the provided email.'
          );
          this.emailOtpVisible.set(true);
          this.emailResetForm.controls.emailOtp.reset('');
        },
        error: (error) => {
          this.emailOtpSending.set(false);
          this.emailOtpErrorMessage.set(
            error?.error ?? 'Unable to send OTP right now.'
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

    const userId = this.authService.userId;
    if (!userId) {
      this.profileErrorMessage.set(
        'Missing user identifier. Please login again.'
      );
      return;
    }

    this.profileSaving.set(true);
    const payload = this.buildProfilePayload();

    this.userService
      .updateUser(userId, payload)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (response) => {
          this.profileSaving.set(false);
          this.profileStatusMessage.set(
            response?.message ?? 'Profile updated successfully.'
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
            error?.error ?? 'Unable to update profile at the moment.'
          );
        },
      });
  }

  private buildProfilePayload(): UserUpdatePayload {
    const raw = this.profileForm.getRawValue();
    return {
      name: raw.name.trim(),
      district: raw.district?.trim() ?? '',
      tehsil: raw.tehsil?.trim() ?? '',
      circle: raw.circle?.trim() ?? '',
    };
  }

  private loadUserProfile(): void {
    this.profileLoading.set(true);
    this.profileErrorMessage.set('');

    this.authService
      .loadCurrentUser()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (profile) => {
          if (profile) {
            this.populateProfileForm(profile);
            this.profileStatusMessage.set(
              'Profile synced with latest information.'
            );
          } else {
            this.profileErrorMessage.set('Unable to load profile information.');
          }
          this.profileLoading.set(false);
        },
        error: (error) => {
          this.profileLoading.set(false);
          this.profileErrorMessage.set(
            error?.error ?? 'Unable to load profile information.'
          );
        },
      });
  }

  private populateProfileForm(profile: UserProfile): void {
    this.profileForm.patchValue({
      name: profile.name ?? '',
      email: profile.email ?? '',
      mobileNumber: profile.mobile ?? '',
      district: profile.district ?? profile.city ?? '',
      tehsil: profile.tehsil ?? '',
      circle: profile.circle ?? '',
    });
    this.syncLocationSelections();
  }

  private registerLocationListeners(): void {
    this.profileForm.controls.district.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((districtId) => this.handleDistrictSelection(districtId));

    this.profileForm.controls.tehsil.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((tehsilId) => this.handleTehsilSelection(tehsilId));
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
          }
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
      .getPunjabHierarchy()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (hierarchy) => {
          this.locationLoading.set(false);
          this.locationError.set('');
          this.locationOptionsReady = true;
          this.districtOptions.set(hierarchy.districts ?? []);
          this.syncLocationSelections();
        },
        error: () => {
          this.locationLoading.set(false);
          this.locationError.set(
            'Unable to load Punjab location options right now.'
          );
          this.districtOptions.set([]);
          this.tehsilOptions.set([]);
          this.circleOptions.set([]);
        },
      });
  }

  private handleDistrictSelection(districtValue: string | null): void {
    if (!this.locationOptionsReady) {
      return;
    }
    const district = this.findDistrictOption(districtValue);
    if (district && districtValue !== district.id) {
      this.profileForm.controls.district.setValue(district.id, {
        emitEvent: false,
      });
      districtValue = district.id;
    }
    const tehsils = district?.tehsils ?? [];
    this.tehsilOptions.set(tehsils);
    const tehsilControl = this.profileForm.controls.tehsil;
    const tehsilMatch = tehsils.find((option) =>
      this.matchesOption(tehsilControl.value, option)
    );
    if (tehsilMatch) {
      if (tehsilControl.value !== tehsilMatch.id) {
        tehsilControl.setValue(tehsilMatch.id, { emitEvent: false });
      }
      this.handleTehsilSelection(tehsilMatch.id);
    } else {
      tehsilControl.setValue('', { emitEvent: false });
      this.handleTehsilSelection('');
    }
  }

  private handleTehsilSelection(tehsilValue: string | null): void {
    if (!this.locationOptionsReady) {
      return;
    }
    const tehsil = this.findTehsilOption(tehsilValue);
    if (tehsil && tehsilValue !== tehsil.id) {
      this.profileForm.controls.tehsil.setValue(tehsil.id, {
        emitEvent: false,
      });
      tehsilValue = tehsil.id;
    }
    const circles = tehsil?.circles ?? [];
    this.circleOptions.set(circles);
    const circleControl = this.profileForm.controls.circle;
    const circleMatch = circles.find((option) =>
      this.matchesOption(circleControl.value, option)
    );
    if (circleMatch) {
      if (circleControl.value !== circleMatch.id) {
        circleControl.setValue(circleMatch.id, { emitEvent: false });
      }
    } else {
      circleControl.setValue('', { emitEvent: false });
    }
  }

  private syncLocationSelections(): void {
    this.handleDistrictSelection(this.profileForm.controls.district.value);
  }

  private findDistrictOption(value: string | null): DistrictOption | undefined {
    const normalized = this.normalizeValue(value);
    if (!normalized) {
      return undefined;
    }
    return this.districtOptions().find((option) =>
      this.matchesOption(normalized, option)
    );
  }

  private findTehsilOption(value: string | null): TehsilOption | undefined {
    const normalized = this.normalizeValue(value);
    if (!normalized) {
      return undefined;
    }
    return this.tehsilOptions().find((option) =>
      this.matchesOption(normalized, option)
    );
  }

  private matchesOption(
    value: string | null | undefined,
    option: { id: string; name: string }
  ): boolean {
    const normalized = this.normalizeValue(value);
    if (!normalized) {
      return false;
    }
    return (
      normalized === this.normalizeValue(option.id) ||
      normalized === this.normalizeValue(option.name)
    );
  }

  private normalizeValue(value: string | number | null | undefined): string {
    return value?.toString().trim().toLowerCase() ?? '';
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
        'Missing user identifier. Please login.'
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
            response?.message ?? 'Mobile number updated successfully.'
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
            error?.error ?? 'Unable to update number. Please try again.'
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
            response?.message ?? 'Email updated successfully.'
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
            error?.error ?? 'Unable to update email. Please try again.'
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
    errorKey: string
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
}
