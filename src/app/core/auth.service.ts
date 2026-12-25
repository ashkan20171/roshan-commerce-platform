import { Injectable, computed, signal, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, tap } from 'rxjs';

export interface AuthUser { id: number; fullName: string; email: string; role: string; }
export interface AuthResponse { accessToken: string; expiresAtUtc: string; user: AuthUser; }
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly tokenKey = 'roshan-access-token';
  private readonly userKey = 'roshan-auth-user';
  private readonly userState = signal<AuthUser | null>(this.readUser());
  readonly user = this.userState.asReadonly();
  readonly isAuthenticated = computed(() => !!this.userState() && !!this.readToken());
  get token(): string | null { return this.readToken(); }

  login(email: string, password: string): Observable<AuthResponse> {
    return this.http.post<AuthResponse>('/api/auth/login', { email, password }).pipe(tap(x => this.save(x)));
  }
  register(fullName: string, email: string, password: string): Observable<AuthResponse> {
    return this.http.post<AuthResponse>('/api/auth/register', { fullName, email, password }).pipe(tap(x => this.save(x)));
  }
  logout(): void {
    try {
      sessionStorage.removeItem(this.tokenKey);
      sessionStorage.removeItem(this.userKey);
    } catch { /* Session storage may be disabled by the browser. */ }
    this.userState.set(null);
  }
  private save(response: AuthResponse): void {
    sessionStorage.setItem(this.tokenKey, response.accessToken);
    sessionStorage.setItem(this.userKey, JSON.stringify(response.user));
    this.userState.set(response.user);
  }
  private readToken(): string | null {
    try { return sessionStorage.getItem(this.tokenKey); } catch { return null; }
  }
  private readUser(): AuthUser | null {
    try {
      const raw = sessionStorage.getItem(this.userKey);
      return raw ? JSON.parse(raw) as AuthUser : null;
    } catch { return null; }
  }
}
