-- Actualización de una base ya instalada: agrega las excepciones por fecha.
USE [WeCutBack];
SET XACT_ABORT ON;
SET NOCOUNT ON;
IF DB_NAME() <> N'WeCutBack' OR OBJECT_ID(N'dbo.Barberos',N'U') IS NULL
    THROW 50000, 'Primero instale la base WeCutBack con database/WeCutBack.sql.', 1;
BEGIN TRY
    BEGIN TRANSACTION;
    IF OBJECT_ID(N'dbo.ExcepcionesBarbero',N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.ExcepcionesBarbero (
            Id int IDENTITY PRIMARY KEY,
            BarberoId int NOT NULL REFERENCES dbo.Barberos(Id),
            Fecha date NOT NULL,
            CONSTRAINT UQ_ExcepcionesBarbero_Fecha UNIQUE (BarberoId,Fecha)
        );
    END;
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
