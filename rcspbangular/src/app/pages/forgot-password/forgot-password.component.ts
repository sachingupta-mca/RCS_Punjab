import { CommonModule } from '@angular/common';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import {
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AuthService } from '../../core/services/auth.service';
import { OtpChannel } from '../../core/models/auth.models';

@Component({
  selector: 'app-forgot-password',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink],
  templateUrl: './forgot-password.component.html',
})
export class ForgotPasswordComponent {
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly authService = inject(AuthService);
  private readonly destroyRef = inject(DestroyRef);

  readonly OtpChannel = OtpChannel;
  readonly form = this.fb.group({
    identifier: ['', [Validators.required]],
    channel: [OtpChannel.Email as OtpChannel, [Validators.required]],
    otp: ['', [Validators.required, Validators.minLength(4)]],
    password: ['', [Validators.required, Validators.minLength(8)]],
    confirmPassword: ['', [Validators.required, Validators.minLength(8)]],
  });

  readonly sendingOtp = signal(false);
  readonly otpSent = signal(false);
  readonly submitting = signal(false);
  readonly statusMessage = signal('');
  readonly errorMessage = signal('');
  readonly selectedChannel = signal<OtpChannel>(
    this.form.controls.channel.value ?? OtpChannel.Email
  );

  sendOtp(): void {
    this.resetMessages();
    const identifierControl = this.form.controls.identifier;
    if (identifierControl.invalid) {
      identifierControl.markAsTouched();
      return;
    }
    const { identifier, channel } = this.form.getRawValue();
    if (!identifier || channel === null) {
      return;
    }
    this.sendingOtp.set(true);
    this.authService
      .sendOtp({ target: identifier, channel })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.sendingOtp.set(false);
          this.otpSent.set(true);
          this.statusMessage.set(
            res?.message ?? 'OTP sent successfully. Check your inbox/SMS.'
          );
        },
        error: (err) => {
          this.sendingOtp.set(false);
          this.errorMessage.set(
            err?.error ?? 'Unable to send OTP. Please retry.'
          );
        },
      });
  }

  onSubmit(): void {
    this.resetMessages();
    if (!this.otpSent()) {
      this.errorMessage.set('Please send and enter the OTP first.');
      return;
    }
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const { identifier, channel, otp, password, confirmPassword } =
      this.form.getRawValue();
    if (
      !identifier ||
      channel === null ||
      !otp ||
      !password ||
      !confirmPassword
    ) {
      return;
    }
    if (password !== confirmPassword) {
      this.errorMessage.set('Password and Confirm Password must match.');
      return;
    }
    this.submitting.set(true);
    this.authService
      .forgotPasswordViaOtp({
        target: identifier,
        channel,
        otp,
        password,
        confirmPassword,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.submitting.set(false);
          this.statusMessage.set(
            res?.message ?? 'Password reset successful. You can now log in.'
          );
        },
        error: (err) => {
          this.submitting.set(false);
          this.errorMessage.set(
            err?.error ?? 'Unable to reset password. Please try again.'
          );
        },
      });
  }

  setChannel(channel: OtpChannel): void {
    this.form.patchValue({ channel });
    this.selectedChannel.set(channel);
  }

  get identifierInvalid(): boolean {
    const control = this.form.controls.identifier;
    return control.invalid && (control.dirty || control.touched);
  }

  get otpInvalid(): boolean {
    const control = this.form.controls.otp;
    return control.invalid && (control.dirty || control.touched);
  }

  get passwordInvalid(): boolean {
    const control = this.form.controls.password;
    return control.invalid && (control.dirty || control.touched);
  }

  get confirmPasswordInvalid(): boolean {
    const control = this.form.controls.confirmPassword;
    return control.invalid && (control.dirty || control.touched);
  }

  private resetMessages(): void {
    this.statusMessage.set('');
    this.errorMessage.set('');
  }
}
