import { Injectable, inject } from '@angular/core';
import { Router } from '@angular/router';
import { BehaviorSubject, Observable, map, tap } from 'rxjs';
import { ApiService } from './api.service';
import { AuthResponse, LoginRequest, RegisterRequest } from '../models/api.models';

const SESSION_KEY = 'massage.session';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);
  private readonly sessionSubject = new BehaviorSubject<AuthResponse | null>(this.readSession());
  private logoutTimer: ReturnType<typeof setTimeout> | null = null;

  readonly session$ = this.sessionSubject.asObservable();
  readonly isMasseur$ = this.session$.pipe(map((session) => session?.role === 'masseur'));

  constructor() {
    this.scheduleExpiryLogout(this.sessionSubject.value);
  }

  get session(): AuthResponse | null {
    const session = this.sessionSubject.value;
    if (this.isExpired(session)) {
      this.expireSession();
      return null;
    }

    return session;
  }

  hasRole(role: AuthResponse['role']): boolean {
    return this.session?.role === role;
  }

  login(request: LoginRequest): Observable<AuthResponse> {
    return this.api.post<AuthResponse>('/auth/login', request).pipe(tap((session) => this.storeSession(session)));
  }

  register(request: RegisterRequest): Observable<AuthResponse> {
    return this.api.post<AuthResponse>('/auth/register', request).pipe(tap((session) => this.storeSession(session)));
  }

  logout(redirectToLogin = false): void {
    this.clearExpiryLogout();
    localStorage.removeItem(SESSION_KEY);
    this.sessionSubject.next(null);

    if (redirectToLogin && this.router.url !== '/login') {
      void this.router.navigateByUrl('/login');
    }
  }

  expireSession(): void {
    this.logout(this.shouldRedirectToLoginAfterSessionExpiry());
  }

  private storeSession(session: AuthResponse): void {
    localStorage.setItem(SESSION_KEY, JSON.stringify(session));
    this.sessionSubject.next(session);
    this.scheduleExpiryLogout(session);
  }

  private readSession(): AuthResponse | null {
    const raw = localStorage.getItem(SESSION_KEY);
    if (!raw) {
      return null;
    }

    try {
      const session = JSON.parse(raw) as AuthResponse;
      if (this.isExpired(session)) {
        localStorage.removeItem(SESSION_KEY);
        return null;
      }

      return session;
    } catch {
      localStorage.removeItem(SESSION_KEY);
      return null;
    }
  }

  private isExpired(session: AuthResponse | null): boolean {
    if (!session?.expiresAtUtc) {
      return true;
    }

    return new Date(session.expiresAtUtc).getTime() <= Date.now();
  }

  private scheduleExpiryLogout(session: AuthResponse | null): void {
    this.clearExpiryLogout();
    if (!session?.expiresAtUtc) {
      return;
    }

    const expiresInMs = new Date(session.expiresAtUtc).getTime() - Date.now();
    if (expiresInMs <= 0) {
      this.expireSession();
      return;
    }

    this.logoutTimer = setTimeout(() => this.expireSession(), expiresInMs);
  }

  private clearExpiryLogout(): void {
    if (this.logoutTimer) {
      clearTimeout(this.logoutTimer);
      this.logoutTimer = null;
    }
  }

  private shouldRedirectToLoginAfterSessionExpiry(): boolean {
    const path = this.router.url.split(/[?#]/)[0] || '/';
    return !['/', '/booking', '/login', '/register'].includes(path);
  }
}
