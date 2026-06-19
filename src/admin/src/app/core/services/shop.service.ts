import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  CreateShopRequest,
  ShopDetail,
  ShopListItem,
  SlugValidationResult,
  Theme,
  UpdateShopRequest,
} from '../models/shop.model';

@Injectable({ providedIn: 'root' })
export class ShopService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/shops`;

  getShops(): Observable<ShopListItem[]> {
    return this.http.get<ShopListItem[]>(this.baseUrl);
  }

  getShop(id: string): Observable<ShopDetail> {
    return this.http.get<ShopDetail>(`${this.baseUrl}/${id}`);
  }

  createShop(request: CreateShopRequest): Observable<ShopDetail> {
    return this.http.post<ShopDetail>(this.baseUrl, request);
  }

  updateShop(id: string, request: UpdateShopRequest): Observable<ShopDetail> {
    return this.http.put<ShopDetail>(`${this.baseUrl}/${id}`, request);
  }

  archiveShop(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }

  validateSlug(slug: string, excludeShopId?: string): Observable<SlugValidationResult> {
    return this.http.post<SlugValidationResult>(`${this.baseUrl}/validate-slug`, {
      slug,
      excludeShopId: excludeShopId ?? null,
    });
  }
}

@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/themes`;

  getThemes(): Observable<Theme[]> {
    return this.http.get<Theme[]>(this.baseUrl);
  }

  getThemeManifest(themeId: string): Observable<import('../models/branding.model').ThemeManifest> {
    return this.http.get<import('../models/branding.model').ThemeManifest>(`${this.baseUrl}/${themeId}/manifest`);
  }
}
