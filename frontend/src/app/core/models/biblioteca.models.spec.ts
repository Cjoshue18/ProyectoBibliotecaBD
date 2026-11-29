import { extraerMensajeError } from './biblioteca.models';

describe('extraerMensajeError', () => {
  it('extracts ProblemDetails detail or title', () => {
    expect(extraerMensajeError({ error: { detail: 'Detalle de negocio', title: 'Bad Request' } })).toBe(
      'Detalle de negocio',
    );
    expect(extraerMensajeError({ error: { title: 'Solicitud inválida' } })).toBe('Solicitud inválida');
    expect(extraerMensajeError({ error: {} })).toBe('Ocurrió un error al procesar la solicitud.');
  });

  it('extracts string error or returns connection fallback', () => {
    expect(extraerMensajeError({ error: 'Error plano' })).toBe('Error plano');
    expect(extraerMensajeError('Mensaje directo')).toBe('Mensaje directo');
    expect(extraerMensajeError(null)).toBe('No se pudo conectar con el servidor.');
  });
});