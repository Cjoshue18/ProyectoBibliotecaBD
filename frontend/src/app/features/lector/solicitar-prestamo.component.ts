import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { Router, RouterLink } from '@angular/router';
import { EjemplarSeleccionado, extraerMensajeError } from '../../core/models/biblioteca.models';
import { AuthService } from '../../core/services/auth.service';
import { CirculacionApiService } from '../../core/services/circulacion-api.service';

@Component({
  selector: 'app-solicitar-prestamo',
  imports: [FormsModule, RouterLink, MatSnackBarModule],
  templateUrl: './solicitar-prestamo.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SolicitarPrestamoComponent implements OnInit {
  readonly auth = inject(AuthService);
  private readonly circulacionApi = inject(CirculacionApiService);
  private readonly router = inject(Router);
  private readonly snackBar = inject(MatSnackBar);
  private readonly destroyRef = inject(DestroyRef);

  readonly ejemplarSeleccionado = signal<EjemplarSeleccionado | null>(null);
  tipoPrestamo: 'Domicilio' | 'Sala' = 'Domicilio';

  readonly procesando = signal(false);
  readonly feedbackError = signal('');

  ngOnInit(): void {
    const pendiente = this.auth.consumirPendientePrestar();
    if (pendiente) {
      this.ejemplarSeleccionado.set(pendiente);
    }
  }

  confirmarPrestamo(): void {
    const sesion = this.auth.session();
    const ej = this.ejemplarSeleccionado();
    if (!sesion?.idLector || !ej) {
      this.feedbackError.set('Selecciona un ejemplar disponible desde el catálogo.');
      return;
    }

    this.procesando.set(true);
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
          const ref = this.snackBar.open(
            `Préstamo registrado: "${ej.tituloLibro}" (${ej.isbn} · Copia #${ej.numeroCopia}) bajo modalidad ${this.tipoPrestamo}.`,
            'Ver mis préstamos',
            {
              duration: 7000,
              horizontalPosition: 'end',
              verticalPosition: 'bottom',
            },
          );
          ref
            .onAction()
            .pipe(takeUntilDestroyed(this.destroyRef))
            .subscribe(() => this.router.navigate(['/lector/prestamos']));

          this.router.navigate(['/catalogo']);
        },
        error: (err) => {
          this.procesando.set(false);
          this.feedbackError.set(extraerMensajeError(err));
        },
      });
  }
}
