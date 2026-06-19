import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';

export interface LoginRequest {
  email: string;
  password: string;
}

export interface LoginResponse {
  token: string;
  email: string;
  displayName: string | null;
  expiresAt: string;
}

export interface DashboardStats {
  totalShops: number;
  draftShops: number;
  previewReadyShops: number;
  liveShops: number;
  failedDeployments: number;
  recentlyUpdatedShops: number;
}

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiUrl;

  login(request: LoginRequest): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(`${this.baseUrl}/auth/login`, request).pipe(
      tap((response) => {
        localStorage.setItem('selora_token', response.token);
        localStorage.setItem('selora_user', JSON.stringify({ email: response.email, displayName: response.displayName }));
      }),
    );
  }

  getDashboardStats(): Observable<DashboardStats> {
    return this.http.get<DashboardStats>(`${this.baseUrl}/dashboard/stats`);
  }

  logout(): void {
    localStorage.removeItem('selora_token');
    localStorage.removeItem('selora_user');
  }

  getToken(): string | null {
    return localStorage.getItem('selora_token');
  }

  isAuthenticated(): boolean {
    return !!this.getToken();
  }
}
