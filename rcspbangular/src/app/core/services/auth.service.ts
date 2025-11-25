import { HttpClient } from '@angular/common/http';
import { isPlatformBrowser } from '@angular/common';
import { Injectable, PLATFORM_ID, REQUEST, inject } from '@angular/core';
import {
  BehaviorSubject,
  Observable,
  catchError,
  forkJoin,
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
import { RolePermissionsService } from './role-permissions.service';
import { UserRolesService } from './user-roles.service';
import { Permission } from '../models/permission.models';
import { UserPermission, UserProfile } from '../models/user.models';

type CookieHeaders = Headers | Record<string, string | string[] | undefined>;

type CookieAwareRequest = {
  headers?: CookieHeaders | null;
};

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly platformId = inject(PLATFORM_ID);
  private readonly request = inject(REQUEST, {
    optional: true,
  }) as CookieAwareRequest | null;
  private readonly http = inject(HttpClient);
  private readonly userService = inject(UserService);
  private readonly userRolesService = inject(UserRolesService);
  private readonly rolePermissionsService = inject(RolePermissionsService);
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

    return this.http
      .post<MessageResponse>(this.buildUrl('/auth/logout'), {})
      .pipe(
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
      switchMap((profile) => {
        if (!profile) {
          this.persistProfile(null);
          return of(null);
        }
        return this.enrichUserProfile(profile).pipe(
          tap((enriched) => this.persistProfile(enriched)),
          catchError(() => {
            this.persistProfile(profile);
            return of(profile);
          })
        );
      }),
      catchError(() => {
        this.persistProfile(null);
        return of(null);
      })
    );
  }

  private enrichUserProfile(profile: UserProfile): Observable<UserProfile> {
    return this.userRolesService.getRolesForUser(profile.id).pipe(
      switchMap((roles) => {
        const normalizedRoles = roles ?? [];
        const roleIds = normalizedRoles
          .map((role) => role.id)
          .filter((id): id is number => typeof id === 'number');

        if (!roleIds.length) {
          return of({
            ...profile,
            roles: normalizedRoles,
            permissions: this.mergePermissions(profile.permissions, []),
          });
        }

        return this.fetchPermissionsForRoles(roleIds).pipe(
          map((permissions) => ({
            ...profile,
            roles: normalizedRoles,
            permissions: this.mergePermissions(
              profile.permissions,
              permissions
            ),
          }))
        );
      }),
      catchError(() =>
        of({
          ...profile,
          roles: profile.roles ?? null,
          permissions: this.mergePermissions(profile.permissions, []),
        })
      )
    );
  }

  private fetchPermissionsForRoles(
    roleIds: number[]
  ): Observable<Permission[]> {
    if (!roleIds.length) {
      return of([]);
    }

    const requests = roleIds.map((roleId) =>
      this.rolePermissionsService
        .getPermissionsForRole(roleId)
        .pipe(catchError(() => of<Permission[]>([])))
    );

    return forkJoin(requests).pipe(
      map((collections) => {
        const unique = new Map<string, Permission>();
        for (const permissions of collections) {
          for (const permission of permissions ?? []) {
            const key = permission?.permissionKey?.toLowerCase();
            if (!key || unique.has(key)) {
              continue;
            }
            unique.set(key, permission);
          }
        }
        return Array.from(unique.values());
      })
    );
  }

  private mergePermissions(
    base: UserPermission[] | null | undefined,
    extras: Permission[]
  ): UserPermission[] {
    const seen = new Set<string>();
    const combined: UserPermission[] = [];

    const append = (permission: UserPermission | null | undefined) => {
      if (!permission) {
        return;
      }
      let key: string | null = null;
      if (typeof permission === 'string') {
        key = permission.toLowerCase();
      } else if (permission.permissionKey) {
        key = permission.permissionKey.toLowerCase();
      } else if (permission.id) {
        key = permission.id.toLowerCase();
      }

      if (key) {
        if (seen.has(key)) {
          return;
        }
        seen.add(key);
      }
      combined.push(permission);
    };

    base?.forEach((permission) => append(permission));
    extras?.forEach((permission) => append(permission));
    return combined;
  }

  private restoreTokens(): AuthTokens | null {
    return this.readFromPersistence<AuthTokens>(this.storageKey, {
      fromCookies: true,
    });
  }

  private persistTokens(tokens: AuthTokens | null): void {
    this.writeToPersistence(this.storageKey, tokens, { syncCookie: true });
    this.tokens$.next(tokens);
  }

  private restoreProfile(): UserProfile | null {
    return this.readFromPersistence<UserProfile>(this.profileKey);
  }

  private persistProfile(profile: UserProfile | null): void {
    this.writeToPersistence(this.profileKey, profile);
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

  private readFromPersistence<T>(
    key: string,
    options?: { fromCookies?: boolean }
  ): T | null {
    if (this.isBrowser()) {
      try {
        const raw = window.localStorage.getItem(key);
        return raw ? (JSON.parse(raw) as T) : null;
      } catch {
        return null;
      }
    }
    if (options?.fromCookies) {
      return this.readFromCookies<T>(key);
    }
    return null;
  }

  private writeToPersistence(
    key: string,
    value: unknown,
    options?: { syncCookie?: boolean }
  ): void {
    if (!this.isBrowser()) {
      return;
    }
    try {
      if (value != null) {
        window.localStorage.setItem(key, JSON.stringify(value));
      } else {
        window.localStorage.removeItem(key);
      }
    } catch {
      // localStorage can throw in private modes; ignore to avoid breaking auth flow
    }
    if (options?.syncCookie) {
      this.persistCookie(key, value);
    }
  }

  private persistCookie(key: string, value: unknown): void {
    if (typeof document === 'undefined') {
      return;
    }
    const serialized =
      value != null ? encodeURIComponent(JSON.stringify(value)) : '';
    const maxAge = value != null ? 60 * 60 * 24 * 7 : 0; // 7 days
    document.cookie = `${key}=${serialized}; Path=/; Max-Age=${maxAge}; SameSite=Lax`;
  }

  private readFromCookies<T>(key: string): T | null {
    const source =
      this.getCookieHeaderFromRequest() ??
      (typeof document !== 'undefined' ? document.cookie : '') ??
      '';
    if (!source) {
      return null;
    }
    const cookies = source.split(';');
    for (const cookie of cookies) {
      const [rawName, ...rest] = cookie.trim().split('=');
      if (!rawName) {
        continue;
      }
      if (rawName !== key) {
        continue;
      }
      const rawValue = rest.join('=');
      if (!rawValue) {
        return null;
      }
      try {
        const decoded = decodeURIComponent(rawValue);
        return decoded ? (JSON.parse(decoded) as T) : null;
      } catch {
        return null;
      }
    }
    return null;
  }

  private isBrowser(): boolean {
    return isPlatformBrowser(this.platformId);
  }

  private getCookieHeaderFromRequest(): string | null {
    const headers = this.request?.headers;
    if (!headers) {
      return null;
    }
    if (this.isFetchHeaders(headers)) {
      try {
        const value = headers.get('cookie');
        return value ?? null;
      } catch {
        return null;
      }
    }
    const normalizedHeaders = headers as Record<
      string,
      string | string[] | undefined
    >;
    const cookieValue =
      normalizedHeaders['cookie'] ??
      normalizedHeaders['Cookie'] ??
      normalizedHeaders['COOKIE'];
    if (Array.isArray(cookieValue)) {
      return cookieValue.join('; ');
    }
    return typeof cookieValue === 'string' ? cookieValue : null;
  }

  private isFetchHeaders(headers: CookieHeaders): headers is Headers {
    return typeof (headers as Headers).get === 'function';
  }

  constructor() {
    if (this.userId && !this.currentUserSubject.value) {
      this.loadCurrentUser().subscribe();
    }
  }
}
