import { Injectable, computed, signal } from '@angular/core';

export type UserRole = 'Customer' | 'Admin';

export interface UserSession {
  userId: string;
  email: string;
  role: UserRole;
  accessToken: string;
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly _session = signal<UserSession | null>(null);

  readonly session = this._session.asReadonly();
  readonly isAuthenticated = computed(() => this._session() !== null);
  readonly isAdmin = computed(() => this._session()?.role === 'Admin');

  loginDemo(role: UserRole): void {
    this._session.set({
      userId: role === 'Admin' ? '11111111-1111-1111-1111-111111111111' : '22222222-2222-2222-2222-222222222222',
      email: role === 'Admin' ? 'admin@aegispay.dev' : 'customer@aegispay.dev',
      role,
      accessToken: `demo-${role.toLowerCase()}-jwt-token`
    });
  }

  logout(): void {
    this._session.set(null);
  }
}
