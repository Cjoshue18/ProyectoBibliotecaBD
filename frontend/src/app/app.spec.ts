import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { App } from './app';
import { AuthService } from './core/services/auth.service';

describe('App', () => {
  beforeEach(async () => {
    sessionStorage.clear();
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideRouter([]), provideHttpClient()],
    }).compileComponents();
  });

  it('should create the app', () => {
    const fixture = TestBed.createComponent(App);
    expect(fixture.componentInstance).toBeTruthy();
  });

  it('should render public URP header without portal menus or search bar', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const compiled = fixture.nativeElement as HTMLElement;

    expect(compiled.querySelector('.brand-title')?.textContent).toContain('Biblioteca URP');
    const navTexts = Array.from(compiled.querySelectorAll('header nav a')).map((a) =>
      a.textContent?.trim(),
    );
    expect(navTexts).toEqual(['Inicio', 'Catálogo', 'Sobre la Biblioteca', 'Iniciar Sesión']);
    expect(compiled.querySelector('header input')).toBeNull();
  });

  it('should clear session on cerrarSesion', () => {
    sessionStorage.setItem(
      'biblioteca_urp_session',
      JSON.stringify({ rol: 'Alumno', idLector: 1, nombreCompleto: 'Test', estadoLector: 'Activo' }),
    );
    const fixture = TestBed.createComponent(App);
    const auth = TestBed.inject(AuthService);
    expect(auth.esLector()).toBe(true);

    fixture.componentInstance.cerrarSesion();
    expect(auth.session()).toBeNull();
  });
});
