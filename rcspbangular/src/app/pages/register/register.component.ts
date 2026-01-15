import { Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import {
  AbstractControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AuthService } from '../../core/services/auth.service';
import { OtpChannel } from '../../core/models/auth.models';
import { LocationService } from '../../core/services/location.service';
import {
  CircleOption,
  DistrictOption,
  TehsilOption,
} from '../../core/models/location.models';

@Component({
    selector: 'app-register',
    imports: [CommonModule, ReactiveFormsModule, RouterLink],
    templateUrl: './register.component.html',
    styleUrl: './register.component.scss'
})
export class RegisterComponent implements OnInit {
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly authService = inject(AuthService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly locationService = inject(LocationService);
  private readonly router = inject(Router);
  readonly OtpChannel = OtpChannel;

  readonly registerForm = this.fb.group({
    fullName: ['', Validators.required],
    email: ['', [Validators.email]],
    phone: ['', [Validators.pattern(/^[0-9]{10}$/)]],
    channel: [OtpChannel.Email as OtpChannel, Validators.required],
    otp: ['', [Validators.required, Validators.minLength(6)]],
    password: ['', [Validators.required, Validators.minLength(8)]],
    confirmPassword: ['', [Validators.required, Validators.minLength(8)]],
    district: [{ value: '', disabled: true }, [Validators.required]],
    tehsil: [{ value: '', disabled: true }, [Validators.required]],
    circle: [{ value: '', disabled: true }, [Validators.required]],
    aadhaarNumber: [''],
  });

  readonly submitAttempted = signal(false);
  readonly otpSent = signal(false);
  readonly sendingOtp = signal(false);
  readonly creatingAccount = signal(false);
  readonly statusMessage = signal('');
  readonly errorMessage = signal('');
  readonly selectedChannel = signal<OtpChannel>(
    this.registerForm.controls.channel.value ?? OtpChannel.Email
  );
  readonly districtOptions = signal<DistrictOption[]>([]);
  readonly tehsilOptions = signal<TehsilOption[]>([]);
  readonly circleOptions = signal<CircleOption[]>([]);
  readonly locationLoading = signal(true);
  readonly locationError = signal('');
  readonly stateLabel = 'Punjab';
  readonly countryLabel = 'India';

  constructor() {
    this.applyChannelValidators(this.selectedChannel());
  }

  ngOnInit(): void {
    this.registerForm.controls.district.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((districtId) => this.handleDistrictChange(districtId));

    this.registerForm.controls.tehsil.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((tehsilId) => this.handleTehsilChange(tehsilId));

    this.loadLocations();
  }

  onSubmit(): void {
    this.syncChannelWithInputs();
    this.submitAttempted.set(true);
    this.resetMessages();

    if (!this.otpSent()) {
      this.errorMessage.set('Please request and verify an OTP before submitting.');
    }

    if (this.registerForm.invalid) {
      this.registerForm.markAllAsTouched();
      return;
    }

    const {
      fullName,
      email,
      phone,
      channel,
      otp,
      password,
      confirmPassword,
      district,
      tehsil,
      circle,
      aadhaarNumber,
    } = this.registerForm.getRawValue();

    if (
      !fullName ||
      channel === null ||
      !otp ||
      !password ||
      !confirmPassword
    ) {
      return;
    }

    const payload = {
      name: fullName,
      mobileNumber: channel === OtpChannel.Mobile ? phone : '[null]',
      email: channel === OtpChannel.Email ? email : '[null]',
      aadhaarNumber: aadhaarNumber ?? '',
      channel,
      mobileOtp: channel === OtpChannel.Mobile ? otp : '',
      emailOtp: channel === OtpChannel.Email ? otp : '',
      district: district ?? '',
      tehsil: tehsil ?? '',
      circle: circle ?? '',
      password,
      confirmPassword,
    };

    this.creatingAccount.set(true);
    this.authService
      .registerWithOtp(payload)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.statusMessage.set(res?.message ?? 'Account created successfully.');
          this.errorMessage.set('');
          this.creatingAccount.set(false);
          this.registerForm.reset({
            channel,
            district: '',
            tehsil: '',
            circle: '',
          });
          this.otpSent.set(false);
          this.submitAttempted.set(false);
          this.router.navigate(['/login'], { queryParams: { registered: 'true' } });
        },
        error: (err) => {
          this.creatingAccount.set(false);
          this.errorMessage.set(err?.error ?? 'Unable to create your account right now.');
        },
      });
  }

  sendOtp(): void {
    this.resetMessages();
    this.syncChannelWithInputs();

    const channel = this.registerForm.value.channel ?? OtpChannel.Email;
    const identifierControl =
      channel === OtpChannel.Email
        ? this.registerForm.controls.email
        : this.registerForm.controls.phone;

    if (identifierControl.invalid) {
      identifierControl.markAsTouched();
      return;
    }

    const target = identifierControl.value ?? '';
    this.sendingOtp.set(true);
    this.authService
      .sendOtp({
        target,
        channel,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.sendingOtp.set(false);
          this.otpSent.set(true);
          this.statusMessage.set(
            res?.message ??
              'OTP sent successfully. Complete the form to finish registration.'
          );
        },
        error: (err) => {
          this.sendingOtp.set(false);
          this.errorMessage.set(err?.error ?? 'Unable to send OTP.');
        },
      });
  }

  setChannel(channel: OtpChannel): void {
    this.registerForm.patchValue({ channel });
    this.selectedChannel.set(channel);
    this.otpSent.set(false);
    this.applyChannelValidators(channel);
  }

  private applyChannelValidators(channel: OtpChannel): void {
    const emailControl = this.registerForm.controls.email;
    const phoneControl = this.registerForm.controls.phone;

    if (channel === OtpChannel.Email) {
      emailControl.setValidators([Validators.required, Validators.email]);
      phoneControl.setValidators([Validators.pattern(/^[0-9]{10}$/)]);
    } else {
      emailControl.setValidators([Validators.email]);
      phoneControl.setValidators([
        Validators.required,
        Validators.pattern(/^[0-9]{10}$/),
      ]);
    }

    emailControl.updateValueAndValidity();
    phoneControl.updateValueAndValidity();
  }

  private syncChannelWithInputs(): void {
    if (this.otpSent()) {
      return;
    }

    const emailValue = (this.registerForm.controls.email.value ?? '').trim();
    const phoneValue = (this.registerForm.controls.phone.value ?? '').trim();

    if (
      phoneValue &&
      !emailValue &&
      this.selectedChannel() !== OtpChannel.Mobile
    ) {
      this.setChannel(OtpChannel.Mobile);
    } else if (
      emailValue &&
      !phoneValue &&
      this.selectedChannel() !== OtpChannel.Email
    ) {
      this.setChannel(OtpChannel.Email);
    }
  }

  private resetMessages(): void {
    this.statusMessage.set('');
    this.errorMessage.set('');
  }

  private loadLocations(): void {
    this.locationLoading.set(true);
    this.disableLocationControls();
    this.locationService
      .getPunjabHierarchy()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (hierarchy) => {
          this.locationLoading.set(false);
          this.locationError.set('');
          this.districtOptions.set(hierarchy.districts ?? []);
          this.updateDistrictControlState();
          this.handleDistrictChange(this.registerForm.controls.district.value);
        },
        error: () => {
          this.locationLoading.set(false);
          this.locationError.set(
            'Unable to load Punjab location details right now.'
          );
          this.updateDistrictControlState();
          this.handleDistrictChange(this.registerForm.controls.district.value);
        },
      });
  }

  private handleDistrictChange(districtId: string | null): void {
    const district = this.districtOptions().find((entry) => entry.id === districtId);
    const tehsils = district?.tehsils ?? [];
    this.tehsilOptions.set(tehsils);

    const tehsilControl = this.registerForm.controls.tehsil;
    if (!tehsils.some((option) => option.id === tehsilControl.value)) {
      tehsilControl.setValue('', { emitEvent: false });
    }
    this.updateTehsilControlState(tehsils);
    this.handleTehsilChange(tehsilControl.value);
  }

  private handleTehsilChange(tehsilId: string | null): void {
    const tehsil = this.tehsilOptions().find((entry) => entry.id === tehsilId);
    const circles = tehsil?.circles ?? [];
    this.circleOptions.set(circles);

    const circleControl = this.registerForm.controls.circle;
    if (!circles.some((option) => option.id === circleControl.value)) {
      circleControl.setValue('', { emitEvent: false });
    }
    this.updateCircleControlState(circles);
  }

  private disableLocationControls(): void {
    this.setControlDisabledState(this.registerForm.controls.district, true);
    this.setControlDisabledState(this.registerForm.controls.tehsil, true);
    this.setControlDisabledState(this.registerForm.controls.circle, true);
  }

  private updateDistrictControlState(): void {
    const shouldDisable =
      this.locationLoading() || !this.districtOptions().length;
    this.setControlDisabledState(this.registerForm.controls.district, shouldDisable);
  }

  private updateTehsilControlState(tehsils: TehsilOption[]): void {
    const shouldDisable = this.locationLoading() || !tehsils.length;
    this.setControlDisabledState(this.registerForm.controls.tehsil, shouldDisable);
  }

  private updateCircleControlState(circles: CircleOption[]): void {
    const shouldDisable = this.locationLoading() || !circles.length;
    this.setControlDisabledState(this.registerForm.controls.circle, shouldDisable);
  }

  private setControlDisabledState(
    control: AbstractControl,
    shouldDisable: boolean
  ): void {
    if (shouldDisable && control.enabled) {
      control.disable({ emitEvent: false });
    } else if (!shouldDisable && control.disabled) {
      control.enable({ emitEvent: false });
    }
  }
}
