import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Deployment, PreviewUrlResponse } from '../models/deployment.model';

@Injectable({ providedIn: 'root' })
export class DeploymentService {
  private readonly http = inject(HttpClient);

  private baseUrl(shopId: string) {
    return `${environment.apiUrl}/shops/${shopId}/deployments`;
  }

  getDeployments(shopId: string): Observable<Deployment[]> {
    return this.http.get<Deployment[]>(this.baseUrl(shopId));
  }

  getPreviewUrl(shopId: string): Observable<PreviewUrlResponse> {
    return this.http.get<PreviewUrlResponse>(`${this.baseUrl(shopId)}/preview-url`);
  }

  generatePreview(shopId: string): Observable<Deployment> {
    return this.http.post<Deployment>(`${this.baseUrl(shopId)}/generate-preview`, {});
  }

  approve(shopId: string, deploymentId: string): Observable<Deployment> {
    return this.http.post<Deployment>(`${this.baseUrl(shopId)}/${deploymentId}/approve`, {});
  }

  publish(shopId: string, deploymentId: string): Observable<Deployment> {
    return this.http.post<Deployment>(`${this.baseUrl(shopId)}/${deploymentId}/publish`, {});
  }

  rollback(shopId: string, deploymentId: string): Observable<Deployment> {
    return this.http.post<Deployment>(`${this.baseUrl(shopId)}/${deploymentId}/rollback`, {});
  }
}
