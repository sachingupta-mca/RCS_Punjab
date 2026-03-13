import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import {
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { AuthService } from '../../core/services/auth.service';
import { OtpChannel } from '../../core/models/auth.models';

@Component({
  selector: 'app-login',
  imports: [CommonModule, ReactiveFormsModule, RouterLink, TranslateModule],
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss',
})
export class LoginComponent {
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly authService = inject(AuthService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly translate = inject(TranslateService);
  readonly OtpChannel = OtpChannel;
  private readonly defaultDashboardRoute = '/dashboard';
  private readonly returnUrl = this.normalizeReturnUrl(
    this.route.snapshot.queryParamMap.get('returnUrl'),
  );

  readonly loginForm = this.fb.group({
    identifier: ['', [Validators.required]],
    channel: [OtpChannel.Email as OtpChannel, [Validators.required]],
    otp: ['', [Validators.required, Validators.minLength(4)]],
    password: ['', [Validators.required, Validators.minLength(8)]],
  });

  readonly submitAttempted = signal(false);
  readonly otpSent = signal(false);
  readonly sendingOtp = signal(false);
  readonly authenticating = signal(false);
  readonly statusMessage = signal('');
  readonly errorMessage = signal('');
  readonly selectedChannel = signal<OtpChannel>(
    this.loginForm.controls.channel.value ?? OtpChannel.Email,
  );
  readonly channelLabel = computed(() =>
    this.selectedChannel() === OtpChannel.Email
      ? this.translate.instant('LOGIN.EMAIL')
      : this.translate.instant('LOGIN.MOBILE'),
  );

  constructor() {
    const registered = this.route.snapshot.queryParamMap.get('registered');
    if (registered === 'true') {
      this.statusMessage.set(
        this.translate.instant('LOGIN.REGISTRATION_SUCCESSFUL'),
      );
    }
  }

  onSubmit(): void {
    this.submitAttempted.set(true);
    this.resetMessages();

    if (!this.otpSent()) {
      this.errorMessage.set(
        'Please request and validate an OTP before logging in.',
      );
      return;
    }

    if (this.loginForm.invalid) {
      this.loginForm.markAllAsTouched();
      return;
    }

    const { identifier, channel, otp, password } = this.loginForm.getRawValue();
    if (!identifier || channel === null || !otp || !password) {
      return;
    }

    this.authenticating.set(true);
    this.authService
      .loginWithOtp({
        target: identifier,
        channel,
        otp,
        password,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.statusMessage.set(
            'Login successful. Redirecting to your dashboard...',
          );
          this.errorMessage.set('');
          this.authenticating.set(false);
          const target = this.returnUrl || this.defaultDashboardRoute;
          this.router.navigateByUrl(target, { replaceUrl: true });
        },
        error: (err) => {
          this.errorMessage.set(
            err?.error ?? 'Unable to login with the provided OTP.',
          );
          this.authenticating.set(false);
        },
      });
  }

  sendOtp(): void {
    this.resetMessages();
    const identifierControl = this.loginForm.controls.identifier;

    if (identifierControl.invalid) {
      identifierControl.markAsTouched();
      return;
    }

    this.sendingOtp.set(true);
    const { identifier, channel } = this.loginForm.getRawValue();
    if (!identifier || channel === null) {
      this.sendingOtp.set(false);
      return;
    }

    this.authService
      .sendOtp({
        target: identifier,
        channel,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.otpSent.set(true);
          this.sendingOtp.set(false);
          this.statusMessage.set(
            res?.message ?? 'OTP sent successfully. Check your inbox/SMS.',
          );
        },
        error: (err) => {
          this.sendingOtp.set(false);
          this.errorMessage.set(
            err?.error ?? 'Unable to send OTP. Please retry.',
          );
        },
      });
  }

  setChannel(channel: OtpChannel): void {
    this.loginForm.patchValue({ channel });
    this.selectedChannel.set(channel);
  }

  get identifierInvalid(): boolean {
    const control = this.loginForm.controls.identifier;
    return (
      control.invalid &&
      (control.dirty || control.touched || this.submitAttempted())
    );
  }

  get otpInvalid(): boolean {
    const control = this.loginForm.controls.otp;
    return (
      control.invalid &&
      (control.dirty || control.touched || this.submitAttempted())
    );
  }

  get passwordInvalid(): boolean {
    const control = this.loginForm.controls.password;
    return (
      control.invalid &&
      (control.dirty || control.touched || this.submitAttempted())
    );
  }

  resetMessages(): void {
    this.statusMessage.set('');
    this.errorMessage.set('');
  }

  private normalizeReturnUrl(raw: string | null): string {
    if (!raw) {
      return this.defaultDashboardRoute;
    }
    if (raw.startsWith('/')) {
      return raw;
    }
    if (typeof window === 'undefined') {
      return this.defaultDashboardRoute;
    }
    try {
      const parsed = new URL(raw, window.location.origin);
      return parsed.origin === window.location.origin
        ? parsed.pathname + parsed.search + parsed.hash ||
            this.defaultDashboardRoute
        : this.defaultDashboardRoute;
    } catch {
      return this.defaultDashboardRoute;
    }
  }
}
