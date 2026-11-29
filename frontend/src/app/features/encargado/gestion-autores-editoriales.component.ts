import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatTableModule } from '@angular/material/table';
import { forkJoin } from 'rxjs';
import { AutorDto, EditorialDto, FacultadDto, extraerMensajeError } from '../../core/models/biblioteca.models';
import { CatalogoApiService } from '../../core/services/catalogo-api.service';
import { paginarLista } from '../../shared/utils/catalogo.helpers';

@Component({
  selector: 'app-gestion-autores-editoriales',
  imports: [FormsModule, MatTableModule, MatPaginatorModule],
  templateUrl: './gestion-autores-editoriales.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class GestionAutoresEditorialesComponent implements OnInit {
  private readonly catalogoApi = inject(CatalogoApiService);
  private readonly destroyRef = inject(DestroyRef);

  readonly autores = signal<AutorDto[]>([]);
  readonly editoriales = signal<EditorialDto[]>([]);
  readonly facultades = signal<FacultadDto[]>([]);
  readonly nuevaFacultadNombre = signal('');

  readonly nuevoAutorNombre = signal('');
  readonly filtroAutores = signal('');
  readonly autorPageIndex = signal(0);

  readonly nuevaEdNombre = signal('');
  readonly nuevaEdPais = signal('');
  readonly filtroEditoriales = signal('');
  readonly edPageIndex = signal(0);

  readonly procesando = signal(false);
  readonly feedbackExito = signal('');
  readonly feedbackError = signal('');

  readonly colsAutores = ['idAutor', 'nombreAutor'];
  readonly colsEditoriales = ['idEditorial', 'nombreEditorial', 'paisOrigen'];
  readonly colsFacultades = ['idFacultad', 'nombreFacultad'];

  readonly autoresFiltrados = computed(() => {
    const q = this.filtroAutores().trim().toLowerCase();
    return this.autores().filter((a) => !q || a.nombreAutor.toLowerCase().includes(q));
  });

  readonly autoresPaginados = computed(() =>
    paginarLista(this.autoresFiltrados(), this.autorPageIndex(), 6),
  );

  readonly editorialesFiltradas = computed(() => {
    const q = this.filtroEditoriales().trim().toLowerCase();
    return this.editoriales().filter(
      (e) =>
        !q ||
        e.nombreEditorial.toLowerCase().includes(q) ||
        e.paisOrigen.toLowerCase().includes(q),
    );
  });

  readonly editorialesPaginadas = computed(() =>
    paginarLista(this.editorialesFiltradas(), this.edPageIndex(), 6),
  );

  ngOnInit(): void {
    this.cargar();
  }

  cargar(): void {
    forkJoin({
      autores: this.catalogoApi.listarAutores(),
      editoriales: this.catalogoApi.listarEditoriales(),
      facultades: this.catalogoApi.listarFacultades(),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ autores, editoriales, facultades }) => {
          this.autores.set(autores);
          this.editoriales.set(editoriales);
          this.facultades.set(facultades);
        },
        error: (err) => this.feedbackError.set(extraerMensajeError(err)),
      });
  }

  registrarAutor(): void {
    const nom = this.nuevoAutorNombre().trim();
    if (!nom) {
      this.feedbackError.set('Ingresa el nombre del autor.');
      return;
    }

    this.procesando.set(true);
    this.feedbackExito.set('');
    this.feedbackError.set('');
    this.catalogoApi
      .crearAutor(nom)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (a) => {
          this.procesando.set(false);
          this.feedbackExito.set(`Autor '${a.nombreAutor}' registrado.`);
          this.nuevoAutorNombre.set('');
          this.cargar();
        },
        error: (err) => {
          this.procesando.set(false);
          this.feedbackError.set(extraerMensajeError(err));
        },
      });
  }

  registrarEditorial(): void {
    const nom = this.nuevaEdNombre().trim();
    const pais = this.nuevaEdPais().trim();
    if (!nom || !pais) {
      this.feedbackError.set('Ingresa el nombre de la editorial y su país de origen.');
      return;
    }

    this.procesando.set(true);
    this.feedbackExito.set('');
    this.feedbackError.set('');
    this.catalogoApi
      .crearEditorial(nom, pais)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (ed) => {
          this.procesando.set(false);
          this.feedbackExito.set(`Editorial '${ed.nombreEditorial}' registrada.`);
          this.nuevaEdNombre.set('');
          this.nuevaEdPais.set('');
          this.cargar();
        },
        error: (err) => {
          this.procesando.set(false);
          this.feedbackError.set(extraerMensajeError(err));
        },
      });
  }

  onFiltroAutorChange(val: string): void {
    this.filtroAutores.set(val);
    this.autorPageIndex.set(0);
  }

  onFiltroEditorialChange(val: string): void {
    this.filtroEditoriales.set(val);
    this.edPageIndex.set(0);
  }

  onAutorPage(e: PageEvent): void {
    this.autorPageIndex.set(e.pageIndex);
  }

  onEdPage(e: PageEvent): void {
    this.edPageIndex.set(e.pageIndex);
  }

  registrarFacultad(): void {
    const nom = this.nuevaFacultadNombre().trim();
    if (!nom) {
      this.feedbackError.set('Ingresa el nombre de la facultad.');
      return;
    }

    this.procesando.set(true);
    this.feedbackExito.set('');
    this.feedbackError.set('');
    this.catalogoApi
      .crearFacultad(nom)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (f) => {
          this.procesando.set(false);
          this.feedbackExito.set(`Facultad '${f.nombreFacultad}' registrada.`);
          this.nuevaFacultadNombre.set('');
          this.cargar();
        },
        error: (err) => {
          this.procesando.set(false);
          this.feedbackError.set(extraerMensajeError(err));
        },
      });
  }
}
