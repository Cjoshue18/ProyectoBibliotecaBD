import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatDialog } from '@angular/material/dialog';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { ActivatedRoute } from '@angular/router';
import { forkJoin } from 'rxjs';
import { FacultadDto, LibroCatalogoDto, extraerMensajeError } from '../../core/models/biblioteca.models';
import { CatalogoApiService } from '../../core/services/catalogo-api.service';
import { FichaLibroDialogComponent } from '../../shared/components/ficha-libro-dialog/ficha-libro-dialog.component';
import { LibroCard3dComponent } from '../../shared/components/libro-card-3d/libro-card-3d.component';
import {
  contarEjemplaresLibro,
  obtenerAutoresTexto,
  paginarLista,
} from '../../shared/utils/catalogo.helpers';

@Component({
  selector: 'app-catalogo',
  imports: [FormsModule, MatCheckboxModule, MatPaginatorModule, LibroCard3dComponent],
  templateUrl: './catalogo.component.html',
  styleUrl: './catalogo.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CatalogoComponent implements OnInit {
  private readonly catalogoApi = inject(CatalogoApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly dialog = inject(MatDialog);
  private readonly destroyRef = inject(DestroyRef);

  readonly libros = signal<LibroCatalogoDto[]>([]);
  readonly facultades = signal<FacultadDto[]>([]);
  readonly busqueda = signal('');
  readonly soloDisponibles = signal(false);
  readonly facultadesSeleccionadas = signal<Set<number>>(new Set());
  readonly pageIndex = signal(0);
  readonly pageSize = signal(6);
  readonly cargando = signal(true);
  readonly errorCarga = signal('');

  readonly filtrados = computed(() => {
    const q = this.busqueda().trim().toLowerCase();
    const soloDisp = this.soloDisponibles();
    const facs = this.facultadesSeleccionadas();

    return this.libros().filter((libro) => {
      if (q) {
        const matchTitulo = libro.titulo.toLowerCase().includes(q);
        const matchAutor = obtenerAutoresTexto(libro).toLowerCase().includes(q);
        const matchIsbn = libro.ediciones.some((ed) => ed.isbn.toLowerCase().includes(q));
        if (!matchTitulo && !matchAutor && !matchIsbn) return false;
      }

      if (soloDisp && contarEjemplaresLibro(libro).disponibles === 0) {
        return false;
      }

      if (facs.size > 0) {
        const tieneFacultad = libro.ediciones.some((ed) =>
          ed.ejemplares.some((ej) => facs.has(ej.idFacultad)),
        );
        if (!tieneFacultad) return false;
      }

      return true;
    });
  });

  readonly paginados = computed(() =>
    paginarLista(this.filtrados(), this.pageIndex(), this.pageSize()),
  );

  ngOnInit(): void {
    this.route.queryParams.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      this.busqueda.set(params['q'] !== undefined ? String(params['q']) : '');
      const idFac = params['facultad'] ? Number(params['facultad']) : NaN;
      this.facultadesSeleccionadas.set(
        !Number.isNaN(idFac) && idFac > 0 ? new Set([idFac]) : new Set(),
      );
      this.pageIndex.set(0);
    });

    this.cargando.set(true);
    this.errorCarga.set('');
    forkJoin({
      libros: this.catalogoApi.listarLibros(),
      facultades: this.catalogoApi.listarFacultades(),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ libros, facultades }) => {
          this.libros.set(libros);
          this.facultades.set(facultades);
          this.cargando.set(false);
        },
        error: (err) => {
          this.errorCarga.set(extraerMensajeError(err));
          this.cargando.set(false);
        },
      });
  }

  onBusquedaChange(valor: string): void {
    this.busqueda.set(valor);
    this.pageIndex.set(0);
  }

  onSoloDisponiblesChange(checked: boolean): void {
    this.soloDisponibles.set(checked);
    this.pageIndex.set(0);
  }

  toggleFacultad(idFacultad: number, checked: boolean): void {
    const siguiente = new Set(this.facultadesSeleccionadas());
    if (checked) {
      siguiente.add(idFacultad);
    } else {
      siguiente.delete(idFacultad);
    }
    this.facultadesSeleccionadas.set(siguiente);
    this.pageIndex.set(0);
  }

  limpiarFiltros(): void {
    this.busqueda.set('');
    this.soloDisponibles.set(false);
    this.facultadesSeleccionadas.set(new Set());
    this.pageIndex.set(0);
  }

  onPageChange(event: PageEvent): void {
    this.pageIndex.set(event.pageIndex);
    this.pageSize.set(event.pageSize);
  }

  abrirFicha(libro: LibroCatalogoDto): void {
    this.dialog.open(FichaLibroDialogComponent, {
      data: libro,
      width: '720px',
      maxWidth: '95vw',
    });
  }
}
