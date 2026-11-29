import { LibroCatalogoDto } from '../../core/models/biblioteca.models';
import {
  contarEjemplaresLibro,
  obtenerAutoresTexto,
  obtenerImagenFacultad,
  paginarLista,
} from './catalogo.helpers';

describe('catalogo.helpers', () => {
  it('obtenerImagenFacultad maps accented faculty names and uses fallback', () => {
    expect(obtenerImagenFacultad('Facultad de Psicología')).toBe('assets/img/facultades/psicologia.jpg');
    expect(obtenerImagenFacultad('Facultad de Ciencias Económicas')).toBe('assets/img/facultades/ciencias_economicas.jpg');
    expect(obtenerImagenFacultad('Otra Facultad')).toBe('assets/img/facultades/ingenieria.jpg');
  });

  it('obtenerAutoresTexto formats author names or fallback message', () => {
    const sinAutores = { idLibro: 1, titulo: 'Libro', autores: [], ediciones: [] } as LibroCatalogoDto;
    const conAutores = {
      idLibro: 2,
      titulo: 'BD',
      autores: [
        { idAutor: 1, nombreAutor: 'Ramez Elmasri' },
        { idAutor: 2, nombreAutor: 'Shamkant B. Navathe' },
      ],
      ediciones: [],
    } as LibroCatalogoDto;

    expect(obtenerAutoresTexto(sinAutores)).toBe('Autor no registrado');
    expect(obtenerAutoresTexto(conAutores)).toBe('Ramez Elmasri, Shamkant B. Navathe');
  });

  it('contarEjemplaresLibro excludes copies in En Reparacion or unavailable', () => {
    const libro: LibroCatalogoDto = {
      idLibro: 10,
      titulo: 'Clean Code',
      autores: [{ idAutor: 1, nombreAutor: 'Robert C. Martin' }],
      ediciones: [
        {
          isbn: '9780132350884',
          numeroEdicion: 1,
          anioPublicacion: 2008,
          idEditorial: 1,
          nombreEditorial: 'Pearson',
          ejemplares: [
            { numeroCopia: 1, tipoEstadoFisico: 'Bueno', idFacultad: 1, nombreFacultad: 'Facultad de Ingeniería', disponible: true },
            { numeroCopia: 2, tipoEstadoFisico: 'En Reparacion', idFacultad: 1, nombreFacultad: 'Facultad de Ingeniería', disponible: true },
            { numeroCopia: 3, tipoEstadoFisico: 'Regular', idFacultad: 1, nombreFacultad: 'Facultad de Ingeniería', disponible: false },
          ],
        },
      ],
    };

    const res = contarEjemplaresLibro(libro);
    expect(res.total).toBe(3);
    expect(res.disponibles).toBe(1);
    expect(res.facultadPrincipal).toBe('Ingeniería');
  });

  it('paginarLista slices pages safely and handles boundary inputs', () => {
    expect(paginarLista([1, 2, 3, 4, 5], 1, 2)).toEqual([3, 4]);
    expect(paginarLista([1, 2, 3], -1, 2)).toEqual([]);
    expect(paginarLista([1, 2, 3], 0, 0)).toEqual([]);
  });
});