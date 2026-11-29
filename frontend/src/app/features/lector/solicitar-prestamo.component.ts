import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';
import {
  EjemplarSeleccionado,
  LibroCatalogoDto,
  extraerMensajeError,
} from '../../core/models/biblioteca.models';
import { AuthService } from '../../core/services/auth.service';
import { CatalogoApiService } from '../../core/services/catalogo-api.service';
import { CirculacionApiService } from '../../core/services/circulacion-api.service';
import { paginarLista } from '../../shared/utils/catalogo.helpers';

interface EjemplarDisponibleItem {
  isbn: string;
  numeroCopia: number;
  tituloLibro: string;
  nombreFacultad: string;
  tipoEstadoFisico: string;
}

@Component({
  selector: 'app-solicitar-prestamo',
  imports: [FormsModule, MatTableModule, MatPaginatorModule, RouterLink],
  templateUrl: './solicitar-prestamo.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SolicitarPrestamoComponent implements OnInit {
  readonly auth = inject(AuthService);
  private readonly catalogoApi = inject(CatalogoApiService);
  private readonly circulacionApi = inject(CirculacionApiService);
  private readonly destroyRef = inject(DestroyRef);

  readonly libros = signal<LibroCatalogoDto[]>([]);
  readonly ejemplarSeleccionado = signal<EjemplarSeleccionado | null>(null);
  tipoPrestamo: 'Domicilio' | 'Sala' = 'Domicilio';

  readonly filtroEjemplar = signal('');
  readonly pageIndex = signal(0);
  readonly cargando = signal(true);
  readonly procesando = signal(false);
  readonly feedbackExito = signal('');
  readonly feedbackError = signal('');

  readonly columnas = ['tituloLibro', 'isbnCopia', 'facultad', 'estado', 'accion'];

  readonly ejemplaresDisponibles = computed<EjemplarDisponibleItem[]>(() => {
    const q = this.filtroEjemplar().trim().toLowerCase();
    const lista: EjemplarDisponibleItem[] = [];
    for (const libro of this.libros()) {
      for (const ed of libro.ediciones) {
        for (const ej of ed.ejemplares) {
          if (!ej.disponible || ej.tipoEstadoFisico === 'En Reparacion') continue;
          if (
            q &&
            !libro.titulo.toLowerCase().includes(q) &&
            !ed.isbn.toLowerCase().includes(q)
          ) {
            continue;
          }
          lista.push({
            isbn: ed.isbn,
            numeroCopia: ej.numeroCopia,
            tituloLibro: libro.titulo,
            nombreFacultad: ej.nombreFacultad,
            tipoEstadoFisico: ej.tipoEstadoFisico,
          });
        }
      }
    }
    return lista;
  });

  readonly ejemplaresPaginados = computed(() =>
    paginarLista(this.ejemplaresDisponibles(), this.pageIndex(), 6),
  );

  ngOnInit(): void {
    const pendiente = this.auth.consumirPendientePrestar();
    if (pendiente) {
      this.ejemplarSeleccionado.set(pendiente);
    }
    this.cargarCatalogo();
  }

  cargarCatalogo(): void {
    this.cargando.set(true);
    this.catalogoApi
      .listarLibros()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (libros) => {
          this.libros.set(libros);
          this.cargando.set(false);
        },
        error: (err) => {
          this.feedbackError.set(extraerMensajeError(err));
          this.cargando.set(false);
        },
      });
  }

  onFiltroChange(val: string): void {
    this.filtroEjemplar.set(val);
    this.pageIndex.set(0);
  }

  onPageChange(ev: PageEvent): void {
    this.pageIndex.set(ev.pageIndex);
  }

  seleccionarEjemplar(ej: EjemplarDisponibleItem): void {
    this.ejemplarSeleccionado.set({
      isbn: ej.isbn,
      numeroCopia: ej.numeroCopia,
      tituloLibro: ej.tituloLibro,
    });
    this.feedbackError.set('');
    this.feedbackExito.set('');
  }

  confirmarPrestamo(): void {
    const sesion = this.auth.session();
    const ej = this.ejemplarSeleccionado();
    if (!sesion?.idLector || !ej) {
      this.feedbackError.set('Selecciona un ejemplar disponible para continuar.');
      return;
    }

    this.procesando.set(true);
    this.feedbackExito.set('');
    this.feedbackError.set('');

    this.circulacionApi
      .registrarPrestamo({
        idLector: sesion.idLector,
        isbn: ej.isbn,
        numeroCopia: ej.numeroCopia,
        tipoPrestamo: this.tipoPrestamo,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.procesando.set(false);
          this.feedbackExito.set(
            `Préstamo registrado: "${ej.tituloLibro}" (${ej.isbn} · Copia #${ej.numeroCopia}) bajo modalidad ${this.tipoPrestamo}.`,
          );
          this.ejemplarSeleccionado.set(null);
          this.cargarCatalogo();
        },
        error: (err) => {
          this.procesando.set(false);
          this.feedbackError.set(extraerMensajeError(err));
        },
      });
  }
}
