import { Injectable, computed, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  AuthResponseDto,
  LoginRequestDto,
  RegisterRequestDto,
  UserDto,
} from '../models/api.models';
import { PublicStatsService } from './public-stats.service';

const TOKEN_KEY = 'bl_auth_token';
const USER_KEY = 'bl_auth_user';
const EXPIRES_KEY = 'bl_auth_expires';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly publicStats = inject(PublicStatsService);
  private readonly apiBase = environment.apiBaseUrl;

  private readonly tokenSignal = signal<string | null>(null);
  private readonly userSignal = signal<UserDto | null>(null);

  readonly token = this.tokenSignal.asReadonly();
  readonly currentUser = this.userSignal.asReadonly();
  readonly isAuthenticated = computed(() => Boolean(this.tokenSignal()));

  constructor() {
    this.hydrateFromStorage();
  }

  login(payload: LoginRequestDto): Observable<AuthResponseDto> {
    return this.http.post<AuthResponseDto>(`${this.apiBase}/auth/login`, payload).pipe(
      tap((response) => {
        this.setSession(response);
        this.publicStats.refresh();
      }),
    );
  }

  register(payload: RegisterRequestDto): Observable<AuthResponseDto> {
    return this.http.post<AuthResponseDto>(`${this.apiBase}/auth/register`, payload).pipe(
      tap((response) => {
        this.setSession(response);
        this.publicStats.refresh();
      }),
    );
  }

  fetchCurrentUser(): Observable<UserDto> {
    return this.http.get<UserDto>(`${this.apiBase}/users/me`).pipe(
      tap((user) => {
        this.userSignal.set(user);
        this.safeSetStorage(USER_KEY, JSON.stringify(user));
      }),
    );
  }

  hasValidSession(): boolean {
    const storedToken = this.safeGetStorage(TOKEN_KEY);
    const expiresAt = this.safeGetStorage(EXPIRES_KEY);

    if (!storedToken) {
      if (this.tokenSignal() !== null) {
        this.clearSessionState();
      }
      return false;
    }

    if (expiresAt) {
      const expiryMs = Date.parse(expiresAt);
      if (!Number.isNaN(expiryMs) && expiryMs <= Date.now()) {
        this.clearSessionState();
        return false;
      }
    }

    if (this.tokenSignal() !== storedToken) {
      this.tokenSignal.set(storedToken);
    }

    return true;
  }

  getToken(): string | null {
    return this.hasValidSession() ? this.tokenSignal() : null;
  }

  logout(): void {
    this.clearSessionState();
    void this.router.navigate(['/login']);
  }

  handleUnauthorized(): void {
    this.clearSessionState();
    void this.router.navigate(['/login']);
  }

  private setSession(response: AuthResponseDto): void {
    this.tokenSignal.set(response.token);
    this.userSignal.set(response.user);
    this.safeSetStorage(TOKEN_KEY, response.token);
    this.safeSetStorage(USER_KEY, JSON.stringify(response.user));
    this.safeSetStorage(EXPIRES_KEY, response.expiresAtUtc);
  }

  private hydrateFromStorage(): void {
    const storedToken = this.safeGetStorage(TOKEN_KEY);
    const storedUserRaw = this.safeGetStorage(USER_KEY);
    const expiresAt = this.safeGetStorage(EXPIRES_KEY);

    if (!storedToken) {
      return;
    }

    if (expiresAt) {
      const expiryMs = Date.parse(expiresAt);
      if (!Number.isNaN(expiryMs) && expiryMs <= Date.now()) {
        this.clearSessionState();
        return;
      }
    }

    this.tokenSignal.set(storedToken);
    if (storedUserRaw) {
      try {
        const parsed = JSON.parse(storedUserRaw) as UserDto;
        this.userSignal.set(parsed);
      } catch {
        this.safeRemoveStorage(USER_KEY);
      }
    }
  }

  private clearSessionState(): void {
    this.tokenSignal.set(null);
    this.userSignal.set(null);
    this.safeRemoveStorage(TOKEN_KEY);
    this.safeRemoveStorage(USER_KEY);
    this.safeRemoveStorage(EXPIRES_KEY);
  }

  private safeGetStorage(key: string): string | null {
    try {
      return localStorage.getItem(key);
    } catch {
      return null;
    }
  }

  private safeSetStorage(key: string, value: string): void {
    try {
      localStorage.setItem(key, value);
    } catch {
      // Ignore storage quota / privacy mode errors
    }
  }

  private safeRemoveStorage(key: string): void {
    try {
      localStorage.removeItem(key);
    } catch {
      // Ignore storage errors
    }
  }
}
