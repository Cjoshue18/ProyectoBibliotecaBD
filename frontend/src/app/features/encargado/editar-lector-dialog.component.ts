import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { LectorResumenDto } from '../../core/models/biblioteca.models';
import { ActualizarLectorPayload } from '../../core/services/lector-api.service';

@Component({
  selector: 'app-editar-lector-dialog',
  imports: [FormsModule, MatDialogModule],
  templateUrl: './editar-lector-dialog.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EditarLectorDialogComponent {
  readonly lector = inject<LectorResumenDto>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject(
    MatDialogRef<EditarLectorDialogComponent, ActualizarLectorPayload | undefined>,
  );

  telefono = this.lector.telefono ?? '';
  direccion = this.lector.direccion ?? '';
  ciclo = this.lector.ciclo ?? 1;
  categoriaDocente =
    (this.lector.categoriaDocente as 'Temporal' | 'Principal' | 'Titular') || 'Temporal';

  guardar(): void {
    this.dialogRef.close({
      telefono: this.telefono.trim() || null,
      direccion: this.direccion.trim() || null,
      ciclo: this.lector.tipoLector === 'Alumno' ? Number(this.ciclo) : null,
      categoriaDocente: this.lector.tipoLector === 'Docente' ? this.categoriaDocente : null,
    });
  }
}
