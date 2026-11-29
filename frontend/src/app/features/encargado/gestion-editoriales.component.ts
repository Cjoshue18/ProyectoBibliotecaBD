import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatDialog } from '@angular/material/dialog';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatTableModule } from '@angular/material/table';
import { EditorialDto, extraerMensajeError } from '../../core/models/biblioteca.models';
import { CatalogoApiService } from '../../core/services/catalogo-api.service';
import { paginarLista } from '../../shared/utils/catalogo.helpers';
import { EditarSimpleDialogComponent, EditarSimpleDialogResult } from './editar-simple-dialog.component';

@Component({
  selector: 'app-gestion-editoriales',
  imports: [FormsModule, MatTableModule, MatPaginatorModule],
  templateUrl: './gestion-editoriales.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class GestionEditorialesComponent implements OnInit {
  private readonly catalogoApi = inject(CatalogoApiService);
  private readonly dialog = inject(MatDialog);
  private readonly destroyRef = inject(DestroyRef);

  readonly editoriales = signal<EditorialDto[]>([]);
  readonly nuevaEdNombre = signal('');
  readonly nuevaEdPais = signal('');
  readonly filtroEditoriales = signal('');
  readonly pageIndex = signal(0);

  readonly procesando = signal(false);
  readonly feedbackExito = signal('');
  readonly feedbackError = signal('');
  readonly columnas = ['idEditorial', 'nombreEditorial', 'paisOrigen', 'accion'];

  readonly filtradas = computed(() => {
    const q = this.filtroEditoriales().trim().toLowerCase();
    return this.editoriales().filter(
      (e) => !q || e.nombreEditorial.toLowerCase().includes(q) || e.paisOrigen.toLowerCase().includes(q),
    );
  });

  readonly paginadas = computed(() => paginarLista(this.filtradas(), this.pageIndex(), 8));

  ngOnInit(): void {
    this.cargar();
  }

  cargar(): void {
    this.catalogoApi
      .listarEditoriales()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (eds) => this.editoriales.set(eds),
        error: (err) => this.feedbackError.set(extraerMensajeError(err)),
      });
  }

  registrar(): void {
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

  abrirEdicion(ed: EditorialDto): void {
    this.feedbackExito.set('');
    this.feedbackError.set('');
    this.dialog
      .open<EditarSimpleDialogComponent, unknown, EditarSimpleDialogResult>(EditarSimpleDialogComponent, {
        data: {
          titulo: `Editar Editorial #${ed.idEditorial}`,
          campo1Label: 'Nombre Editorial',
          campo1Valor: ed.nombreEditorial,
          campo2Label: 'País de Origen',
          campo2Valor: ed.paisOrigen,
        },
      })
      .afterClosed()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((res) => {
        if (!res) return;
        this.procesando.set(true);
        this.catalogoApi
          .actualizarEditorial(ed.idEditorial, res.campo1, res.campo2 ?? '')
          .pipe(takeUntilDestroyed(this.destroyRef))
          .subscribe({
            next: () => {
              this.procesando.set(false);
              this.feedbackExito.set(`Editorial '${res.campo1}' actualizada.`);
              this.cargar();
            },
            error: (err) => {
              this.procesando.set(false);
              this.feedbackError.set(extraerMensajeError(err));
            },
          });
      });
  }

  onFiltroChange(val: string): void {
    this.filtroEditoriales.set(val);
    this.pageIndex.set(0);
  }

  onPage(e: PageEvent): void {
    this.pageIndex.set(e.pageIndex);
  }
}
