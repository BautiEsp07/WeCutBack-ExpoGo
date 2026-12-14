-- Actualización de una base ya instalada. No recrea tablas ni elimina imágenes.
USE WeCutBack;
SET XACT_ABORT ON;
SET NOCOUNT ON;
BEGIN TRANSACTION;

DECLARE @Fotos TABLE (ImagenUrl nvarchar(1000), TextoAlternativo nvarchar(250), Orden int);
INSERT @Fotos VALUES
(N'/images/cortes/corte-2.jpeg',N'Degradado lateral con textura y reflejos claros',0),
(N'/images/cortes/corte-1.jpeg',N'Mullet con degradado lateral y flequillo recto',1),
(N'/images/cortes/corte-3.jpeg',N'Mullet con color fucsia y barba perfilada',2),
(N'/images/cortes/corte-4.jpeg',N'Corte de textura rizada en tono plateado',3),
(N'/images/cortes/corte-5.jpeg',N'Corte con degradado lateral y volumen en la nuca',4);

UPDATE i SET TextoAlternativo=f.TextoAlternativo, Orden=f.Orden, Activo=1
FROM dbo.ImagenesInicio i JOIN @Fotos f ON f.ImagenUrl=i.ImagenUrl;

INSERT dbo.ImagenesInicio(ImagenUrl,TextoAlternativo,Orden,Activo)
SELECT f.ImagenUrl,f.TextoAlternativo,f.Orden,1 FROM @Fotos f
WHERE NOT EXISTS(SELECT 1 FROM dbo.ImagenesInicio WITH(UPDLOCK,HOLDLOCK) WHERE ImagenUrl=f.ImagenUrl);

-- La ilustración anterior se conserva oculta; las fotografías cargadas por el usuario no se alteran.
UPDATE dbo.ImagenesInicio SET Activo=0 WHERE ImagenUrl=N'/images/provisional.svg';
COMMIT TRANSACTION;
