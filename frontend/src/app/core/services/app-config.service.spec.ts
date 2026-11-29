import { TestBed } from '@angular/core/testing';
import { AppConfigService } from './app-config.service';

describe('AppConfigService', () => {
  it('mantiene el apiUrl por defecto si config.json no responde ok', async () => {
    TestBed.configureTestingModule({});
    const service = TestBed.inject(AppConfigService);
    const originalFetch = globalThis.fetch;
    globalThis.fetch = async () => new Response(null, { status: 404 });

    try {
      await service.load();
      expect(service.apiUrl).toBe('http://localhost:5186/api');
    } finally {
      globalThis.fetch = originalFetch;
    }
  });

  it('normaliza barras finales al cargar apiUrl desde config.json', async () => {
    TestBed.configureTestingModule({});
    const service = TestBed.inject(AppConfigService);
    const originalFetch = globalThis.fetch;
    globalThis.fetch = async () =>
      new Response(JSON.stringify({ apiUrl: 'https://api.ejemplo.test/api/' }), { status: 200 });

    try {
      await service.load();
      expect(service.apiUrl).toBe('https://api.ejemplo.test/api');
    } finally {
      globalThis.fetch = originalFetch;
    }
  });
});
