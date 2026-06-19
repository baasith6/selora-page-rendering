import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { PreviewDraftResult, ShopBranding, UpdateShopBrandingRequest } from '../models/branding.model';

@Injectable({ providedIn: 'root' })
export class BrandingService {
  private readonly http = inject(HttpClient);

  getBranding(shopId: string): Observable<ShopBranding> {
    return this.http.get<ShopBranding>(`${environment.apiUrl}/shops/${shopId}/branding`);
  }

  updateBranding(shopId: string, request: UpdateShopBrandingRequest): Observable<ShopBranding> {
    return this.http.put<ShopBranding>(`${environment.apiUrl}/shops/${shopId}/branding`, request);
  }

  previewDraft(shopId: string): Observable<PreviewDraftResult> {
    return this.http.post<PreviewDraftResult>(`${environment.apiUrl}/shops/${shopId}/site/preview-draft`, {});
  }
}
