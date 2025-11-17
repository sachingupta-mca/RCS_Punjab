import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import {
  BehaviorSubject,
  Observable,
  catchError,
  map,
  of,
  switchMap,
  tap,
  throwError,
} from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  AuthTokens,
  EmailResetRequest,
  ForgotPasswordOtpRequest,
  LoginOtpRequest,
  MessageResponse,
  NumberResetRequest,
  OtpChannel,
  PasswordResetRequest,
  RegisterOtpRequest,
  SendOtpRequest,
} from '../models/auth.models';
import { UserService } from './user.service';
import { UserProfile } from '../models/user.models';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly userService = inject(UserService);
  private readonly apiBase = environment.apiBaseUrl.replace(/\/$/, '');
  private readonly storageKey = 'rcspb.auth';
  private readonly profileKey = 'rcspb.user';
  private readonly tokens$ = new BehaviorSubject<AuthTokens | null>(
    this.restoreTokens()
  );
  private readonly currentUserSubject = new BehaviorSubject<UserProfile | null>(
    this.restoreProfile()
  );
  private readonly nameIdentifierClaim =
    'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier';

  readonly authState$ = this.tokens$.asObservable();
  readonly currentUser$ = this.currentUserSubject.asObservable();

  get accessToken(): string | null {
    return this.tokens$.value?.accessToken ?? null;
  }

  get refreshToken(): string | null {
    return this.tokens$.value?.refreshToken ?? null;
  }

  get currentUser(): UserProfile | null {
    return this.currentUserSubject.value;
  }

  get userId(): string | null {
    const payload = this.decodeAccessTokenPayload();
    const claimValue = payload?.[this.nameIdentifierClaim];
    return typeof claimValue === 'string' ? claimValue : null;
  }

  sendOtp(payload: SendOtpRequest): Observable<MessageResponse> {
    return this.http.post<MessageResponse>(
      this.buildUrl('/auth/send-otp'),
      payload
    );
  }

  registerWithOtp(payload: RegisterOtpRequest): Observable<MessageResponse> {
    return this.http.post<MessageResponse>(
      this.buildUrl('/auth/register-otp'),
      payload
    );
  }

  loginWithOtp(payload: LoginOtpRequest): Observable<AuthTokens> {
    return this.http
      .post<AuthTokens>(this.buildUrl('/auth/login-otp'), payload)
      .pipe(
        tap((tokens) => {
          return this.persistTokens(tokens);
        }),
        switchMap((tokens) =>
          this.loadCurrentUser().pipe(
            catchError(() => of(null)),
            map(() => tokens)
          )
        )
      );
  }

  forgotPasswordViaOtp(
    payload: ForgotPasswordOtpRequest
  ): Observable<MessageResponse> {
    return this.http.put<MessageResponse>(
      this.buildUrl('/auth/forgot-password-otp'),
      payload
    );
  }

  resetPassword(payload: PasswordResetRequest): Observable<MessageResponse> {
    return this.http.put<MessageResponse>(
      this.buildUrl('/auth/password-reset'),
      payload
    );
  }

  resetMobileNumber(payload: NumberResetRequest): Observable<MessageResponse> {
    return this.http.put<MessageResponse>(
      this.buildUrl('/auth/number-reset'),
      payload
    );
  }

  resetEmailId(payload: EmailResetRequest): Observable<MessageResponse> {
    return this.http.put<MessageResponse>(
      this.buildUrl('/auth/Emailid-reset'),
      payload
    );
  }

  refresh(): Observable<AuthTokens> {
    const refreshToken = this.refreshToken;
    if (!refreshToken) {
      return throwError(() => new Error('Missing refresh token'));
    }
    return this.http
      .post<AuthTokens>(this.buildUrl('/auth/refresh'), {
        refreshToken,
      })
      .pipe(tap((tokens) => this.persistTokens(tokens)));
  }

  logout(): Observable<MessageResponse> {
    // const payload = {
    //   userId: this.userId,
    //   accessToken: this.accessToken,
    //   refreshToken: this.refreshToken,
    // };

    return this.http.post<MessageResponse>(this.buildUrl('/auth/logout'), {}).pipe(
      tap(() => {
        this.persistTokens(null);
        this.persistProfile(null);
      })
    );
  }

  clearSession(): void {
    this.persistTokens(null);
    this.persistProfile(null);
  }

  loadCurrentUser(): Observable<UserProfile | null> {
    const userId = this.userId;
    if (!userId) {
      this.persistProfile(null);
      return of(null);
    }

    return this.userService.getUserById(userId).pipe(
      tap((profile) => this.persistProfile(profile))
      // catchError(() => {
      //   console.log('Failed to load user profile, clearing stored profile');
      //   this.persistProfile(null);
      //   return of(null);
      // })
    );
  }

  private restoreTokens(): AuthTokens | null {
    if (typeof window === 'undefined') {
      return null;
    }
    try {
      const raw = window.localStorage.getItem(this.storageKey);
      return raw ? (JSON.parse(raw) as AuthTokens) : null;
    } catch {
      return null;
    }
  }

  private persistTokens(tokens: AuthTokens | null): void {
    if (typeof window === 'undefined') {
      this.tokens$.next(tokens);
      return;
    }
    if (tokens) {
      window.localStorage.setItem(this.storageKey, JSON.stringify(tokens));
    } else {
      window.localStorage.removeItem(this.storageKey);
    }
    this.tokens$.next(tokens);
  }

  private restoreProfile(): UserProfile | null {
    if (typeof window === 'undefined') {
      return null;
    }
    try {
      const raw = window.localStorage.getItem(this.profileKey);
      return raw ? (JSON.parse(raw) as UserProfile) : null;
    } catch {
      return null;
    }
  }

  private persistProfile(profile: UserProfile | null): void {
    if (typeof window === 'undefined') {
      this.currentUserSubject.next(profile);
      return;
    }
    if (profile) {
      window.localStorage.setItem(this.profileKey, JSON.stringify(profile));
    } else {
      window.localStorage.removeItem(this.profileKey);
    }
    this.currentUserSubject.next(profile);
  }

  private decodeAccessTokenPayload(): Record<string, unknown> | null {
    const token = this.accessToken;
    if (!token) {
      return null;
    }
    const [, payload] = token.split('.');
    if (!payload) {
      return null;
    }
    try {
      if (typeof atob !== 'function') {
        return null;
      }
      const normalized = this.padBase64(
        payload.replace(/-/g, '+').replace(/_/g, '/')
      );
      const decoded = atob(normalized);
      return JSON.parse(decoded);
    } catch {
      return null;
    }
  }

  private padBase64(value: string): string {
    const remainder = value.length % 4;
    if (!remainder) {
      return value;
    }
    return value.padEnd(value.length + (4 - remainder), '=');
  }

  private buildUrl(path: string): string {
    const cleaned = path.startsWith('/') ? path : `/${path}`;
    return `${this.apiBase}${cleaned}`;
  }

  constructor() {
    if (this.userId && !this.currentUserSubject.value) {
      this.loadCurrentUser().subscribe();
    }
  }
}
