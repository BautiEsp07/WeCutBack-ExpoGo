/* We Cut Back | SQL Server | instalación inicial de desarrollo.
   Ejecutar en SSMS o sqlcmd (GO es separador de lotes).
   No borra datos existentes: si ya hay tablas, detiene la instalación.
   Los hashes demo son compatibles con PasswordHasher<Usuario> (Identity V3).
   No usar estas cuentas de prueba en producción.
   EF Core debe mapear este esquema; no usar EnsureCreated sobre esta BD.
*/
IF DB_ID(N'WeCutBack') IS NULL
    EXEC(N'CREATE DATABASE [WeCutBack]');
GO
USE [WeCutBack];
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET ARITHABORT ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;
SET NOCOUNT ON;
IF EXISTS (SELECT 1 FROM sys.tables WHERE schema_id=SCHEMA_ID(N'dbo'))
    THROW 50000, 'La base contiene tablas dbo. Utilice una base vacía o una migración revisada.', 1;
BEGIN TRY
BEGIN TRANSACTION;

CREATE TABLE dbo.Roles (
    Id int NOT NULL PRIMARY KEY,
    Nombre nvarchar(30) NOT NULL UNIQUE,
    CONSTRAINT CK_Roles_Nombre CHECK (Nombre IN (N'Cliente',N'Barbero',N'Administrador'))
);
CREATE TABLE dbo.Usuarios (
    Id int IDENTITY PRIMARY KEY,
    Email nvarchar(254) NOT NULL,
    EmailNormalizado AS UPPER(LTRIM(RTRIM(Email))) PERSISTED,
    Nombre nvarchar(150) NOT NULL,
    PasswordHash nvarchar(500) NOT NULL,
    RolId int NOT NULL REFERENCES dbo.Roles(Id),
    Activo bit NOT NULL DEFAULT 1,
    FechaCreacionUtc datetime2(0) NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE UNIQUE INDEX UX_Usuarios_Email ON dbo.Usuarios(EmailNormalizado);
CREATE TABLE dbo.Barberos (
    Id int IDENTITY PRIMARY KEY,
    UsuarioId int NOT NULL UNIQUE REFERENCES dbo.Usuarios(Id),
    IntervaloTurnosMinutos int NOT NULL DEFAULT 30,
    FotoUrl nvarchar(1000) NULL,
    Activo bit NOT NULL DEFAULT 1,
    CONSTRAINT CK_Barberos_Intervalo CHECK (IntervaloTurnosMinutos BETWEEN 5 AND 240 AND IntervaloTurnosMinutos % 5 = 0)
);
-- DiaSemana: ISO, lunes=1 ... sábado=6. Domingo no se admite.
CREATE TABLE dbo.HorariosBarbero (
    Id int IDENTITY PRIMARY KEY,
    BarberoId int NOT NULL REFERENCES dbo.Barberos(Id),
    DiaSemana tinyint NOT NULL,
    HoraInicio time(0) NOT NULL,
    HoraFin time(0) NOT NULL,
    Activo bit NOT NULL DEFAULT 1,
    CONSTRAINT UQ_Horario_Dia UNIQUE (BarberoId,DiaSemana),
    CONSTRAINT CK_Horario_Dia CHECK (DiaSemana BETWEEN 1 AND 6),
    CONSTRAINT CK_Horario_Activo CHECK (DiaSemana=6 OR Activo=1),
    CONSTRAINT CK_Horario_Rango CHECK (HoraInicio < HoraFin AND DATEPART(SECOND,HoraInicio)=0 AND DATEPART(SECOND,HoraFin)=0)
);
CREATE TABLE dbo.ExcepcionesBarbero (
    Id int IDENTITY PRIMARY KEY,
    BarberoId int NOT NULL REFERENCES dbo.Barberos(Id),
    Fecha date NOT NULL,
    CONSTRAINT UQ_ExcepcionesBarbero_Fecha UNIQUE (BarberoId,Fecha)
);
CREATE TABLE dbo.Servicios (
    Id int IDENTITY PRIMARY KEY,
    Nombre nvarchar(100) NOT NULL UNIQUE,
    Descripcion nvarchar(500) NULL,
    Precio decimal(12,2) NOT NULL,
    DuracionMinutos int NOT NULL,
    Activo bit NOT NULL DEFAULT 1,
    CONSTRAINT CK_Servicios_Precio CHECK (Precio>=0),
    CONSTRAINT CK_Servicios_Duracion CHECK (DuracionMinutos BETWEEN 5 AND 480 AND DuracionMinutos%5=0)
);
-- Cada barbero puede ofrecer servicios con duración personalizada (NULL = duración general).
CREATE TABLE dbo.BarberoServicios (
    BarberoId int NOT NULL REFERENCES dbo.Barberos(Id),
    ServicioId int NOT NULL REFERENCES dbo.Servicios(Id),
    DuracionMinutos int NULL,
    Activo bit NOT NULL DEFAULT 1,
    CONSTRAINT PK_BarberoServicios PRIMARY KEY (BarberoId,ServicioId),
    CONSTRAINT CK_BarberoServicios_Duracion CHECK (DuracionMinutos IS NULL OR (DuracionMinutos BETWEEN 5 AND 480 AND DuracionMinutos%5=0))
);
-- Inicio/Fin representan hora civil de la barbería (America/Montevideo), no UTC.
CREATE TABLE dbo.Turnos (
    Id int IDENTITY PRIMARY KEY,
    UsuarioId int NOT NULL REFERENCES dbo.Usuarios(Id),
    BarberoId int NOT NULL REFERENCES dbo.Barberos(Id),
    Inicio datetime2(0) NOT NULL,
    Fin datetime2(0) NOT NULL,
    Estado nvarchar(20) NOT NULL DEFAULT N'Confirmado',
    NombreCliente nvarchar(150) NOT NULL,
    NombreBarbero nvarchar(150) NOT NULL,
    Total decimal(12,2) NOT NULL,
    FechaCreacionUtc datetime2(0) NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT CK_Turnos_Rango CHECK (Inicio<Fin AND CONVERT(date,Inicio)=CONVERT(date,Fin)),
    CONSTRAINT CK_Turnos_Estado CHECK (Estado IN (N'Confirmado',N'Completado',N'Cancelado')),
    CONSTRAINT CK_Turnos_Total CHECK (Total>=0)
);
CREATE INDEX IX_Turnos_Barbero_Inicio ON dbo.Turnos(BarberoId,Inicio) INCLUDE (Fin,Estado,UsuarioId);
CREATE INDEX IX_Turnos_Usuario_Inicio ON dbo.Turnos(UsuarioId,Inicio);
CREATE TABLE dbo.TurnoServicios (
    TurnoId int NOT NULL REFERENCES dbo.Turnos(Id),
    ServicioId int NOT NULL REFERENCES dbo.Servicios(Id),
    NombreServicio nvarchar(100) NOT NULL,
    DuracionMinutos int NOT NULL,
    Precio decimal(12,2) NOT NULL,
    CONSTRAINT PK_TurnoServicios PRIMARY KEY (TurnoId,ServicioId),
    CONSTRAINT CK_TurnoServicios_Precio CHECK (Precio>=0),
    CONSTRAINT CK_TurnoServicios_Duracion CHECK (DuracionMinutos BETWEEN 5 AND 480 AND DuracionMinutos%5=0)
);
CREATE TABLE dbo.Productos (
    Id int IDENTITY PRIMARY KEY,
    Nombre nvarchar(150) NOT NULL,
    Descripcion nvarchar(1000) NOT NULL,
    Precio decimal(12,2) NOT NULL,
    Stock int NOT NULL,
    ImagenUrl nvarchar(1000) NULL,
    Activo bit NOT NULL DEFAULT 1,
    CONSTRAINT CK_Productos_Precio CHECK (Precio>=0),
    CONSTRAINT CK_Productos_Stock CHECK (Stock>=0)
);
CREATE TABLE dbo.Pedidos (
    Id int IDENTITY PRIMARY KEY,
    UsuarioId int NOT NULL REFERENCES dbo.Usuarios(Id),
    FechaUtc datetime2(0) NOT NULL DEFAULT SYSUTCDATETIME(),
    Estado nvarchar(25) NOT NULL DEFAULT N'PendienteDePago',
    Total decimal(12,2) NOT NULL,
    CONSTRAINT CK_Pedidos_Estado CHECK (Estado IN (N'PendienteDePago',N'Entregado',N'Cancelado')),
    CONSTRAINT CK_Pedidos_Total CHECK (Total>=0)
);
CREATE INDEX IX_Pedidos_Usuario ON dbo.Pedidos(UsuarioId,FechaUtc);
CREATE TABLE dbo.PedidoDetalles (
    PedidoId int NOT NULL REFERENCES dbo.Pedidos(Id),
    ProductoId int NOT NULL REFERENCES dbo.Productos(Id),
    NombreProducto nvarchar(150) NOT NULL,
    Cantidad int NOT NULL,
    PrecioUnitario decimal(12,2) NOT NULL,
    CONSTRAINT PK_PedidoDetalles PRIMARY KEY (PedidoId,ProductoId),
    CONSTRAINT CK_PedidoDetalles_Cantidad CHECK (Cantidad>0),
    CONSTRAINT CK_PedidoDetalles_Precio CHECK (PrecioUnitario>=0)
);
CREATE TABLE dbo.ImagenesInicio (
    Id int IDENTITY PRIMARY KEY,
    ImagenUrl nvarchar(1000) NOT NULL,
    TextoAlternativo nvarchar(250) NOT NULL,
    Orden int NOT NULL DEFAULT 0,
    Activo bit NOT NULL DEFAULT 1,
    CONSTRAINT CK_ImagenesInicio_Orden CHECK (Orden>=0)
);

INSERT dbo.Roles(Id,Nombre) VALUES (1,N'Cliente'),(2,N'Barbero'),(3,N'Administrador');
INSERT dbo.Usuarios(Email,Nombre,PasswordHash,RolId) VALUES
(N'Cliente@gmail.com', N'Cliente de prueba', N'AQAAAAIAAYagAAAAEGF9MxwPeVOsgZEKAzIksXd0klgSbDFLqAD0Fjj+61OF353dirCTsNbLULL+YY7mig==', 1),
(N'Mateo@gmail.com', N'Mateo Nassif', N'AQAAAAIAAYagAAAAENWsdho/Ixi6jr0B1CgoIrS+9xMAzvivAFzXmmITZCwyFPcHmpQ2XoylyEwvLzLZlQ==', 2),
(N'Joel@gmail.com', N'Joel Mayo', N'AQAAAAIAAYagAAAAEIUlCwYAdVAFTonxvmS6SNUY+trld1T574kb2/DaFvOaNm1R6CNEqX83STNfOYKTHQ==', 2),
(N'Thiago@gmail.com', N'Thiago Chevalier', N'AQAAAAIAAYagAAAAEMioxRSmMiqXsSY5pLsXBR5p6K5scWKxQ4LJW3fJ2eJy56jk4uzoRFd/Q6ecbHaCBg==', 2),
(N'Admin@gmail.com', N'Administrador', N'AQAAAAIAAYagAAAAEA3en8PqF1mgoHRRhDEfmWjrmPXCzBpmMsESK4zysOJ1tJ24xw68DwHDnJEz7Kh6gw==', 3);
INSERT dbo.Barberos(UsuarioId,IntervaloTurnosMinutos)
SELECT Id, CASE WHEN Email=N'Joel@gmail.com' THEN 60 ELSE 30 END
FROM dbo.Usuarios WHERE RolId=2;
INSERT dbo.HorariosBarbero(BarberoId,DiaSemana,HoraInicio,HoraFin,Activo)
SELECT b.Id,d.Dia,
    CASE WHEN u.Email=N'Joel@gmail.com' THEN '09:00' ELSE '10:00' END,
    CASE WHEN u.Email=N'Joel@gmail.com' THEN '21:00' WHEN u.Email=N'Thiago@gmail.com' THEN '20:00' ELSE '22:00' END,
    CASE WHEN d.Dia=6 AND u.Email=N'Joel@gmail.com' THEN 0 ELSE 1 END
FROM dbo.Barberos b JOIN dbo.Usuarios u ON u.Id=b.UsuarioId
CROSS JOIN (VALUES(1),(2),(3),(4),(5),(6)) d(Dia);
INSERT dbo.Servicios(Nombre,Descripcion,Precio,DuracionMinutos) VALUES
(N'Corte de cabello',N'Corte clásico o moderno.',500,30),
(N'Barba',N'Arreglo y perfilado de barba.',300,20),
(N'Cejas',N'Perfilado de cejas.',150,10);
INSERT dbo.BarberoServicios(BarberoId,ServicioId,DuracionMinutos)
SELECT b.Id,s.Id,CASE WHEN u.Email=N'Joel@gmail.com' AND s.Nombre=N'Corte de cabello' THEN 60 ELSE NULL END
FROM dbo.Barberos b JOIN dbo.Usuarios u ON u.Id=b.UsuarioId CROSS JOIN dbo.Servicios s;
INSERT dbo.Productos(Nombre,Descripcion,Precio,Stock,ImagenUrl) VALUES
(N'Cera mate',N'Cera de fijación media y acabado mate.',450,15,N'/images/productos/cera-mate.jpeg'),
(N'Peine profesional',N'Peine para uso diario.',180,20,N'/images/productos/peine-profesional.jpeg'),
(N'Pomada capilar',N'Pomada para peinar y dar forma.',520,10,N'/images/productos/pomada-capilar.jpeg');
-- No se inventan fotografías reales de los barberos. Cargar imágenes desde el panel de administración.
INSERT dbo.ImagenesInicio(ImagenUrl,TextoAlternativo,Orden) VALUES
(N'/images/cortes/corte-2.jpeg',N'Degradado lateral con textura y reflejos claros',0),
(N'/images/cortes/corte-1.jpeg',N'Mullet con degradado lateral y flequillo recto',1),
(N'/images/cortes/corte-3.jpeg',N'Mullet con color fucsia y barba perfilada',2),
(N'/images/cortes/corte-4.jpeg',N'Corte de textura rizada en tono plateado',3),
(N'/images/cortes/corte-5.jpeg',N'Corte con degradado lateral y volumen en la nuca',4);
COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
/* Reglas que requieren lógica transaccional de la API:
   - Crear los seis horarios por barbero (lunes-viernes activos; sábado opcional).
   - El usuario vinculado a Barberos tiene rol Barbero; desactivar ambos juntos.
   - Turnos: verificar horario, servicios activos, duración, fecha, permisos y solapamientos.
     Obtener sp_getapplock Exclusive/Transaction por recurso 'WeCutBack:Barbero:<id>'
     antes de leer disponibilidad y escribir turno/cambiar horarios o duración relevante.
     Usar la misma conexión y transacción; comprobar resultado >=0. Si falla, abortar.
     Si hay cambios globales de servicios que afectan turnos, coordinarlos con esos bloqueos.
   - Pedidos: actualización de stock condicionada (Stock>=cantidad) y pedido/detalles
     en una transacción, orden estable por ProductoId; revertir si no hay stock.
   - Totales, instantáneas y estados deben generarse/validarse del lado servidor.
   - Bajas lógicas y protección de historial. No insertar directamente desde la web.
*/
