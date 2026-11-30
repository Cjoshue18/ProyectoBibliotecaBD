-- ============================================================================
-- Script: TriggersYProcedimientos.sql
-- Motor:  Microsoft SQL Server 2016+ / Azure SQL Database
-- Uso:    Ejecutar después de ModeloFísico.sql (idempotente con CREATE OR ALTER)
-- ============================================================================

-- ============================================================================
-- 1. FUNCIONES
-- ============================================================================

-- Devuelve la fecha y hora actual de Perú (UTC-5) sin depender de la zona UTC de Azure SQL.
CREATE OR ALTER FUNCTION dbo.fn_ahora_peru()
RETURNS DATETIME2(0)
AS
BEGIN
    RETURN CAST(SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time' AS DATETIME2(0));
END;
GO

-- Regla 11: 3 días si el retraso es 1 o 2 días; desde el 3er día: 3 + max(0, n - 2) * 2.
CREATE OR ALTER FUNCTION dbo.fn_calcular_dias_suspension
(
    @dias_retraso INT
)
RETURNS INT
AS
BEGIN
    IF @dias_retraso IS NULL OR @dias_retraso <= 0
        RETURN 0;

    DECLARE @dias_extra INT = @dias_retraso - 2;
    IF @dias_extra < 0
        SET @dias_extra = 0;

    RETURN 3 + (@dias_extra * 2);
END;
GO


-- ============================================================================
-- 2. TRIGGERS DE VALIDACIÓN EN PRÉSTAMOS
--    Nota para EF Core: las entidades con triggers deben declarar
--    .ToTable(tb => tb.HasTrigger("...")) en sus EntityTypeConfiguration.
-- ============================================================================

-- TRIGGER 1: Valida estado físico (Regla 5) y disponibilidad (Regla 6) del ejemplar.
CREATE OR ALTER TRIGGER dbo.trg_prestamo_validar_ejemplar
ON dbo.Prestamo
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (
        SELECT 1
        FROM inserted i
        INNER JOIN dbo.Ejemplar e
            ON e.isbn = i.isbn
           AND e.numero_copia = i.numero_copia
        WHERE e.tipo_estado_fisico IN ('Dañado', 'En Reparacion')
    )
    BEGIN
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        ;THROW 50001, 'No se puede prestar porque el ejemplar está Dañado o En Reparacion.', 1;
    END;

    IF EXISTS (
        SELECT 1
        FROM inserted i
        INNER JOIN dbo.Prestamo p
            ON p.isbn = i.isbn
           AND p.numero_copia = i.numero_copia
           AND p.id_prestamo <> i.id_prestamo
        WHERE p.fecha_devolucion_real IS NULL
    )
    BEGIN
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        ;THROW 50002, 'No se puede prestar porque este ejemplar ya se encuentra prestado.', 1;
    END;
END;
GO

-- TRIGGER 2: Valida estado del lector, deudas pendientes, suspensión vigente y préstamos vencidos (Reglas 3 y 10).
CREATE OR ALTER TRIGGER dbo.trg_prestamo_validar_estado_lector
ON dbo.Prestamo
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @ahora DATETIME2(0) = dbo.fn_ahora_peru();

    IF EXISTS (
        SELECT 1
        FROM inserted i
        INNER JOIN dbo.Lector l ON l.id_lector = i.id_lector
        WHERE l.estado_lector = 'Inactivo'
    )
    BEGIN
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        ;THROW 50003, 'El lector está inactivo y no puede solicitar préstamos.', 1;
    END;

    IF EXISTS (
        SELECT 1
        FROM inserted i
        INNER JOIN dbo.Prestamo p_ant ON p_ant.id_lector = i.id_lector
        INNER JOIN dbo.Deuda d ON d.id_prestamo = p_ant.id_prestamo
        WHERE d.estado_deuda = 'Pendiente'
    )
    BEGIN
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        ;THROW 50004, 'El lector tiene deudas pendientes y no puede solicitar préstamos.', 1;
    END;

    IF EXISTS (
        SELECT 1
        FROM inserted i
        INNER JOIN dbo.Prestamo p_ant ON p_ant.id_lector = i.id_lector
        INNER JOIN dbo.Deuda d ON d.id_prestamo = p_ant.id_prestamo
        WHERE d.estado_deuda <> 'Anulada'
          AND d.fecha_fin_suspension IS NOT NULL
          AND d.fecha_fin_suspension > @ahora
    )
    BEGIN
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        ;THROW 50005, 'El lector tiene una suspensión vigente y no puede solicitar préstamos.', 1;
    END;

    IF EXISTS (
        SELECT 1
        FROM inserted i
        INNER JOIN dbo.Prestamo p_ant
            ON p_ant.id_lector = i.id_lector
           AND p_ant.id_prestamo <> i.id_prestamo
        WHERE p_ant.fecha_devolucion_real IS NULL
          AND p_ant.fecha_vencimiento < @ahora
    )
    BEGIN
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        ;THROW 50006, 'El lector tiene un préstamo vencido sin devolver.', 1;
    END;

    -- Si estaba Suspendido pero ya cumplió su sanción y no tiene deudas pendientes, se reactiva.
    UPDATE l
    SET l.estado_lector = 'Activo'
    FROM dbo.Lector l
    INNER JOIN inserted i ON i.id_lector = l.id_lector
    WHERE l.estado_lector = 'Suspendido';
END;
GO

-- TRIGGER 3: Valida cupo máximo diferenciado: 3 para Alumno, 5 para Docente (Regla 4).
CREATE OR ALTER TRIGGER dbo.trg_prestamo_validar_limite_lector
ON dbo.Prestamo
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (
        SELECT 1
        FROM inserted i
        INNER JOIN dbo.Lector l ON l.id_lector = i.id_lector
        INNER JOIN dbo.Prestamo p ON p.id_lector = i.id_lector
        WHERE p.fecha_devolucion_real IS NULL
        GROUP BY i.id_lector, l.tipo_lector
        HAVING COUNT(*) > CASE WHEN l.tipo_lector = 'Docente' THEN 5 ELSE 3 END
    )
    BEGIN
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        ;THROW 50007, 'El lector alcanzó su límite máximo de ejemplares en préstamo activo.', 1;
    END;
END;
GO


-- ============================================================================
-- 3. PROCEDIMIENTOS ALMACENADOS Y TRANSACCIONES
-- ============================================================================

-- SP 1: Registra Lector y su subtipo (Alumno o Docente) dentro de una transacción explícita.
CREATE OR ALTER PROCEDURE dbo.sp_registrar_lector
    @tipo_doc             VARCHAR(10),
    @numero_doc           VARCHAR(20),
    @nombres              VARCHAR(100),
    @apellido_paterno     VARCHAR(50),
    @apellido_materno     VARCHAR(50) = NULL,
    @correo_institucional VARCHAR(100),
    @telefono             VARCHAR(15) = NULL,
    @direccion            VARCHAR(200) = NULL,
    @tipo_lector          VARCHAR(20),
    @id_facultad          INT,
    @codigo_alumno        VARCHAR(9) = NULL,
    @ciclo                TINYINT = NULL,
    @categoria_docente    VARCHAR(20) = NULL,
    @id_lector            INT = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    IF LTRIM(RTRIM(ISNULL(@tipo_doc, ''))) = ''
        OR LTRIM(RTRIM(ISNULL(@numero_doc, ''))) = ''
        OR LTRIM(RTRIM(ISNULL(@nombres, ''))) = ''
        OR LTRIM(RTRIM(ISNULL(@apellido_paterno, ''))) = ''
        OR LTRIM(RTRIM(ISNULL(@correo_institucional, ''))) = ''
        OR LTRIM(RTRIM(ISNULL(@tipo_lector, ''))) = ''
        OR @id_facultad IS NULL
        THROW 50010, 'Faltan datos obligatorios del lector.', 1;

    DECLARE @tipo_limpio VARCHAR(20) = LTRIM(RTRIM(@tipo_lector));

    IF @tipo_limpio NOT IN ('Alumno', 'Docente')
        THROW 50011, 'El tipo de lector debe ser Alumno o Docente.', 1;

    IF @tipo_limpio = 'Alumno' AND (LTRIM(RTRIM(ISNULL(@codigo_alumno, ''))) = '' OR @ciclo IS NULL)
        THROW 50012, 'Para registrar un Alumno debe indicar codigo_alumno y ciclo.', 1;

    IF @tipo_limpio = 'Docente' AND LTRIM(RTRIM(ISNULL(@categoria_docente, ''))) = ''
        THROW 50013, 'Para registrar un Docente debe indicar categoria_docente.', 1;

    IF NOT EXISTS (SELECT 1 FROM dbo.Facultad WHERE id_facultad = @id_facultad)
        THROW 50014, 'La facultad indicada no existe.', 1;

    BEGIN TRY
        BEGIN TRANSACTION;

        INSERT INTO dbo.Lector (
            tipo_doc, numero_doc, nombres, apellido_paterno, apellido_materno,
            correo_institucional, telefono, direccion, tipo_lector, estado_lector, id_facultad
        )
        VALUES (
            LTRIM(RTRIM(@tipo_doc)),
            LTRIM(RTRIM(@numero_doc)),
            LTRIM(RTRIM(@nombres)),
            LTRIM(RTRIM(@apellido_paterno)),
            NULLIF(LTRIM(RTRIM(ISNULL(@apellido_materno, ''))), ''),
            LOWER(LTRIM(RTRIM(@correo_institucional))),
            NULLIF(LTRIM(RTRIM(ISNULL(@telefono, ''))), ''),
            NULLIF(LTRIM(RTRIM(ISNULL(@direccion, ''))), ''),
            @tipo_limpio,
            'Activo',
            @id_facultad
        );

        SET @id_lector = CAST(SCOPE_IDENTITY() AS INT);

        IF @tipo_limpio = 'Alumno'
        BEGIN
            INSERT INTO dbo.Alumno (id_lector, codigo_alumno, ciclo)
            VALUES (@id_lector, LTRIM(RTRIM(@codigo_alumno)), @ciclo);
        END
        ELSE
        BEGIN
            INSERT INTO dbo.Docente (id_lector, categoria_docente)
            VALUES (@id_lector, LTRIM(RTRIM(@categoria_docente)));
        END;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        ;THROW;
    END CATCH;
END;
GO

-- SP 2: Registra un préstamo aplicando Reglas 7 y 8 (hora Perú, cierre 21:00, plazos 0/3 días)
--       y delegando las validaciones de ejemplar/lector/cupo a los triggers de Prestamo.
CREATE OR ALTER PROCEDURE dbo.sp_registrar_prestamo
    @id_lector     INT,
    @isbn          VARCHAR(20),
    @numero_copia  SMALLINT,
    @tipo_prestamo VARCHAR(20) = 'Domicilio',
    @id_prestamo   INT = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @isbn_limpio VARCHAR(20) = LTRIM(RTRIM(ISNULL(@isbn, '')));
    DECLARE @tipo_limpio VARCHAR(20) = LTRIM(RTRIM(ISNULL(@tipo_prestamo, 'Domicilio')));

    IF @id_lector IS NULL OR @isbn_limpio = '' OR @numero_copia IS NULL OR @numero_copia < 1
        THROW 50030, 'Debe indicar un lector, ISBN y número de copia válidos.', 1;

    IF @tipo_limpio NOT IN ('Sala', 'Domicilio')
        THROW 50031, 'El tipo de préstamo debe ser Sala o Domicilio.', 1;

    IF NOT EXISTS (SELECT 1 FROM dbo.Lector WHERE id_lector = @id_lector)
        THROW 50032, 'No existe el lector indicado.', 1;

    IF NOT EXISTS (SELECT 1 FROM dbo.Ejemplar WHERE isbn = @isbn_limpio AND numero_copia = @numero_copia)
        THROW 50033, 'No existe el ejemplar indicado.', 1;

    DECLARE @ahora DATETIME2(0) = dbo.fn_ahora_peru();
    DECLARE @dias_plazo INT = CASE WHEN @tipo_limpio = 'Sala' THEN 0 ELSE 3 END;
    DECLARE @fecha_vencimiento DATETIME2(0) = DATEADD(
        HOUR, 21,
        CAST(DATEADD(DAY, @dias_plazo, CAST(@ahora AS DATE)) AS DATETIME2(0))
    );

    IF @fecha_vencimiento <= @ahora
        THROW 50034, 'No se pueden registrar préstamos en Sala después de la hora de cierre (21:00).', 1;

    BEGIN TRY
        SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
        BEGIN TRANSACTION;

        INSERT INTO dbo.Prestamo (
            id_lector, isbn, numero_copia, tipo_prestamo,
            fecha_prestamo, fecha_vencimiento, fecha_devolucion_real
        )
        VALUES (
            @id_lector, @isbn_limpio, @numero_copia, @tipo_limpio,
            @ahora, @fecha_vencimiento, NULL
        );

        SET @id_prestamo = CAST(SCOPE_IDENTITY() AS INT);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        ;THROW;
    END CATCH;
END;
GO

-- SP 3: Registra la devolución y, si hay retraso, genera la deuda y suspende al lector
--       en una única transacción (usa dbo.fn_calcular_dias_suspension y acumula sanciones).
CREATE OR ALTER PROCEDURE dbo.sp_registrar_devolucion
    @id_prestamo INT
AS
BEGIN
    SET NOCOUNT ON;

    IF @id_prestamo IS NULL OR @id_prestamo < 1
        THROW 50040, 'Debe indicar un id_prestamo válido.', 1;

    DECLARE @ahora DATETIME2(0) = dbo.fn_ahora_peru();

    BEGIN TRY
        SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
        BEGIN TRANSACTION;

        DECLARE @id_lector INT;
        DECLARE @fecha_prestamo DATETIME2(0);
        DECLARE @fecha_vencimiento DATETIME2(0);
        DECLARE @fecha_devolucion_actual DATETIME2(0);

        SELECT
            @id_lector = id_lector,
            @fecha_prestamo = fecha_prestamo,
            @fecha_vencimiento = fecha_vencimiento,
            @fecha_devolucion_actual = fecha_devolucion_real
        FROM dbo.Prestamo WITH (UPDLOCK, HOLDLOCK)
        WHERE id_prestamo = @id_prestamo;

        IF @id_lector IS NULL
            THROW 50041, 'No existe el préstamo indicado.', 1;

        IF @fecha_devolucion_actual IS NOT NULL
            THROW 50042, 'El préstamo ya fue devuelto anteriormente.', 1;

        IF @ahora < @fecha_prestamo
            THROW 50043, 'La fecha de devolución no puede ser anterior a la fecha del préstamo.', 1;

        UPDATE dbo.Prestamo
        SET fecha_devolucion_real = @ahora
        WHERE id_prestamo = @id_prestamo;

        DECLARE @dias_retraso INT = 0;
        IF @ahora > @fecha_vencimiento
        BEGIN
            SET @dias_retraso = DATEDIFF(DAY, CAST(@fecha_vencimiento AS DATE), CAST(@ahora AS DATE));
            IF @dias_retraso < 1
                SET @dias_retraso = 1;
        END;

        DECLARE @id_deuda INT = NULL;
        DECLARE @monto_deuda DECIMAL(10,2) = NULL;
        DECLARE @fecha_fin_suspension DATETIME2(0) = NULL;

        IF @dias_retraso > 0
        BEGIN
            DECLARE @dias_suspension INT = dbo.fn_calcular_dias_suspension(@dias_retraso);
            DECLARE @suspension_vigente DATETIME2(0);

            SELECT @suspension_vigente = MAX(d.fecha_fin_suspension)
            FROM dbo.Deuda d
            INNER JOIN dbo.Prestamo p ON p.id_prestamo = d.id_prestamo
            WHERE p.id_lector = @id_lector
              AND p.id_prestamo <> @id_prestamo
              AND d.estado_deuda <> 'Anulada'
              AND d.fecha_fin_suspension IS NOT NULL;

            DECLARE @fecha_base DATETIME2(0) = CASE
                WHEN @suspension_vigente IS NOT NULL AND @suspension_vigente > @ahora
                    THEN @suspension_vigente
                ELSE @ahora
            END;

            SET @fecha_fin_suspension = DATEADD(DAY, @dias_suspension, @fecha_base);
            SET @monto_deuda = @dias_retraso * 5.00;

            INSERT INTO dbo.Deuda (tarifa_diaria, fecha_fin_suspension, estado_deuda, id_prestamo)
            VALUES (5.00, @fecha_fin_suspension, 'Pendiente', @id_prestamo);

            SET @id_deuda = CAST(SCOPE_IDENTITY() AS INT);

            UPDATE dbo.Lector
            SET estado_lector = 'Suspendido'
            WHERE id_lector = @id_lector;
        END;

        COMMIT TRANSACTION;

        SELECT
            @id_prestamo          AS id_prestamo,
            @ahora                AS fecha_devolucion_real,
            @dias_retraso         AS dias_retraso,
            @id_deuda             AS id_deuda,
            @monto_deuda          AS monto_deuda,
            @fecha_fin_suspension AS fecha_fin_suspension;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        ;THROW;
    END CATCH;
END;
GO
