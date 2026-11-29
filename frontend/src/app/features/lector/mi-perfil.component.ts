import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { LectorResumenDto, extraerMensajeError } from '../../core/models/biblioteca.models';
import { AuthService } from '../../core/services/auth.service';
import { LectorApiService } from '../../core/services/lector-api.service';

@Component({
  selector: 'app-mi-perfil',
  imports: [FormsModule],
  templateUrl: './mi-perfil.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MiPerfilComponent implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly lectorApi = inject(LectorApiService);
  private readonly destroyRef = inject(DestroyRef);

  readonly perfil = signal<LectorResumenDto | null>(null);
  readonly cargando = signal(true);
  readonly procesando = signal(false);
  readonly feedbackExito = signal('');
  readonly feedbackError = signal('');

  telefono = '';
  direccion = '';

  ngOnInit(): void {
    const idLector = this.auth.session()?.idLector;
    if (!idLector) {
      this.cargando.set(false);
      return;
    }

    this.lectorApi
      .listar()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (lista) => {
          const encontrado = lista.find((l) => l.idLector === idLector) ?? null;
          this.perfil.set(encontrado);
          this.telefono = encontrado?.telefono ?? '';
          this.direccion = encontrado?.direccion ?? '';
          this.cargando.set(false);
        },
        error: (err) => {
          this.feedbackError.set(extraerMensajeError(err));
          this.cargando.set(false);
        },
      });
  }

  guardarContacto(): void {
    const p = this.perfil();
    if (!p) return;

    this.procesando.set(true);
    this.feedbackExito.set('');
    this.feedbackError.set('');

    this.lectorApi
      .actualizar(p.idLector, {
        telefono: this.telefono.trim() || null,
        direccion: this.direccion.trim() || null,
        ciclo: p.tipoLector === 'Alumno' ? p.ciclo : null,
        categoriaDocente: p.tipoLector === 'Docente' ? p.categoriaDocente : null,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.procesando.set(false);
          this.feedbackExito.set('Tus datos de contacto se actualizaron correctamente.');
        },
        error: (err) => {
          this.procesando.set(false);
          this.feedbackError.set(extraerMensajeError(err));
        },
      });
  }
}
