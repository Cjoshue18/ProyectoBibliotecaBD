import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatTableModule } from '@angular/material/table';
import { MatTabsModule } from '@angular/material/tabs';
import { forkJoin } from 'rxjs';
import {
  FacultadDto,
  LectorResumenDto,
  extraerMensajeError,
} from '../../core/models/biblioteca.models';
import { CatalogoApiService } from '../../core/services/catalogo-api.service';
import { LectorApiService } from '../../core/services/lector-api.service';
import { paginarLista } from '../../shared/utils/catalogo.helpers';

@Component({
  selector: 'app-lista-lectores',
  imports: [FormsModule, MatTableModule, MatPaginatorModule, MatTabsModule],
  templateUrl: './lista-lectores.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ListaLectoresComponent implements OnInit {
  private readonly lectorApi = inject(LectorApiService);
  private readonly catalogoApi = inject(CatalogoApiService);
  private readonly destroyRef = inject(DestroyRef);

  readonly lectores = signal<LectorResumenDto[]>([]);
  readonly facultades = signal<FacultadDto[]>([]);
  readonly busqueda = signal('');
  readonly pageIndex = signal(0);
  readonly pageSize = signal(6);
  readonly mostrarRegistro = signal(false);
  readonly editandoLector = signal<LectorResumenDto | null>(null);

  editTelefono = '';
  editDireccion = '';
  editCiclo = 1;
  editCategoriaDocente: 'Temporal' | 'Principal' | 'Titular' = 'Temporal';
  readonly editandoLector = signal<LectorResumenDto | null>(null);

  editTelefono = '';
  editDireccion = '';
  editCiclo = 1;
  editCategoria: 'Temporal' | 'Principal' | 'Titular' = 'Temporal';

  readonly cargando = signal(true);
  readonly procesando = signal(false);
  readonly feedbackExito = signal('');
  readonly feedbackError = signal('');

  readonly columnas = ['idLector', 'nombreCompleto', 'docCodigo', 'tipoLector', 'nombreFacultad', 'estado', 'accion'];

  // Formulario Alumno
  aluTipoDoc = 'DNI';
  aluNumeroDoc = '';
  aluNombres = '';
  aluApellidoPaterno = '';
  aluApellidoMaterno = '';
  aluCorreo = '';
  aluIdFacultad = 0;
  aluCodigo = '';
  aluCiclo = 5;

  // Formulario Docente
  docTipoDoc = 'DNI';
  docNumeroDoc = '';
  docNombres = '';
  docApellidoPaterno = '';
  docApellidoMaterno = '';
  docCorreo = '';
  docIdFacultad = 0;
  docCategoria: 'Temporal' | 'Principal' | 'Titular' = 'Temporal';

  readonly filtrados = computed(() => {
    const q = this.busqueda().trim().toLowerCase();
    return this.lectores().filter(
      (l) =>
        !q ||
        l.nombreCompleto.toLowerCase().includes(q) ||
        l.numeroDoc.toLowerCase().includes(q) ||
        (l.codigoAlumno && l.codigoAlumno.toLowerCase().includes(q)),
    );
  });

  readonly paginados = computed(() =>
    paginarLista(this.filtrados(), this.pageIndex(), this.pageSize()),
  );

  ngOnInit(): void {
    this.cargar();
  }

  cargar(): void {
    this.cargando.set(true);
    forkJoin({
      lectores: this.lectorApi.listar(),
      facultades: this.catalogoApi.listarFacultades(),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
      next: ({ lectores, facultades }) => {
        this.lectores.set(lectores);
        this.facultades.set(facultades);
        if (facultades.length) {
          if (!facultades.some((f) => f.idFacultad === this.aluIdFacultad)) {
            this.aluIdFacultad = facultades[0].idFacultad;
          }
          if (!facultades.some((f) => f.idFacultad === this.docIdFacultad)) {
            this.docIdFacultad = facultades[0].idFacultad;
          }
        }
        this.cargando.set(false);
      },
      error: (err) => {
        this.feedbackError.set(extraerMensajeError(err));
        this.cargando.set(false);
      },
    });
  }

  onBusquedaChange(val: string): void {
    this.busqueda.set(val);
    this.pageIndex.set(0);
  }

  alternarEstado(l: LectorResumenDto): void {
    const nuevoEstado = l.estadoLector === 'Activo' ? 'Inactivo' : 'Activo';
    this.procesando.set(true);
    this.feedbackExito.set('');
    this.feedbackError.set('');

    this.lectorApi
      .cambiarEstado(l.idLector, nuevoEstado)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
      next: () => {
        this.procesando.set(false);
        this.feedbackExito.set(`Estado de ${l.nombreCompleto} actualizado a ${nuevoEstado}.`);
        this.cargar();
      },
      error: (err) => {
        this.procesando.set(false);
        this.feedbackError.set(extraerMensajeError(err));
      },
    });
  }

  registrarAlumno(): void {
    const numeroDoc = this.aluNumeroDoc.trim();
    const codigoAlumno = this.aluCodigo.trim();
    const nombres = this.aluNombres.trim();
    const apellidoPaterno = this.aluApellidoPaterno.trim();
    const correo = this.aluCorreo.trim();
    if (!numeroDoc || !codigoAlumno || !nombres || !apellidoPaterno || !correo || !this.aluIdFacultad) {
      this.feedbackError.set('Completa todos los campos obligatorios del alumno.');
      return;
    }

    this.procesando.set(true);
    this.feedbackExito.set('');
    this.feedbackError.set('');

    this.lectorApi
      .registrarAlumno({
        tipoDoc: this.aluTipoDoc,
        numeroDoc,
        nombres,
        apellidoPaterno,
        apellidoMaterno: this.aluApellidoMaterno.trim() || null,
        correoInstitucional: correo,
        idFacultad: Number(this.aluIdFacultad),
        codigoAlumno,
        ciclo: Number(this.aluCiclo),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.procesando.set(false);
          this.feedbackExito.set(`Alumno ${nombres} ${apellidoPaterno} registrado.`);
          this.aluNumeroDoc = '';
          this.aluNombres = '';
          this.aluApellidoPaterno = '';
          this.aluApellidoMaterno = '';
          this.aluCorreo = '';
          this.aluCodigo = '';
          this.mostrarRegistro.set(false);
          this.cargar();
        },
        error: (err) => {
          this.procesando.set(false);
          this.feedbackError.set(extraerMensajeError(err));
        },
      });
  }

  registrarDocente(): void {
    const numeroDoc = this.docNumeroDoc.trim();
    const nombres = this.docNombres.trim();
    const apellidoPaterno = this.docApellidoPaterno.trim();
    const correo = this.docCorreo.trim();
    if (!numeroDoc || !nombres || !apellidoPaterno || !correo || !this.docIdFacultad) {
      this.feedbackError.set('Completa todos los campos obligatorios del docente.');
      return;
    }

    this.procesando.set(true);
    this.feedbackExito.set('');
    this.feedbackError.set('');

    this.lectorApi
      .registrarDocente({
        tipoDoc: this.docTipoDoc,
        numeroDoc,
        nombres,
        apellidoPaterno,
        apellidoMaterno: this.docApellidoMaterno.trim() || null,
        correoInstitucional: correo,
        idFacultad: Number(this.docIdFacultad),
        categoriaDocente: this.docCategoria,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.procesando.set(false);
          this.feedbackExito.set(`Docente ${nombres} ${apellidoPaterno} registrado.`);
          this.docNumeroDoc = '';
          this.docNombres = '';
          this.docApellidoPaterno = '';
          this.docApellidoMaterno = '';
          this.docCorreo = '';
          this.mostrarRegistro.set(false);
          this.cargar();
        },
        error: (err) => {
          this.procesando.set(false);
          this.feedbackError.set(extraerMensajeError(err));
        },
      });
  }

  onPageChange(e: PageEvent): void {
    this.pageIndex.set(e.pageIndex);
    this.pageSize.set(e.pageSize);
  }

  iniciarEdicion(l: LectorResumenDto): void {
    this.editandoLector.set(l);
    this.editTelefono = l.telefono ?? '';
    this.editDireccion = l.direccion ?? '';
    this.editCiclo = l.ciclo ?? 1;
    this.editCategoriaDocente =
      (l.categoriaDocente as 'Temporal' | 'Principal' | 'Titular') || 'Temporal';
    this.feedbackExito.set('');
    this.feedbackError.set('');
  }

  guardarEdicion(): void {
    const l = this.editandoLector();
    if (!l) return;

    this.procesando.set(true);
    this.feedbackExito.set('');
    this.feedbackError.set('');

    this.lectorApi
      .actualizar(l.idLector, {
        telefono: this.editTelefono.trim() || null,
        direccion: this.editDireccion.trim() || null,
        ciclo: l.tipoLector === 'Alumno' ? Number(this.editCiclo) : null,
        categoriaDocente: l.tipoLector === 'Docente' ? this.editCategoriaDocente : null,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.procesando.set(false);
          this.feedbackExito.set(`Datos de ${l.nombreCompleto} actualizados.`);
          this.editandoLector.set(null);
          this.cargar();
        },
        error: (err) => {
          this.procesando.set(false);
          this.feedbackError.set(extraerMensajeError(err));
        },
      });
  }
  }

  iniciarEdicion(l: LectorResumenDto): void {
    this.mostrarRegistro.set(false);
    this.editandoLector.set(l);
    this.editTelefono = l.telefono ?? '';
    this.editDireccion = l.direccion ?? '';
    this.editCiclo = l.ciclo ?? 1;
    this.editCategoria = (l.categoriaDocente as 'Temporal' | 'Principal' | 'Titular') || 'Temporal';
    this.feedbackExito.set('');
    this.feedbackError.set('');
  }

  guardarEdicion(): void {
    const l = this.editandoLector();
    if (!l) return;

    this.procesando.set(true);
    this.feedbackExito.set('');
    this.feedbackError.set('');

    this.lectorApi
      .actualizar(l.idLector, {
        telefono: this.editTelefono.trim() || null,
        direccion: this.editDireccion.trim() || null,
        ciclo: l.tipoLector === 'Alumno' ? Number(this.editCiclo) : null,
        categoriaDocente: l.tipoLector === 'Docente' ? this.editCategoria : null,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.procesando.set(false);
          this.feedbackExito.set(`Datos de ${l.nombreCompleto} actualizados.`);
          this.editandoLector.set(null);
          this.cargar();
        },
        error: (err) => {
          this.procesando.set(false);
          this.feedbackError.set(extraerMensajeError(err));
        },
      });
  }
}
