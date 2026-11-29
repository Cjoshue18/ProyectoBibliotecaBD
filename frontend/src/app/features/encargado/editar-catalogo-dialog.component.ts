import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatTabsModule } from '@angular/material/tabs';
import { EditorialDto, FacultadDto } from '../../core/models/biblioteca.models';

export interface EditarCatalogoDialogData {
  idLibro: number;
  titulo: string;
  isbn: string;
  numeroCopia: number;
  numeroEdicion: number;
  anioPublicacion: number;
  idEditorial: number;
  idFacultad: number;
  editoriales: EditorialDto[];
  facultades: FacultadDto[];
}

export type EditarCatalogoDialogResult =
  | { tipo: 'titulo'; titulo: string }
  | { tipo: 'edicion'; numeroEdicion: number; anioPublicacion: number; idEditorial: number }
  | { tipo: 'traslado'; idFacultad: number };

@Component({
  selector: 'app-editar-catalogo-dialog',
  imports: [FormsModule, MatDialogModule, MatTabsModule],
  templateUrl: './editar-catalogo-dialog.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EditarCatalogoDialogComponent {
  readonly data = inject<EditarCatalogoDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject(
    MatDialogRef<EditarCatalogoDialogComponent, EditarCatalogoDialogResult | undefined>,
  );

  titulo = this.data.titulo;
  numeroEdicion = this.data.numeroEdicion;
  anioPublicacion = this.data.anioPublicacion;
  idEditorial = this.data.idEditorial;
  idFacultad = this.data.idFacultad;
  error = '';

  guardarTitulo(): void {
    const t = this.titulo.trim();
    if (!t) {
      this.error = 'Ingresa un título válido.';
      return;
    }
    this.dialogRef.close({ tipo: 'titulo', titulo: t });
  }

  guardarEdicion(): void {
    if (this.numeroEdicion < 1 || this.anioPublicacion < 1900 || !this.idEditorial) {
      this.error = 'Completa los datos válidos de la edición.';
      return;
    }
    this.dialogRef.close({
      tipo: 'edicion',
      numeroEdicion: Number(this.numeroEdicion),
      anioPublicacion: Number(this.anioPublicacion),
      idEditorial: Number(this.idEditorial),
    });
  }

  guardarTraslado(): void {
    if (!this.idFacultad) {
      this.error = 'Selecciona una facultad válida.';
      return;
    }
    this.dialogRef.close({ tipo: 'traslado', idFacultad: Number(this.idFacultad) });
  }
}
