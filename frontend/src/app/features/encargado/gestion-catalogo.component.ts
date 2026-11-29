import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatDialog } from '@angular/material/dialog';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatTableModule } from '@angular/material/table';
import { Router } from '@angular/router';
import { forkJoin } from 'rxjs';
import {
  AutorDto,
  EditorialDto,
  FacultadDto,
  LibroCatalogoDto,
  extraerMensajeError,
} from '../../core/models/biblioteca.models';
import { CatalogoApiService } from '../../core/services/catalogo-api.service';
import { obtenerAutoresTexto, paginarLista } from '../../shared/utils/catalogo.helpers';
import {
  CrearLibroDialogComponent,
  CrearLibroDialogResult,
} from './crear-libro-dialog.component';

interface EjemplarGestionRow {
  idLibro: number;
  titulo: string;
  autores: string;
  isbn: string;
  numeroCopia: number;
  nombreFacultad: string;
  tipoEstadoFisico: string;
  disponible: boolean;
}

const TRANSICIONES_ESTADO: Record<string, string[]> = {
  Bueno: ['Regular', 'Dañado'],
  Regular: ['Dañado'],
  Dañado: ['En Reparacion'],
  'En Reparacion': ['Bueno', 'Regular'],
};

@Component({
  selector: 'app-gestion-catalogo',
  imports: [FormsModule, MatTableModule, MatPaginatorModule],
  templateUrl: './gestion-catalogo.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class GestionCatalogoComponent implements OnInit {
  private readonly catalogoApi = inject(CatalogoApiService);
  private readonly dialog = inject(MatDialog);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  readonly libros = signal<LibroCatalogoDto[]>([]);
  readonly autores = signal<AutorDto[]>([]);
  readonly editoriales = signal<EditorialDto[]>([]);
  readonly facultades = signal<FacultadDto[]>([]);

  readonly busqueda = signal('');
  readonly pageIndex = signal(0);
  readonly pageSize = signal(6);

  readonly editandoLibro = signal<{ idLibro: number; titulo: string } | null>(null);
  readonly editandoEdicion = signal<{ isbn: string; numeroEdicion: number; anioPublicacion: number; idEditorial: number } | null>(null);
  readonly trasladandoEjemplar = signal<EjemplarGestionRow | null>(null);
  trasladoIdFacultad = 0;
  readonly mostrarExtra = signal<'none' | 'edicion' | 'ejemplar'>('none');

  // Form nueva edición / nuevo ejemplar
  edIdLibro = 0;
  edIsbn = '';
  edNumero = 1;
  edAnio = new Date().getFullYear();
  edIdEditorial = 0;

  ejIsbn = '';
  ejNumeroCopia = 1;
  ejIdFacultad = 0;

  readonly cargando = signal(true);
  readonly procesando = signal(false);
  readonly feedbackExito = signal('');
  readonly feedbackError = signal('');

  readonly columnas = ['libro', 'isbnCopia', 'nombreFacultad', 'estado', 'acciones'];

  readonly filas = computed<EjemplarGestionRow[]>(() => {
    const q = this.busqueda().trim().toLowerCase();
    const out: EjemplarGestionRow[] = [];

    for (const libro of this.libros()) {
      const autoresTxt = obtenerAutoresTexto(libro);
      for (const ed of libro.ediciones) {
        for (const ej of ed.ejemplares) {
          if (
            q &&
            !libro.titulo.toLowerCase().includes(q) &&
            !autoresTxt.toLowerCase().includes(q) &&
            !ed.isbn.toLowerCase().includes(q)
          ) {
            continue;
          }
          out.push({
            idLibro: libro.idLibro,
            titulo: libro.titulo,
            autores: autoresTxt,
            isbn: ed.isbn,
            numeroCopia: ej.numeroCopia,
            nombreFacultad: ej.nombreFacultad,
            tipoEstadoFisico: ej.tipoEstadoFisico,
            disponible: ej.disponible,
          });
        }
      }
    }
    return out;
  });

  readonly paginadas = computed(() =>
    paginarLista(this.filas(), this.pageIndex(), this.pageSize()),
  );

  readonly edicionesPlanas = computed(() =>
    this.libros().flatMap((l) =>
      l.ediciones.map((ed) => ({ isbn: ed.isbn, label: `${l.titulo} — ISBN ${ed.isbn}` })),
    ),
  );

  ngOnInit(): void {
    this.cargar();
  }

  cargar(): void {
    this.cargando.set(true);
    forkJoin({
      libros: this.catalogoApi.listarLibros(),
      autores: this.catalogoApi.listarAutores(),
      editoriales: this.catalogoApi.listarEditoriales(),
      facultades: this.catalogoApi.listarFacultades(),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
      next: ({ libros, autores, editoriales, facultades }) => {
        this.libros.set(libros);
        this.autores.set(autores);
        this.editoriales.set(editoriales);
        this.facultades.set(facultades);
        if (libros.length && !this.edIdLibro) this.edIdLibro = libros[0].idLibro;
        if (editoriales.length && !this.edIdEditorial) this.edIdEditorial = editoriales[0].idEditorial;
        if (facultades.length && !facultades.some((f) => f.idFacultad === this.ejIdFacultad)) {
          this.ejIdFacultad = facultades[0].idFacultad;
        }
        if (!this.ejIsbn && this.edicionesPlanas().length) {
          this.ejIsbn = this.edicionesPlanas()[0].isbn;
        }
        this.cargando.set(false);
      },
      error: (err) => {
        this.feedbackError.set(extraerMensajeError(err));
        this.cargando.set(false);
      },
    });
  }

  onBusquedaChange(val: string): void {
    this.busqueda.set(val);
    this.pageIndex.set(0);
  }

  transicionesDisponibles(estadoActual: string): string[] {
    return TRANSICIONES_ESTADO[estadoActual] ?? [];
  }

  abrirCrearLibro(): void {
    const ref = this.dialog.open<
      CrearLibroDialogComponent,
      { autores: AutorDto[] },
      CrearLibroDialogResult
    >(CrearLibroDialogComponent, {
      data: { autores: this.autores() },
      width: '620px',
      maxWidth: '95vw',
    });

    ref
      .afterClosed()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((res) => {
      if (res?.irAAutores) {
        this.router.navigate(['/encargado/autores-editoriales']);
        return;
      }
      if (res?.creado) {
        this.feedbackExito.set('Libro creado correctamente. Puedes agregarle una edición y copias.');
        this.cargar();
      }
    });
  }

  iniciarEdicionTitulo(row: EjemplarGestionRow): void {
    this.editandoLibro.set({ idLibro: row.idLibro, titulo: row.titulo });
    this.feedbackError.set('');
  }

  actualizarTituloEdicion(titulo: string): void {
    this.editandoLibro.update((e) => (e ? { ...e, titulo } : null));
  }

  guardarTitulo(): void {
    const edit = this.editandoLibro();
    const titulo = edit?.titulo.trim() ?? '';
    if (!edit || !titulo) {
      this.feedbackError.set('Ingresa un título válido para el libro.');
      return;
    }

    this.procesando.set(true);
    this.feedbackError.set('');
    this.catalogoApi
      .actualizarLibro(edit.idLibro, titulo)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
      next: () => {
        this.procesando.set(false);
        this.feedbackExito.set(`Título actualizado a '${titulo}'.`);
        this.editandoLibro.set(null);
        this.cargar();
      },
      error: (err) => {
        this.procesando.set(false);
        this.feedbackError.set(extraerMensajeError(err));
      },
    });
  }

  cambiarEstado(row: EjemplarGestionRow, nuevoEstado: string): void {
    this.procesando.set(true);
    this.feedbackExito.set('');
    this.feedbackError.set('');

    this.catalogoApi
      .cambiarEstadoEjemplar(row.isbn, row.numeroCopia, nuevoEstado)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
      next: () => {
        this.procesando.set(false);
        this.feedbackExito.set(
          `Ejemplar ${row.isbn} (#${row.numeroCopia}) pasó a '${nuevoEstado}'.`,
        );
        this.cargar();
      },
      error: (err) => {
        this.procesando.set(false);
        this.feedbackError.set(extraerMensajeError(err));
      },
    });
  }

  iniciarTraslado(row: EjemplarGestionRow): void {
    this.trasladandoEjemplar.set(row);
    const actual = this.facultades().find((f) => f.nombreFacultad === row.nombreFacultad);
    this.trasladoIdFacultad = actual?.idFacultad ?? (this.facultades()[0]?.idFacultad || 0);
    this.feedbackExito.set('');
    this.feedbackError.set('');
  }

  guardarTraslado(): void {
    const row = this.trasladandoEjemplar();
    if (!row || !this.trasladoIdFacultad) return;

    this.procesando.set(true);
    this.feedbackExito.set('');
    this.feedbackError.set('');

    this.catalogoApi
      .trasladarEjemplar(row.isbn, row.numeroCopia, Number(this.trasladoIdFacultad))
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.procesando.set(false);
          this.feedbackExito.set(`Ejemplar ${row.isbn} (#${row.numeroCopia}) trasladado.`);
          this.trasladandoEjemplar.set(null);
          this.cargar();
        },
        error: (err) => {
          this.procesando.set(false);
          this.feedbackError.set(extraerMensajeError(err));
        },
      });
  }

  iniciarEdicionEdicion(row: EjemplarGestionRow): void {
    const libro = this.libros().find((l) => l.idLibro === row.idLibro);
    const ed = libro?.ediciones.find((e) => e.isbn === row.isbn);
    if (!ed) return;
    this.editandoEdicion.set({
      isbn: ed.isbn,
      numeroEdicion: ed.numeroEdicion,
      anioPublicacion: ed.anioPublicacion,
      idEditorial: ed.idEditorial,
    });
    this.feedbackExito.set('');
    this.feedbackError.set('');
  }

  guardarEdicionEdicion(): void {
    const ed = this.editandoEdicion();
    if (!ed || ed.numeroEdicion < 1 || ed.anioPublicacion < 1900 || !ed.idEditorial) {
      this.feedbackError.set('Completa los datos válidos de la edición.');
      return;
    }
    this.procesando.set(true);
    this.catalogoApi
      .actualizarEdicion(ed.isbn, {
        numeroEdicion: Number(ed.numeroEdicion),
        anioPublicacion: Number(ed.anioPublicacion),
        idEditorial: Number(ed.idEditorial),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.procesando.set(false);
          this.feedbackExito.set(`Edición ISBN ${ed.isbn} actualizada.`);
          this.editandoEdicion.set(null);
          this.cargar();
        },
        error: (err) => {
          this.procesando.set(false);
          this.feedbackError.set(extraerMensajeError(err));
        },
      });
  }

  registrarEdicion(): void {
    const isbn = this.edIsbn.trim();
    if (!isbn || !this.edIdLibro || !this.edIdEditorial || this.edNumero < 1 || this.edAnio < 1900) {
      this.feedbackError.set('Completa los datos válidos de la edición (ISBN, libro, editorial, número y año).');
      return;
    }

    this.procesando.set(true);
    this.feedbackExito.set('');
    this.feedbackError.set('');

    this.catalogoApi
      .crearEdicion({
        isbn,
        numeroEdicion: Number(this.edNumero),
        anioPublicacion: Number(this.edAnio),
        idEditorial: Number(this.edIdEditorial),
        idLibro: Number(this.edIdLibro),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.procesando.set(false);
          this.feedbackExito.set(`Edición ISBN ${isbn} registrada.`);
          this.ejIsbn = isbn;
          this.edIsbn = '';
          this.mostrarExtra.set('none');
          this.cargar();
        },
        error: (err) => {
          this.procesando.set(false);
          this.feedbackError.set(extraerMensajeError(err));
        },
      });
  }

  registrarEjemplar(): void {
    if (!this.ejIsbn || this.ejNumeroCopia < 1 || !this.ejIdFacultad) {
      this.feedbackError.set('Selecciona una edición, número de copia válido y facultad.');
      return;
    }

    this.procesando.set(true);
    this.feedbackExito.set('');
    this.feedbackError.set('');

    this.catalogoApi
      .crearEjemplar({
        isbn: this.ejIsbn,
        numeroCopia: Number(this.ejNumeroCopia),
        idFacultad: Number(this.ejIdFacultad),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.procesando.set(false);
          this.feedbackExito.set(
            `Copia #${this.ejNumeroCopia} del ISBN ${this.ejIsbn} registrada.`,
          );
          this.mostrarExtra.set('none');
          this.cargar();
        },
        error: (err) => {
          this.procesando.set(false);
          this.feedbackError.set(extraerMensajeError(err));
        },
      });
  }

  onPageChange(e: PageEvent): void {
    this.pageIndex.set(e.pageIndex);
    this.pageSize.set(e.pageSize);
  }
}
