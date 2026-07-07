/* ============================================================================
   GestionDeRadios - Preparacion para importacion del historico
   Agrega columnas para conservar el texto original del Excel (idempotente).
   ============================================================================ */
SET NOCOUNT ON;
GO
USE [GestionDeRadios];
GO

IF COL_LENGTH('dbo.OrdenServicio', 'EstatusOriginal') IS NULL
    ALTER TABLE dbo.OrdenServicio ADD EstatusOriginal NVARCHAR(120) NULL;
GO

IF COL_LENGTH('dbo.RegistroAccesorio', 'EstatusOriginal') IS NULL
    ALTER TABLE dbo.RegistroAccesorio ADD EstatusOriginal NVARCHAR(120) NULL;
GO

PRINT 'Columnas EstatusOriginal verificadas.';
GO
