import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { AppConfigService } from './app-config.service';
import { AutorDto, EditorialDto, FacultadDto, LibroCatalogoDto } from '../models/biblioteca.models';

@Injectable({ providedIn: 'root' })
export class CatalogoApiService {
  private readonly http = inject(HttpClient);
  private readonly config = inject(AppConfigService);

  private get base(): string {
    return `${this.config.apiUrl}/catalogo`;
  }

  listarFacultades(): Observable<FacultadDto[]> {
    return this.http.get<FacultadDto[]>(`${this.base}/facultades`);
  }

  crearFacultad(nombreFacultad: string): Observable<FacultadDto> {
    return this.http.post<FacultadDto>(`${this.base}/facultades`, { nombreFacultad });
  }

  actualizarFacultad(idFacultad: number, nombreFacultad: string): Observable<void> {
    return this.http.put<void>(`${this.base}/facultades/${idFacultad}`, { nombreFacultad });
  }

  listarEditoriales(): Observable<EditorialDto[]> {
    return this.http.get<EditorialDto[]>(`${this.base}/editoriales`);
  }

  crearEditorial(nombreEditorial: string, paisOrigen: string): Observable<EditorialDto> {
    return this.http.post<EditorialDto>(`${this.base}/editoriales`, { nombreEditorial, paisOrigen });
  }

  actualizarEditorial(idEditorial: number, nombreEditorial: string, paisOrigen: string): Observable<void> {
    return this.http.put<void>(`${this.base}/editoriales/${idEditorial}`, { nombreEditorial, paisOrigen });
  }

  listarAutores(): Observable<AutorDto[]> {
    return this.http.get<AutorDto[]>(`${this.base}/autores`);
  }

  crearAutor(nombreAutor: string): Observable<AutorDto> {
    return this.http.post<AutorDto>(`${this.base}/autores`, { nombreAutor });
  }

  actualizarAutor(idAutor: number, nombreAutor: string): Observable<void> {
    return this.http.put<void>(`${this.base}/autores/${idAutor}`, { nombreAutor });
  }

  listarLibros(q?: string): Observable<LibroCatalogoDto[]> {
    let params = new HttpParams();
    if (q?.trim()) params = params.set('q', q.trim());
    return this.http.get<LibroCatalogoDto[]>(`${this.base}/libros`, { params });
  }

  crearLibro(titulo: string, idsAutores: number[]): Observable<{ id?: number }> {
    return this.http.post<{ id?: number }>(`${this.base}/libros`, { titulo, idsAutores });
  }

  actualizarLibro(idLibro: number, titulo: string): Observable<void> {
    return this.http.put<void>(`${this.base}/libros/${idLibro}`, { titulo });
  }

  crearEdicion(payload: { isbn: string; numeroEdicion: number; anioPublicacion: number; idEditorial: number; idLibro: number }): Observable<void> {
    return this.http.post<void>(`${this.base}/ediciones`, payload);
  }

  actualizarEdicion(isbn: string, payload: { numeroEdicion: number; anioPublicacion: number; idEditorial: number }): Observable<void> {
    return this.http.put<void>(`${this.base}/ediciones/${encodeURIComponent(isbn)}`, payload);
  }

  crearEjemplar(payload: { isbn: string; numeroCopia: number; idFacultad: number }): Observable<void> {
    return this.http.post<void>(`${this.base}/ejemplares`, payload);
  }

  cambiarEstadoEjemplar(isbn: string, numeroCopia: number, nuevoEstado: string): Observable<{ tipoEstadoFisico: string }> {
    return this.http.patch<{ tipoEstadoFisico: string }>(
      `${this.base}/ejemplares/${encodeURIComponent(isbn)}/${numeroCopia}/estado`,
      { nuevoEstado }
    );
  }

  trasladarEjemplar(isbn: string, numeroCopia: number, idFacultad: number): Observable<void> {
    return this.http.patch<void>(
      `${this.base}/ejemplares/${encodeURIComponent(isbn)}/${numeroCopia}/facultad`,
      { idFacultad }
    );
  }
}
