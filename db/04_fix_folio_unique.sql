/* ============================================================================
   Cambia la UNIQUE de Folio por un indice unico FILTRADO (permite varios NULL).
   Idempotente.
   ============================================================================ */
SET NOCOUNT ON;
GO
USE [GestionDeRadios];
GO

IF EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = 'UQ_OS_Folio')
    ALTER TABLE dbo.OrdenServicio DROP CONSTRAINT UQ_OS_Folio;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_OS_Folio' AND object_id = OBJECT_ID('dbo.OrdenServicio'))
    CREATE UNIQUE INDEX UX_OS_Folio ON dbo.OrdenServicio(Folio) WHERE Folio IS NOT NULL;
GO

IF EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = 'UQ_Acc_Folio')
    ALTER TABLE dbo.RegistroAccesorio DROP CONSTRAINT UQ_Acc_Folio;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_Acc_Folio' AND object_id = OBJECT_ID('dbo.RegistroAccesorio'))
    CREATE UNIQUE INDEX UX_Acc_Folio ON dbo.RegistroAccesorio(Folio) WHERE Folio IS NOT NULL;
GO

PRINT 'Indices unicos filtrados de Folio aplicados.';
GO
