import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatDialog } from '@angular/material/dialog';
import { MatTableModule } from '@angular/material/table';
import { FacultadDto, extraerMensajeError } from '../../core/models/biblioteca.models';
import { CatalogoApiService } from '../../core/services/catalogo-api.service';
import { EditarSimpleDialogComponent, EditarSimpleDialogResult } from './editar-simple-dialog.component';

@Component({
  selector: 'app-gestion-facultades',
  imports: [FormsModule, MatTableModule],
  templateUrl: './gestion-facultades.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class GestionFacultadesComponent implements OnInit {
  private readonly catalogoApi = inject(CatalogoApiService);
  private readonly dialog = inject(MatDialog);
  private readonly destroyRef = inject(DestroyRef);

  readonly facultades = signal<FacultadDto[]>([]);
  readonly nuevaFacultadNombre = signal('');

  readonly procesando = signal(false);
  readonly feedbackExito = signal('');
  readonly feedbackError = signal('');
  readonly columnas = ['idFacultad', 'nombreFacultad', 'accion'];

  ngOnInit(): void {
    this.cargar();
  }

  cargar(): void {
    this.catalogoApi
      .listarFacultades()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (facultades) => this.facultades.set(facultades),
        error: (err) => this.feedbackError.set(extraerMensajeError(err)),
      });
  }

  registrar(): void {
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

  abrirEdicion(f: FacultadDto): void {
    this.feedbackExito.set('');
    this.feedbackError.set('');
    this.dialog
      .open<EditarSimpleDialogComponent, unknown, EditarSimpleDialogResult>(EditarSimpleDialogComponent, {
        data: {
          titulo: `Editar Facultad #${f.idFacultad}`,
          campo1Label: 'Nombre de Facultad',
          campo1Valor: f.nombreFacultad,
        },
      })
      .afterClosed()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((res) => {
        if (!res) return;
        this.procesando.set(true);
        this.catalogoApi
          .actualizarFacultad(f.idFacultad, res.campo1)
          .pipe(takeUntilDestroyed(this.destroyRef))
          .subscribe({
            next: () => {
              this.procesando.set(false);
              this.feedbackExito.set(`Facultad actualizada a '${res.campo1}'.`);
              this.cargar();
            },
            error: (err) => {
              this.procesando.set(false);
              this.feedbackError.set(extraerMensajeError(err));
            },
          });
      });
  }
}
