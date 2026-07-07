/* ============================================================================
   GestionDeRadios - Datos iniciales (catalogos, roles, admin, parametros, vistas)
   Idempotente: usa MERGE / IF NOT EXISTS.
   ============================================================================ */
SET NOCOUNT ON;
GO
USE [GestionDeRadios];
GO

/* ---------- Catalogo de Estatus ----------
   Grupos: RECIBIDO, EN_PROCESO, TERMINADO, BAJA
   VisibleUsuario = 1 -> se muestra en la consulta publica del colaborador
*/
MERGE cat.Estatus AS d
USING (VALUES
    ('PENDIENTE',          N'Pendiente',                 'RECIBIDO',   10, '#9CA3AF', 0, 1),
    ('VENTANILLA',         N'En ventanilla',             'EN_PROCESO', 20, '#F59E0B', 0, 1),
    ('ENVIADO_PROVEEDOR',  N'Enviado a proveedor (PDS)', 'EN_PROCESO', 30, '#3B82F6', 0, 1),
    ('EN_REPARACION',      N'En reparacion',             'EN_PROCESO', 40, '#6366F1', 0, 1),
    ('REPARADO',           N'Reparado',                  'TERMINADO',  50, '#10B981', 0, 1),
    ('ASIGNADO',           N'Asignado',                  'TERMINADO',  60, '#14B8A6', 0, 1),
    ('ENTREGADO',          N'Entregado al usuario',      'TERMINADO',  70, '#22C55E', 1, 1),
    ('STOCK',              N'En stock',                  'TERMINADO',  80, '#0EA5E9', 0, 1),
    ('CAMBIO',             N'Cambio / reemplazo',        'TERMINADO',  90, '#8B5CF6', 0, 1),
    ('BAJA',               N'Baja',                      'BAJA',      100, '#EF4444', 1, 1),
    ('DECOMISADO',         N'Decomisado',                'BAJA',      110, '#B91C1C', 1, 1),
    ('NO_REPARADO',        N'No reparado',               'BAJA',      120, '#DC2626', 1, 1)
) AS s(Clave, Nombre, Grupo, Orden, Color, EsFinal, VisibleUsuario)
ON d.Clave = s.Clave
WHEN MATCHED THEN UPDATE SET
    Nombre = s.Nombre, Grupo = s.Grupo, Orden = s.Orden, Color = s.Color,
    EsFinal = s.EsFinal, VisibleUsuario = s.VisibleUsuario
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Clave, Nombre, Grupo, AplicaA, Orden, Color, EsFinal, VisibleUsuario, Activo)
    VALUES (s.Clave, s.Nombre, s.Grupo, 'AMBOS', s.Orden, s.Color, s.EsFinal, s.VisibleUsuario, 1);
GO

/* ---------- Roles ---------- */
MERGE seg.Rol AS d
USING (VALUES
    ('ADMIN',      N'Administrador', N'Control total: usuarios, catalogos, registros y reportes.'),
    ('CAPTURISTA', N'Capturista',    N'Registra y actualiza radios, accesorios y estatus.'),
    ('CONSULTA',   N'Consulta',      N'Solo lectura de registros y reportes.')
) AS s(Clave, Nombre, Descripcion)
ON d.Clave = s.Clave
WHEN MATCHED THEN UPDATE SET Nombre = s.Nombre, Descripcion = s.Descripcion
WHEN NOT MATCHED BY TARGET THEN INSERT (Clave, Nombre, Descripcion) VALUES (s.Clave, s.Nombre, s.Descripcion);
GO

/* ---------- Usuario administrador inicial ----------
   Usuario: admin   (contrasena temporal definida por quien despliega; se obliga a cambiarla)
   Hash PBKDF2-SHA256, 100000 iteraciones.
*/
IF NOT EXISTS (SELECT 1 FROM seg.Usuario WHERE Usuario = 'admin')
BEGIN
    INSERT INTO seg.Usuario (Usuario, NombreCompleto, Correo, PasswordHash, RolId, Activo, DebeCambiarPwd)
    SELECT 'admin', N'Administrador del sistema', NULL,
           'PBKDF2$SHA256$100000$YkdSJJHQUKeLTYIdOAVQ6g==$JOme8HnyW1mciif9gioQAgpLgRaVZq6U1ndaQcQlQA8=',
           r.RolId, 1, 1
    FROM seg.Rol r WHERE r.Clave = 'ADMIN';
END
GO

/* ---------- Parametros de la aplicacion ---------- */
MERGE dbo.Parametro AS d
USING (VALUES
    ('App.Nombre',            N'Gestion de Radios',                 N'Nombre visible de la aplicacion'),
    ('Folio.Prefijo.Orden',   N'OS',                                N'Prefijo de folio para ordenes de servicio'),
    ('Folio.Prefijo.Acces',   N'ACC',                               N'Prefijo de folio para accesorios'),
    ('Correo.Habilitado',     N'false',                             N'Activa el envio de correos (pendiente de configurar)'),
    ('Origen.Empleados.ConnString', N'',                            N'Cadena de conexion al origen de colaboradores (se configura en la app)')
) AS s(Clave, Valor, Descripcion)
ON d.Clave = s.Clave
WHEN NOT MATCHED BY TARGET THEN INSERT (Clave, Valor, Descripcion) VALUES (s.Clave, s.Valor, s.Descripcion);
GO

/* ============================================================================
   VISTA para la consulta del colaborador (por N de colaborador / ClaveNomina).
   Muestra el estatus actual de cada radio/orden del colaborador.
   ============================================================================ */
CREATE OR ALTER VIEW dbo.vw_ConsultaColaborador AS
SELECT
    os.OrdenServicioId,
    os.Folio,
    os.ClaveNomina,
    os.NombreColaborador,
    os.Fecha,
    r.Serie,
    r.NumeroInventario,
    r.Marca,
    r.Modelo,
    os.ObservacionesFalla,
    e.Clave        AS EstatusClave,
    e.Nombre       AS Estatus,
    e.Grupo        AS EstatusGrupo,
    e.Color        AS EstatusColor,
    e.EsFinal,
    os.FechaReparacion,
    os.ModificadoEn
FROM dbo.OrdenServicio os
JOIN cat.Estatus e ON e.EstatusId = os.EstatusId
LEFT JOIN dbo.Radio r ON r.RadioId = os.RadioId
WHERE e.VisibleUsuario = 1;
GO

/* ============================================================================
   VISTA resumen para dashboard: conteo por estatus y anio.
   ============================================================================ */
CREATE OR ALTER VIEW dbo.vw_ResumenEstatus AS
SELECT os.Anio, e.Grupo AS EstatusGrupo, e.Clave AS EstatusClave, e.Nombre AS Estatus,
       e.Color AS EstatusColor, COUNT(*) AS Total
FROM dbo.OrdenServicio os
JOIN cat.Estatus e ON e.EstatusId = os.EstatusId
GROUP BY os.Anio, e.Grupo, e.Clave, e.Nombre, e.Color;
GO

PRINT 'Datos iniciales cargados correctamente.';
GO
