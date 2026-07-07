/* ============================================================================
   GestionDeRadios - Esquema de base de datos
   Servidor destino: NVO02WINGTETI03\SQLEXPRESS,1433
   Base de datos   : GestionDeRadios
   Autor           : Sistema de Gestion de Radios (TI)
   Notas:
     - Idempotente: se puede volver a ejecutar sin error (guarda con IF OBJECT_ID).
     - NO toca la base de colaboradores (esa es solo lectura y externa).
   ============================================================================ */

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

USE [GestionDeRadios];
GO

/* ---------- Esquemas ---------- */
IF SCHEMA_ID('cat') IS NULL EXEC('CREATE SCHEMA [cat] AUTHORIZATION [dbo];');
IF SCHEMA_ID('seg') IS NULL EXEC('CREATE SCHEMA [seg] AUTHORIZATION [dbo];');
GO

/* ============================================================================
   CATALOGO: Estatus
   ============================================================================ */
IF OBJECT_ID('cat.Estatus') IS NULL
BEGIN
    CREATE TABLE cat.Estatus (
        EstatusId       INT IDENTITY(1,1) NOT NULL,
        Clave           NVARCHAR(40)  NOT NULL,   -- codigo estable (ENTREGADO, BAJA, ...)
        Nombre          NVARCHAR(80)  NOT NULL,   -- etiqueta para mostrar
        Grupo           NVARCHAR(30)  NOT NULL,   -- RECIBIDO / EN_PROCESO / TERMINADO / BAJA
        AplicaA         NVARCHAR(10)  NOT NULL CONSTRAINT DF_Estatus_AplicaA DEFAULT('AMBOS'), -- RADIO / ACCESORIO / AMBOS
        Orden           INT           NOT NULL CONSTRAINT DF_Estatus_Orden DEFAULT(0),
        Color           NVARCHAR(9)   NULL,       -- #RRGGBB para dashboard
        EsFinal         BIT           NOT NULL CONSTRAINT DF_Estatus_EsFinal DEFAULT(0),
        VisibleUsuario  BIT           NOT NULL CONSTRAINT DF_Estatus_VisUser DEFAULT(1),
        Activo          BIT           NOT NULL CONSTRAINT DF_Estatus_Activo DEFAULT(1),
        CONSTRAINT PK_Estatus PRIMARY KEY (EstatusId),
        CONSTRAINT UQ_Estatus_Clave UNIQUE (Clave)
    );
END
GO

/* ============================================================================
   SEGURIDAD: Roles y Usuarios de la aplicacion
   ============================================================================ */
IF OBJECT_ID('seg.Rol') IS NULL
BEGIN
    CREATE TABLE seg.Rol (
        RolId       INT IDENTITY(1,1) NOT NULL,
        Clave       NVARCHAR(30)  NOT NULL,  -- ADMIN / CAPTURISTA / CONSULTA
        Nombre      NVARCHAR(60)  NOT NULL,
        Descripcion NVARCHAR(200) NULL,
        CONSTRAINT PK_Rol PRIMARY KEY (RolId),
        CONSTRAINT UQ_Rol_Clave UNIQUE (Clave)
    );
END
GO

IF OBJECT_ID('seg.Usuario') IS NULL
BEGIN
    CREATE TABLE seg.Usuario (
        UsuarioId       INT IDENTITY(1,1) NOT NULL,
        Usuario         NVARCHAR(60)  NOT NULL,   -- nombre de login
        NombreCompleto  NVARCHAR(120) NOT NULL,
        Correo          NVARCHAR(150) NULL,
        PasswordHash    NVARCHAR(400) NOT NULL,   -- formato PBKDF2$SHA256$iter$saltB64$hashB64
        RolId           INT           NOT NULL,
        Activo          BIT           NOT NULL CONSTRAINT DF_Usuario_Activo DEFAULT(1),
        DebeCambiarPwd  BIT           NOT NULL CONSTRAINT DF_Usuario_CambiaPwd DEFAULT(1),
        UltimoAcceso    DATETIME2(0)  NULL,
        CreadoEn        DATETIME2(0)  NOT NULL CONSTRAINT DF_Usuario_CreadoEn DEFAULT(SYSDATETIME()),
        CONSTRAINT PK_Usuario PRIMARY KEY (UsuarioId),
        CONSTRAINT UQ_Usuario_Login UNIQUE (Usuario),
        CONSTRAINT FK_Usuario_Rol FOREIGN KEY (RolId) REFERENCES seg.Rol(RolId)
    );
END
GO

/* ============================================================================
   COLABORADOR: cache local del origen externo (solo lectura del origen).
   Se llena/actualiza al consultar por ClaveNomina. Guarda correo/ext manuales.
   ============================================================================ */
IF OBJECT_ID('dbo.Colaborador') IS NULL
BEGIN
    CREATE TABLE dbo.Colaborador (
        ClaveNomina     NVARCHAR(20)  NOT NULL,   -- = "N COL" del Excel
        EmpClave        NVARCHAR(30)  NULL,
        Empresa         NVARCHAR(30)  NULL,
        Paterno         NVARCHAR(100) NULL,
        Materno         NVARCHAR(100) NULL,
        Nombre          NVARCHAR(100) NULL,
        NombreCompleto  AS (LTRIM(RTRIM(
                            ISNULL(Nombre,'') + ' ' + ISNULL(Paterno,'') + ' ' + ISNULL(Materno,'')
                          ))) PERSISTED,
        Departamento    NVARCHAR(150) NULL,
        Puesto          NVARCHAR(150) NULL,
        Correo          NVARCHAR(150) NULL,       -- capturado a mano (el origen no lo trae)
        Extension       NVARCHAR(20)  NULL,
        FechaBaja       DATE          NULL,       -- si el colaborador esta dado de baja en RH
        ActualizadoEn   DATETIME2(0)  NOT NULL CONSTRAINT DF_Colab_Act DEFAULT(SYSDATETIME()),
        CONSTRAINT PK_Colaborador PRIMARY KEY (ClaveNomina)
    );
END
GO

/* ============================================================================
   RADIO: el equipo fisico. Un radio puede tener varias ordenes en el tiempo.
   ============================================================================ */
IF OBJECT_ID('dbo.Radio') IS NULL
BEGIN
    CREATE TABLE dbo.Radio (
        RadioId             INT IDENTITY(1,1) NOT NULL,
        Serie               NVARCHAR(60)  NULL,   -- numero de serie fisico
        NumeroInventario    NVARCHAR(60)  NULL,   -- columna "ID" del Excel (patrimonial)
        Marca               NVARCHAR(60)  NULL,
        Modelo              NVARCHAR(80)  NULL,
        Canal               NVARCHAR(60)  NULL,
        Observaciones       NVARCHAR(400) NULL,
        CreadoEn            DATETIME2(0)  NOT NULL CONSTRAINT DF_Radio_CreadoEn DEFAULT(SYSDATETIME()),
        CONSTRAINT PK_Radio PRIMARY KEY (RadioId)
    );
    -- Serie unica cuando existe (permite varios NULL)
    CREATE UNIQUE INDEX UX_Radio_Serie ON dbo.Radio(Serie) WHERE Serie IS NOT NULL;
    CREATE INDEX IX_Radio_Inventario ON dbo.Radio(NumeroInventario);
END
GO

/* ============================================================================
   ORDEN DE SERVICIO: registro principal de reparacion (RADIOS 2022..2025).
   ============================================================================ */
IF OBJECT_ID('dbo.OrdenServicio') IS NULL
BEGIN
    CREATE TABLE dbo.OrdenServicio (
        OrdenServicioId     INT IDENTITY(1,1) NOT NULL,
        Folio               NVARCHAR(30)  NULL,       -- folio interno generado por la app (OS-2026-0001)
        RadioId             INT           NULL,
        Fecha               DATE          NOT NULL,
        Anio                AS (YEAR(Fecha)) PERSISTED,
        -- Snapshot del colaborador al momento del registro (como venia en el Excel)
        ClaveNomina         NVARCHAR(20)  NULL,
        NombreColaborador   NVARCHAR(150) NULL,
        Correo              NVARCHAR(150) NULL,
        Extension           NVARCHAR(20)  NULL,
        Departamento        NVARCHAR(150) NULL,
        -- Datos de la falla / servicio
        ObservacionesFalla  NVARCHAR(600) NULL,
        EstatusId           INT           NOT NULL,
        FechaReparacion     DATE          NULL,
        PaseSalida          NVARCHAR(60)  NULL,
        FolioBaja           NVARCHAR(60)  NULL,
        TicketRecuperacion  NVARCHAR(60)  NULL,
        Ods                 NVARCHAR(60)  NULL,
        PartesEmpleadas     NVARCHAR(300) NULL,
        Listado             NVARCHAR(200) NULL,
        ResguardoObserv     NVARCHAR(400) NULL,
        TicketAsignacion    NVARCHAR(60)  NULL,
        -- Trazabilidad / origen
        Origen              NVARCHAR(20)  NOT NULL CONSTRAINT DF_OS_Origen DEFAULT('APP'), -- APP / IMPORT
        HojaOrigen          NVARCHAR(40)  NULL,       -- p.ej. RADIOS 2025
        NumeroOrigenExcel   INT           NULL,       -- columna "No." del Excel
        CreadoPor           NVARCHAR(100) NULL,
        CreadoEn            DATETIME2(0)  NOT NULL CONSTRAINT DF_OS_CreadoEn DEFAULT(SYSDATETIME()),
        ModificadoPor       NVARCHAR(100) NULL,
        ModificadoEn        DATETIME2(0)  NULL,
        CONSTRAINT PK_OrdenServicio PRIMARY KEY (OrdenServicioId),
        CONSTRAINT FK_OS_Radio    FOREIGN KEY (RadioId)     REFERENCES dbo.Radio(RadioId),
        CONSTRAINT FK_OS_Estatus  FOREIGN KEY (EstatusId)   REFERENCES cat.Estatus(EstatusId),
        CONSTRAINT FK_OS_Colab    FOREIGN KEY (ClaveNomina) REFERENCES dbo.Colaborador(ClaveNomina)
    );
    CREATE UNIQUE INDEX UX_OS_Folio ON dbo.OrdenServicio(Folio) WHERE Folio IS NOT NULL;
    CREATE INDEX IX_OS_ClaveNomina ON dbo.OrdenServicio(ClaveNomina);
    CREATE INDEX IX_OS_Estatus     ON dbo.OrdenServicio(EstatusId);
    CREATE INDEX IX_OS_Anio        ON dbo.OrdenServicio(Anio);
    CREATE INDEX IX_OS_Fecha       ON dbo.OrdenServicio(Fecha);
    CREATE INDEX IX_OS_Radio       ON dbo.OrdenServicio(RadioId);
END
GO

/* ============================================================================
   REGISTRO DE ACCESORIOS (hoja "Accesorios de Radios 2026").
   ============================================================================ */
IF OBJECT_ID('dbo.RegistroAccesorio') IS NULL
BEGIN
    CREATE TABLE dbo.RegistroAccesorio (
        RegistroAccesorioId INT IDENTITY(1,1) NOT NULL,
        Folio               NVARCHAR(30)  NULL,
        Fecha               DATE          NOT NULL,
        Anio                AS (YEAR(Fecha)) PERSISTED,
        Departamento        NVARCHAR(150) NULL,
        Cantidad            INT           NULL,
        Articulo            NVARCHAR(120) NULL,
        TipoModelo          NVARCHAR(120) NULL,
        Marca               NVARCHAR(60)  NULL,
        ModeloRadio         NVARCHAR(80)  NULL,
        Recuperar           NVARCHAR(20)  NULL,       -- Si / No / N/A
        ClaveNomina         NVARCHAR(20)  NULL,
        NombreColaborador   NVARCHAR(150) NULL,
        Correo              NVARCHAR(150) NULL,
        Extension           NVARCHAR(20)  NULL,
        FolioBaja           NVARCHAR(60)  NULL,
        Solicitud           NVARCHAR(60)  NULL,
        Requisicion         NVARCHAR(60)  NULL,
        TicketRecuperacion  NVARCHAR(60)  NULL,
        EstatusId           INT           NOT NULL,
        Ticket              NVARCHAR(60)  NULL,
        SeguimientoFolio    NVARCHAR(120) NULL,
        Origen              NVARCHAR(20)  NOT NULL CONSTRAINT DF_Acc_Origen DEFAULT('APP'),
        HojaOrigen          NVARCHAR(40)  NULL,
        CreadoPor           NVARCHAR(100) NULL,
        CreadoEn            DATETIME2(0)  NOT NULL CONSTRAINT DF_Acc_CreadoEn DEFAULT(SYSDATETIME()),
        ModificadoPor       NVARCHAR(100) NULL,
        ModificadoEn        DATETIME2(0)  NULL,
        CONSTRAINT PK_RegistroAccesorio PRIMARY KEY (RegistroAccesorioId),
        CONSTRAINT FK_Acc_Estatus FOREIGN KEY (EstatusId)   REFERENCES cat.Estatus(EstatusId),
        CONSTRAINT FK_Acc_Colab   FOREIGN KEY (ClaveNomina) REFERENCES dbo.Colaborador(ClaveNomina)
    );
    CREATE UNIQUE INDEX UX_Acc_Folio ON dbo.RegistroAccesorio(Folio) WHERE Folio IS NOT NULL;
    CREATE INDEX IX_Acc_ClaveNomina ON dbo.RegistroAccesorio(ClaveNomina);
    CREATE INDEX IX_Acc_Estatus     ON dbo.RegistroAccesorio(EstatusId);
    CREATE INDEX IX_Acc_Anio        ON dbo.RegistroAccesorio(Anio);
END
GO

/* ============================================================================
   HISTORIAL DE ESTATUS: un registro por cada cambio (ordenes y accesorios).
   Exactamente uno de OrdenServicioId / RegistroAccesorioId debe estar presente.
   ============================================================================ */
IF OBJECT_ID('dbo.HistorialEstatus') IS NULL
BEGIN
    CREATE TABLE dbo.HistorialEstatus (
        HistorialEstatusId   BIGINT IDENTITY(1,1) NOT NULL,
        OrdenServicioId      INT           NULL,
        RegistroAccesorioId  INT           NULL,
        EstatusAnteriorId    INT           NULL,
        EstatusNuevoId       INT           NOT NULL,
        Comentario           NVARCHAR(500) NULL,
        UsuarioId            INT           NULL,
        CreadoEn             DATETIME2(0)  NOT NULL CONSTRAINT DF_Hist_CreadoEn DEFAULT(SYSDATETIME()),
        CONSTRAINT PK_HistorialEstatus PRIMARY KEY (HistorialEstatusId),
        CONSTRAINT FK_Hist_OS      FOREIGN KEY (OrdenServicioId)     REFERENCES dbo.OrdenServicio(OrdenServicioId),
        CONSTRAINT FK_Hist_Acc     FOREIGN KEY (RegistroAccesorioId) REFERENCES dbo.RegistroAccesorio(RegistroAccesorioId),
        CONSTRAINT FK_Hist_EstAnt  FOREIGN KEY (EstatusAnteriorId)   REFERENCES cat.Estatus(EstatusId),
        CONSTRAINT FK_Hist_EstNue  FOREIGN KEY (EstatusNuevoId)      REFERENCES cat.Estatus(EstatusId),
        CONSTRAINT FK_Hist_Usuario FOREIGN KEY (UsuarioId)           REFERENCES seg.Usuario(UsuarioId),
        CONSTRAINT CK_Hist_UnaRef  CHECK (
            (OrdenServicioId IS NOT NULL AND RegistroAccesorioId IS NULL) OR
            (OrdenServicioId IS NULL AND RegistroAccesorioId IS NOT NULL)
        )
    );
    CREATE INDEX IX_Hist_OS  ON dbo.HistorialEstatus(OrdenServicioId);
    CREATE INDEX IX_Hist_Acc ON dbo.HistorialEstatus(RegistroAccesorioId);
END
GO

/* ============================================================================
   ADJUNTOS: evidencias/fotos/documentos (uso futuro).
   ============================================================================ */
IF OBJECT_ID('dbo.Adjunto') IS NULL
BEGIN
    CREATE TABLE dbo.Adjunto (
        AdjuntoId            INT IDENTITY(1,1) NOT NULL,
        OrdenServicioId      INT           NULL,
        RegistroAccesorioId  INT           NULL,
        NombreArchivo        NVARCHAR(260) NOT NULL,
        Ruta                 NVARCHAR(500) NULL,       -- ruta en disco/servidor
        TipoMime             NVARCHAR(100) NULL,
        TamanoBytes          BIGINT        NULL,
        CreadoPor            NVARCHAR(100) NULL,
        CreadoEn             DATETIME2(0)  NOT NULL CONSTRAINT DF_Adj_CreadoEn DEFAULT(SYSDATETIME()),
        CONSTRAINT PK_Adjunto PRIMARY KEY (AdjuntoId),
        CONSTRAINT FK_Adj_OS  FOREIGN KEY (OrdenServicioId)     REFERENCES dbo.OrdenServicio(OrdenServicioId),
        CONSTRAINT FK_Adj_Acc FOREIGN KEY (RegistroAccesorioId) REFERENCES dbo.RegistroAccesorio(RegistroAccesorioId)
    );
END
GO

/* ============================================================================
   NOTIFICACION: bitacora de correos al usuario (uso futuro, hoy no se envia).
   ============================================================================ */
IF OBJECT_ID('dbo.Notificacion') IS NULL
BEGIN
    CREATE TABLE dbo.Notificacion (
        NotificacionId       BIGINT IDENTITY(1,1) NOT NULL,
        OrdenServicioId      INT           NULL,
        RegistroAccesorioId  INT           NULL,
        Destinatario         NVARCHAR(200) NOT NULL,
        Asunto               NVARCHAR(200) NOT NULL,
        Cuerpo               NVARCHAR(MAX) NULL,
        Estado               NVARCHAR(20)  NOT NULL CONSTRAINT DF_Notif_Estado DEFAULT('PENDIENTE'), -- PENDIENTE/ENVIADO/ERROR
        Error                NVARCHAR(500) NULL,
        CreadoEn             DATETIME2(0)  NOT NULL CONSTRAINT DF_Notif_CreadoEn DEFAULT(SYSDATETIME()),
        EnviadoEn            DATETIME2(0)  NULL,
        CONSTRAINT PK_Notificacion PRIMARY KEY (NotificacionId),
        CONSTRAINT FK_Notif_OS  FOREIGN KEY (OrdenServicioId)     REFERENCES dbo.OrdenServicio(OrdenServicioId),
        CONSTRAINT FK_Notif_Acc FOREIGN KEY (RegistroAccesorioId) REFERENCES dbo.RegistroAccesorio(RegistroAccesorioId)
    );
END
GO

/* ============================================================================
   PARAMETRO: configuracion clave/valor de la aplicacion.
   ============================================================================ */
IF OBJECT_ID('dbo.Parametro') IS NULL
BEGIN
    CREATE TABLE dbo.Parametro (
        Clave        NVARCHAR(80)  NOT NULL,
        Valor        NVARCHAR(500) NULL,
        Descripcion  NVARCHAR(300) NULL,
        ModificadoEn DATETIME2(0)  NOT NULL CONSTRAINT DF_Param_Mod DEFAULT(SYSDATETIME()),
        CONSTRAINT PK_Parametro PRIMARY KEY (Clave)
    );
END
GO

PRINT 'Esquema GestionDeRadios creado/verificado correctamente.';
GO
