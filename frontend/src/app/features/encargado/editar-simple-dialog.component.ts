import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';

export interface EditarSimpleDialogData {
  titulo: string;
  campo1Label: string;
  campo1Valor: string;
  campo2Label?: string;
  campo2Valor?: string;
}

export interface EditarSimpleDialogResult {
  campo1: string;
  campo2?: string;
}

@Component({
  selector: 'app-editar-simple-dialog',
  imports: [FormsModule, MatDialogModule],
  templateUrl: './editar-simple-dialog.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EditarSimpleDialogComponent {
  readonly data = inject<EditarSimpleDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject(
    MatDialogRef<EditarSimpleDialogComponent, EditarSimpleDialogResult | undefined>,
  );

  campo1 = this.data.campo1Valor;
  campo2 = this.data.campo2Valor ?? '';
  error = '';

  guardar(): void {
    const c1 = this.campo1.trim();
    const c2 = this.campo2.trim();
    if (!c1 || (this.data.campo2Label && !c2)) {
      this.error = 'Completa todos los campos obligatorios.';
      return;
    }
    this.dialogRef.close({
      campo1: c1,
      campo2: this.data.campo2Label ? c2 : undefined,
    });
  }
}
