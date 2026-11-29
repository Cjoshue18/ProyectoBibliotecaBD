import { Injectable } from '@angular/core';
import { environment } from '../../../environments/environment';

@Injectable({ providedIn: 'root' })
export class AppConfigService {
  private _apiUrl = environment.apiUrl;

  get apiUrl(): string {
    return this._apiUrl;
  }

  async load(): Promise<void> {
    try {
      const res = await fetch('/config.json', { cache: 'no-store' });
      if (!res.ok) return;
      const data = (await res.json()) as { apiUrl?: string };
      if (data?.apiUrl?.trim()) {
        this._apiUrl = data.apiUrl.trim().replace(/\/+$/, '');
      }
    } catch {
      // Mantiene environment.apiUrl como respaldo en pruebas o desarrollo sin config.json
    }
  }
}
