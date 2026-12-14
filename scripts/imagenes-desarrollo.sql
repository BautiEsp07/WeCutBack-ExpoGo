USE WeCutBack;
IF NOT EXISTS(SELECT 1 FROM dbo.ImagenesInicio)
 INSERT dbo.ImagenesInicio(ImagenUrl,TextoAlternativo,Orden)
 VALUES(N'/images/provisional.svg',N'Imagen provisional · Reemplazar por fotografía de corte',1);
