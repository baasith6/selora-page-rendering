import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, shareReplay } from 'rxjs';
import { environment } from '../../../environments/environment';
import { PlatformSettings } from '../models/platform-settings.model';

@Injectable({ providedIn: 'root' })
export class PlatformSettingsService {
  private readonly http = inject(HttpClient);
  private cached$?: Observable<PlatformSettings>;

  getSettings(): Observable<PlatformSettings> {
    if (!this.cached$) {
      this.cached$ = this.http
        .get<PlatformSettings>(`${environment.apiUrl}/settings`)
        .pipe(shareReplay(1));
    }

    return this.cached$;
  }
}
