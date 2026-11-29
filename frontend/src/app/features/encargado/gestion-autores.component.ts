import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatDialog } from '@angular/material/dialog';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatTableModule } from '@angular/material/table';
import { AutorDto, extraerMensajeError } from '../../core/models/biblioteca.models';
import { CatalogoApiService } from '../../core/services/catalogo-api.service';
import { paginarLista } from '../../shared/utils/catalogo.helpers';
import { EditarSimpleDialogComponent, EditarSimpleDialogResult } from './editar-simple-dialog.component';

@Component({
  selector: 'app-gestion-autores',
  imports: [FormsModule, MatTableModule, MatPaginatorModule],
  templateUrl: './gestion-autores.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class GestionAutoresComponent implements OnInit {
  private readonly catalogoApi = inject(CatalogoApiService);
  private readonly dialog = inject(MatDialog);
  private readonly destroyRef = inject(DestroyRef);

  readonly autores = signal<AutorDto[]>([]);
  readonly nuevoAutorNombre = signal('');
  readonly filtroAutores = signal('');
  readonly pageIndex = signal(0);

  readonly procesando = signal(false);
  readonly feedbackExito = signal('');
  readonly feedbackError = signal('');
  readonly columnas = ['idAutor', 'nombreAutor', 'accion'];

  readonly filtrados = computed(() => {
    const q = this.filtroAutores().trim().toLowerCase();
    return this.autores().filter((a) => !q || a.nombreAutor.toLowerCase().includes(q));
  });

  readonly paginados = computed(() => paginarLista(this.filtrados(), this.pageIndex(), 8));

  ngOnInit(): void {
    this.cargar();
  }

  cargar(): void {
    this.catalogoApi
      .listarAutores()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (autores) => this.autores.set(autores),
        error: (err) => this.feedbackError.set(extraerMensajeError(err)),
      });
  }

  registrar(): void {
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

  abrirEdicion(a: AutorDto): void {
    this.feedbackExito.set('');
    this.feedbackError.set('');
    this.dialog
      .open<EditarSimpleDialogComponent, unknown, EditarSimpleDialogResult>(EditarSimpleDialogComponent, {
        data: {
          titulo: `Editar Autor #${a.idAutor}`,
          campo1Label: 'Nombre completo',
          campo1Valor: a.nombreAutor,
        },
      })
      .afterClosed()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((res) => {
        if (!res) return;
        this.procesando.set(true);
        this.catalogoApi
          .actualizarAutor(a.idAutor, res.campo1)
          .pipe(takeUntilDestroyed(this.destroyRef))
          .subscribe({
            next: () => {
              this.procesando.set(false);
              this.feedbackExito.set(`Autor actualizado a '${res.campo1}'.`);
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
    this.filtroAutores.set(val);
    this.pageIndex.set(0);
  }

  onPage(e: PageEvent): void {
    this.pageIndex.set(e.pageIndex);
  }
}
