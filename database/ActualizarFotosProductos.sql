-- Asigna las fotografías proporcionadas a los tres productos del catálogo.
USE [WeCutBack];
SET XACT_ABORT ON;
SET NOCOUNT ON;
IF DB_NAME() <> N'WeCutBack' OR OBJECT_ID(N'dbo.Productos',N'U') IS NULL
    THROW 50000, 'Primero instale la base WeCutBack con database/WeCutBack.sql.', 1;

UPDATE p SET ImagenUrl = fotos.ImagenUrl
FROM dbo.Productos p
JOIN (VALUES
    (N'Pomada capilar',N'/images/productos/pomada-capilar.jpeg'),
    (N'Peine profesional',N'/images/productos/peine-profesional.jpeg'),
    (N'Cera mate',N'/images/productos/cera-mate.jpeg')
) fotos(Nombre,ImagenUrl) ON fotos.Nombre = p.Nombre;
GO
