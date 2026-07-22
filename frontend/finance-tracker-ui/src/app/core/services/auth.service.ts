import { Injectable, signal, computed } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { tap } from 'rxjs/operators';
import { AuthResponse, LoginRequest, RegisterRequest, UserDto } from '../../models/auth.model';
import { environment } from '../../../environments/environment';

const ACCESS_KEY = 'accessToken';
const REFRESH_KEY = 'refreshToken';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly api = `${environment.apiUrl}/auth`;
  readonly currentUser = signal<UserDto | null>(this.loadUser());
  readonly isAuthenticated = computed(() => this.currentUser() !== null);

  constructor(private http: HttpClient, private router: Router) {}

  register(req: RegisterRequest) {
    return this.http.post<AuthResponse>(`${this.api}/register`, req).pipe(tap(r => this.storeAuth(r)));
  }

  login(req: LoginRequest) {
    return this.http.post<AuthResponse>(`${this.api}/login`, req).pipe(tap(r => this.storeAuth(r)));
  }

  refresh() {
    const token = sessionStorage.getItem(REFRESH_KEY);
    if (!token) return null;
    return this.http.post<AuthResponse>(`${this.api}/refresh`, { refreshToken: token }).pipe(tap(r => this.storeAuth(r)));
  }

  logout() {
    const token = sessionStorage.getItem(REFRESH_KEY);
    if (token) this.http.post(`${this.api}/logout`, { refreshToken: token }).subscribe({ error: () => {} });
    this.clearSession();
    this.router.navigate(['/auth/login']);
  }

  deleteAccount(password: string) {
    return this.http.request<void>('DELETE', `${this.api}/me`, { body: { password } });
  }

  clearSession() {
    sessionStorage.removeItem(ACCESS_KEY);
    sessionStorage.removeItem(REFRESH_KEY);
    this.currentUser.set(null);
  }

  get accessToken() { return sessionStorage.getItem(ACCESS_KEY); }
  get isLoggedIn() { return this.isAuthenticated(); }

  private storeAuth(r: AuthResponse) {
    sessionStorage.setItem(ACCESS_KEY, r.accessToken);
    sessionStorage.setItem(REFRESH_KEY, r.refreshToken);
    this.currentUser.set(r.user);
  }

  private loadUser(): UserDto | null {
    const token = sessionStorage.getItem(ACCESS_KEY);
    if (!token) return null;
    try {
      const parts = token.split('.');
      if (parts.length !== 3) return null;
      const payload = JSON.parse(atob(parts[1]));
      const exp = payload.exp as number | undefined;
      if (typeof exp === 'number' && Date.now() >= exp * 1000) {
        sessionStorage.removeItem(ACCESS_KEY);
        sessionStorage.removeItem(REFRESH_KEY);
        return null;
      }
      return {
        id:       payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'],
        name:     payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name'],
        email:    payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress'],
        username: payload['username'] ?? null
      };
    } catch {
      sessionStorage.removeItem(ACCESS_KEY);
      sessionStorage.removeItem(REFRESH_KEY);
      return null;
    }
  }
}
