import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, RouterStateSnapshot, UrlTree, provideRouter } from '@angular/router';
import { encargadoGuard, lectorGuard } from './role.guard';

describe('roleGuard', () => {
  const dummyRoute = {} as ActivatedRouteSnapshot;
  const dummyState = {} as RouterStateSnapshot;

  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient()],
    });
  });

  it('lectorGuard redirects unauthenticated users to /login', () => {
    const result = TestBed.runInInjectionContext(() => lectorGuard(dummyRoute, dummyState));
    expect(result instanceof UrlTree).toBe(true);
    expect((result as UrlTree).toString()).toBe('/login');
  });

  it('lectorGuard allows Alumno and Docente sessions', () => {
    sessionStorage.setItem(
      'biblioteca_urp_session',
      JSON.stringify({ rol: 'Docente', idLector: 2, nombreCompleto: 'Docente URP', estadoLector: 'Activo' }),
    );
    const result = TestBed.runInInjectionContext(() => lectorGuard(dummyRoute, dummyState));
    expect(result).toBe(true);
  });

  it('encargadoGuard redirects Lector sessions to /admin', () => {
    sessionStorage.setItem(
      'biblioteca_urp_session',
      JSON.stringify({ rol: 'Alumno', idLector: 1, nombreCompleto: 'Alumno URP', estadoLector: 'Activo' }),
    );
    const result = TestBed.runInInjectionContext(() => encargadoGuard(dummyRoute, dummyState));
    expect(result instanceof UrlTree).toBe(true);
    expect((result as UrlTree).toString()).toBe('/admin');
  });

  it('encargadoGuard allows Encargado session', () => {
    sessionStorage.setItem(
      'biblioteca_urp_session',
      JSON.stringify({ rol: 'Encargado', idLector: null, nombreCompleto: 'Encargado', estadoLector: null }),
    );
    const result = TestBed.runInInjectionContext(() => encargadoGuard(dummyRoute, dummyState));
    expect(result).toBe(true);
  });
});