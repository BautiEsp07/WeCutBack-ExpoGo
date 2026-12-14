# We Cut Back

Sistema de barbería en C#, ASP.NET Core Web API, Blazor WebAssembly, Entity Framework Core y SQL Server. Incluye reservas de uno o varios servicios, agendas individuales, compras con pago y retiro en el local y administración. Los datos de negocio persisten en SQL; los archivos subidos se guardan en disco y sus referencias en SQL.

## 1. Puesta en marcha

Requisitos: SDK .NET 10, SQL Server y navegador. Se detectó SDK 10.0.401 y SQL Server Express en esta computadora. Node.js 18+ es opcional, exclusivamente para ejecutar las pruebas HTTP.

La base **ya fue instalada** en `.\SQLEXPRESS`. No ejecutar nuevamente el instalador sobre esa base: rechaza bases que ya contienen tablas. Para una instalación nueva:

```powershell
sqlcmd -S ".\SQLEXPRESS" -E -C -I -b -i database/WeCutBack.sql
```

También puede ejecutarse el archivo desde SSMS. El usuario SQL necesita permisos para crear la base. El script contiene todas las tablas, restricciones y datos iniciales. No hay EnsureCreated ni migraciones automáticas.

Para agregar las excepciones de horarios a una base que ya existe, ejecutar `database/AgregarExcepcionesHorarios.sql` en esa misma instancia. El script agrega la tabla necesaria y se puede repetir. Las instalaciones nuevas con `database/WeCutBack.sql` ya la incluyen.

Desde la raíz de la solución:

```powershell
dotnet restore
dotnet build
```

Para iniciar todo desde la carpeta principal, basta con:

```powershell
dotnet run
```

El proyecto iniciador WeCutBack.csproj ejecuta la API y la web, muestra sus mensajes y detiene ambos servidores con Ctrl+C. Detecta los puertos ocupados para evitar iniciar copias. La lógica de negocio y los dos proyectos originales siguen separados.

En Windows también se puede iniciar desde PowerShell con `./Iniciar.cmd` o abriendo `Iniciar.cmd` con doble clic. Este archivo busca .NET en su carpeta de instalación aunque la terminal conserve el PATH anterior. Mantener su ventana abierta durante el uso y detener la aplicación con Ctrl+C antes de volver a iniciarla. La configuración de VS Code agrega .NET al PATH de las nuevas terminales de este proyecto.

También se pueden iniciar individualmente en dos terminales de VS Code:

```powershell
dotnet run --project src/WeCutBack.Api
```

```powershell
dotnet run --project src/WeCutBack.Web
```

Web: http://localhost:5200. API: http://localhost:5100. Conectividad SQL: http://localhost:5100/health. Si los servidores de esta sesión siguen activos, usar esas instancias; no iniciar copias sobre los mismos puertos. Las tareas de `.vscode/tasks.json` permiten compilar y ejecutar ambos proyectos.

La cadena de conexión está en `src/WeCutBack.Api/appsettings.json`, con autenticación integrada de Windows. Para otra instancia, ajustar Server. También puede reemplazarse mediante:

```powershell
$env:ConnectionStrings__DefaultConnection='Server=.\SQLEXPRESS;Database=WeCutBack;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True'
dotnet run --project src/WeCutBack.Api
```

TrustServerCertificate es una configuración para la instancia local de desarrollo. Para producción, configurar certificado válido, HTTPS, origen CORS, ApiUrl y clave JWT estable externa. La API exige Jwt:Key fuera de Development. Puede suministrarse con la variable `Jwt__Key` (mínimo 32 caracteres; usar un valor aleatorio fuerte). No escribirla en Git.

En Development se genera una clave criptográfica efímera por proceso. Reiniciar la API invalida las sesiones anteriores; los datos SQL permanecen. Para guardar una configuración local estable en secretos de usuario:

```powershell
dotnet user-secrets init --project src/WeCutBack.Api
dotnet user-secrets set "Jwt:Key" "REEMPLAZAR_POR_UN_VALOR_ALEATORIO_SEGURO" --project src/WeCutBack.Api
```

El texto del ejemplo es un marcador, no una clave para usar.

## 2. Cuentas de desarrollo

Contraseña común: **Demo1234**. El SQL contiene hashes Identity V3; la API verifica con PasswordHasher. No vuelve a crear usuarios al iniciar, por lo que no duplica cuentas.

| Nombre | Correo | Rol |
|---|---|---|
| Cliente de prueba | Cliente@gmail.com | Cliente |
| Mateo Nassif | Mateo@gmail.com | Barbero |
| Joel Mayo | Joel@gmail.com | Barbero |
| Thiago Chevalier | Thiago@gmail.com | Barbero |
| Administrador | Admin@gmail.com | Administrador |

Estas cuentas son exclusivamente para desarrollo. Los registros públicos reciben siempre Cliente.

## 3. Tecnologías y arquitectura

ASP.NET Core aporta HTTP, JWT, validación e inyección. Blazor WebAssembly ejecuta los componentes C# en el navegador. HttpClient envía solicitudes JSON. EF Core transforma expresiones LINQ en consultas parametrizadas. SQL Server aporta persistencia, claves, restricciones y bloqueos transaccionales.

El ZIP Reporteros se inspeccionó como referencia de organización, nombres, servicios, interfaces e inyección. No se modificó ni se copiaron funciones deportivas. Esta implementación usa SQL Server y WebAssembly independiente.

```mermaid
flowchart LR
 UI["Componente Blazor"] --> H["ApiService / HttpClient / JSON"]
 H --> C["Controller"]
 C --> S["Service"]
 S --> R["IRepository / Repository"]
 R --> D["AppDbContext / EF Core"]
 D --> SQL[("SQL Server")]
```

Los DTO están en `WeCutBack.Api/DTOs/Contratos.cs` y se compilan también en la web mediante un enlace MSBuild llamado DTOs/Contratos.cs. No se referencia el ensamblado API desde la web. Así se evita duplicar los contratos sin agregar otro proyecto.

```text
WeCutBack.slnx
WeCutBack.csproj (iniciador de ambos servidores)
database/WeCutBack.sql
scripts/
  Inicio.cs
  verificar.mjs
  verificar-adicional.mjs
  imagenes-desarrollo.sql
.vscode/tasks.json
src/
  WeCutBack.Api/
    Controllers/
      ApiController.cs, UsuarioController.cs, TurnoController.cs
      BarberoController.cs, CatalogoController.cs
      PedidoController.cs, ArchivoController.cs
    Services/
      IUsuarioService.cs / UsuarioService.cs
      ITurnoService.cs / TurnoService.cs
      IBarberoService.cs / BarberoService.cs
      ICatalogoService.cs / CatalogoService.cs
      IPedidoService.cs / PedidoService.cs
      Reglas.cs
    Repositories/IRepository.cs, Repository.cs
    DTOs/Contratos.cs
    Models/
      Rol.cs, Usuario.cs, Barbero.cs, HorarioBarbero.cs, ExcepcionBarbero.cs
      Servicio.cs, BarberoServicio.cs, Turno.cs, TurnoServicio.cs
      Producto.cs, Pedido.cs, PedidoDetalle.cs, ImagenInicio.cs
    Data/AppDbContext.cs
    wwwroot/images/provisional.svg
    wwwroot/uploads/ (se crea con las cargas)
    Properties/launchSettings.json
    Program.cs, appsettings.json, appsettings.Development.json
    WeCutBack.Api.csproj
  WeCutBack.Web/
    Authentication/Sesion.cs
    Services/ApiService.cs, CarritoService.cs
    DTOs/Contratos.cs (enlace de compilación)
    Components/Avisos.razor, Modal.razor, CargarImagen.razor, PaginaBase.cs
    Layout/MainLayout.razor
    Pages/
      Home.razor, Login.razor, Perfil.razor, Reservar.razor, Turnos.razor
      Profesional.razor, Productos.razor, Producto.razor
      Carrito.razor, Compras.razor, Admin.razor
      AdminCatalogo.razor, AdminBarberos.razor, AdminPedidos.razor
    wwwroot/css/app.css
    wwwroot/images/README.md
    wwwroot/index.html, appsettings.json
    Properties/launchSettings.json
    App.razor, _Imports.razor, Program.cs, WeCutBack.Web.csproj
README.md, DEFENSA.md, VERIFICACION.md
```

Los archivos originales WeCutBack.sql y README_WeCutBack.md de la raíz se conservan como entrada. La versión definitiva del SQL está en database; este README documenta el código real.

## 4. Responsabilidades

| Clase | Responsabilidad |
|---|---|
| ApiController | Obtener Actor y Admin de claims validados. |
| UsuarioController | Login, registro, perfil y listado administrativo de usuarios. |
| TurnoController | Disponibilidad, reserva, consulta y estados. |
| BarberoController | Consulta pública y edición autorizada por propiedad/rol. |
| CatalogoController | Rutas de servicios, productos e imágenes. |
| PedidoController | Compras y estados administrativos. |
| ArchivoController | Adaptador de carga: firma, tamaño y almacenamiento de archivos; no usa EF. |
| UsuarioService | PasswordHasher, JWT, registro exclusivo Cliente y perfil. |
| TurnoService | Algoritmo de disponibilidad, transacciones, historial y permisos de turnos. |
| BarberoService | Cuenta profesional, seis jornadas, excepciones por fecha, configuración y protección de reservas. |
| CatalogoService | Catálogo, DTO, URL de imágenes y coordinación con bloqueos. |
| PedidoService | Importes SQL, control de stock, transacciones y cancelación idempotente. |
| Reglas | Hora de Montevideo, validación de intervalos y URL. |
| Repository | Consultas EF, seguimiento, guardado, transacción y sp_getapplock. |
| AppDbContext | Tablas, claves, relaciones, índices, longitudes y tipos SQL. |
| Contratos.cs | DTO de entrada/salida y DataAnnotations; nunca expone hashes. |
| ApiService | Bearer JWT, HttpClient, JSON, multipart y errores HTTP. |
| Sesion | AuthenticationStateProvider y sessionStorage. |
| CarritoService | Cantidades locales en localStorage; no fija precios finales. |
| PaginaBase | Estado de carga y errores de las páginas. |
| MainLayout / App | Menús y rutas autorizadas. |

Se usa un repositorio genérico pequeño con interfaz porque las entidades comparten operaciones básicas. El negocio queda en servicios; no hay consultas EF en Controllers ni acceso SQL desde Blazor.

### Inyección de dependencias

Código real de Program.cs:

```csharp
builder.Services.AddScoped<IRepository, Repository>();
builder.Services.AddScoped<ITurnoService, TurnoService>();
```

El contenedor resuelve la interfaz del constructor. Scoped en API significa una instancia por solicitud, junto con su DbContext. No se comparte un contexto entre solicitudes.

### Async, LINQ y JSON

Fragmento de TurnoService:

```csharp
var propios = await repo.ListarAsync<BarberoServicio>(
    x => x.BarberoId == barberoId && x.Activo && ids.Contains(x.ServicioId));
```

IRepository recibe una expresión. Repository aplica Where y ToListAsync; EF traduce la condición a SQL. Después de materializar la lista, operaciones como Select o Any se ejecutan en memoria.

Await permite esperar I/O sin bloquear el hilo; no implica ejecutar accesos paralelos sobre un DbContext. ApiService usa JsonContent.Create y ReadFromJsonAsync. JSON transporta los DTO; nombres, totales y estados sensibles se determinan en servidor.

## 5. Modelo relacional

```mermaid
erDiagram
 Roles ||--o{ Usuarios : clasifica
 Usuarios ||--o| Barberos : profesional
 Barberos ||--|{ HorariosBarbero : trabaja
 Barberos ||--o{ ExcepcionesBarbero : exceptua
 Barberos ||--o{ BarberoServicios : ofrece
 Servicios ||--o{ BarberoServicios : configura
 Usuarios ||--o{ Turnos : reserva
 Barberos ||--o{ Turnos : atiende
 Turnos ||--|{ TurnoServicios : incluye
 Servicios ||--o{ TurnoServicios : historico
 Usuarios ||--o{ Pedidos : compra
 Pedidos ||--|{ PedidoDetalles : incluye
 Productos ||--o{ PedidoDetalles : historico
 ImagenesInicio {
  int Id PK
  string ImagenUrl
  string TextoAlternativo
  int Orden
  bool Activo
 }
```

TurnoServicios y PedidoDetalles son detalles históricos: guardan nombre, precio y, en turnos, duración. Cambiar el catálogo no cambia operaciones anteriores. Las tablas intermedias tienen PK compuestas que impiden duplicados. Usuarios tiene EmailNormalizado calculado e índice único.

AppDbContext configura decimal(12,2), time(0), datetime2(0), relaciones sin cascada y longitudes. Las restricciones CHECK se instalan con el SQL y permanecen activas. No se crea un esquema alternativo desde EF.

Inicio/Fin representan hora civil de America/Montevideo; FechaUtc y FechaCreacionUtc se guardan en UTC. DiaSemana usa lunes=1 a sábado=6; domingo no tiene jornada.

Las bajas lógicas usan Activo=false. No borran registros ni historial. Desactivar un barbero desactiva su usuario y exige resolver los turnos futuros confirmados.

## 6. Autenticación y roles

Login verifica PasswordHasher<Usuario> y genera JWT HS256 con ID, nombre, rol y ocho horas de vigencia. La API valida firma, emisor, audiencia y expiración, y comprueba que el usuario siga activo en cada solicitud autenticada.

La web lee el token para representar la identidad y menú; esto no autoriza operaciones del servidor. Sesion implementa AuthenticationStateProvider; App usa AuthorizeRouteView y las páginas restringidas llevan Authorize.

Cliente puede reservar, cancelar sus futuros turnos, comprar y editar su nombre. Barbero agrega su agenda, jornadas y duraciones. Administrador accede a todas las agendas y administra el sistema. Los permisos acumulativos se expresan con rutas autenticadas generales y Roles="Barbero,Administrador" para profesionales.

Registro público fija RolId=1 aunque se envíe otro rol en JSON. Los servicios comparan el UsuarioId del recurso con Actor; ocultar el menú no es la protección. Admin puede seleccionar un cliente para crearle una reserva.

Cerrar sesión borra sessionStorage. No revoca individualmente un JWT copiado: este expira o deja de ser válido al desactivar la cuenta. No hay recuperación de contraseña ni cambio de contraseña público.

## 7. Reservas: algoritmo y concurrencia

DisponibilidadAsync:
1. Obtener barbero activo y servicios seleccionados sin duplicados.
2. Comprobar que ofrece todos los servicios activos.
3. Sumar duración personalizada; si es nula, usar la general.
4. Leer la jornada del día; devolver vacío si no trabaja.
5. Generar candidatos desde apertura por IntervaloTurnosMinutos.
6. Descartar pasado y finales posteriores al cierre.
7. Leer reservas no canceladas que intersectan el día.
8. Descartar solapamientos y devolver horarios, duración e importe.

Condición real:

```csharp
if (inicio > Reglas.Ahora &&
    !existentes.Any(t => inicio < t.Fin && fin > t.Inicio))
    resultado.Horarios.Add(inicio);
```

10:00–11:00 bloquea 10:30–11:00, pero admite 11:00–11:30. Intervalo y duración son distintos: candidatos cada 30 minutos pueden corresponder a servicios que ocupan 60.

CrearAsync vuelve a calcular disponibilidad dentro de una transacción. Código real:

```csharp
await using var tx = await repo.TransaccionAsync();
await repo.BloquearAsync("WeCutBack:CatalogoServicios");
await repo.BloquearAsync("WeCutBack:Barbero:" + dto.BarberoId);
```

Repository.BloquearAsync utiliza sp_getapplock Exclusive con LockOwner Transaction y timeout de 10 segundos; un resultado negativo aborta. Funciona entre varios procesos API. La modificación de jornadas y duraciones usa el mismo recurso por barbero; la edición de servicios generales usa el bloqueo de catálogo.

Esta solución prioriza claridad para una barbería pequeña: el bloqueo de catálogo también serializa confirmaciones de distintos barberos. Se evita una carrera entre precio/duración global y reserva sin introducir coordinación compleja.

Si el horario ya no figura, devuelve 409; Reservar.razor actualiza los horarios. El modal se abre tras recibir el turno persistido, no antes. Cabecera y detalles se guardan juntos. Las instantáneas preservan precios y duraciones.

Cancelar cambia Estado sin borrar. Un cliente solo cancela su turno futuro. Admin puede cancelar o completar; completar requiere que haya finalizado. No se reabren estados terminales.

GuardarHorariosAsync valida seis días únicos, lunes a viernes activos, apertura anterior a cierre y minutos completos. Consulta los turnos futuros confirmados dentro del bloqueo y rechaza cambios que los dejen fuera. ConfigurarAsync modifica únicamente la configuración de nuevas reservas.

En Agenda profesional → Mis horarios, la opción Excepciones aparece debajo del sábado. El barbero marca o desmarca fechas en el calendario y pulsa Guardar excepciones. Esas fechas se guardan por barbero en SQL, sin cambiar la jornada semanal. Un cliente que elija una fecha marcada recibe el aviso de que el barbero no puede trabajar ese día y no obtiene horarios. La API también rechaza reservas directas en esas fechas. Una fecha con turnos futuros confirmados requiere resolverlos antes de bloquearla; el guardado comparte el bloqueo de reservas para evitar carreras.

## 8. Productos, carrito y pedidos

Productos muestra tarjetas y Producto el detalle, cantidad y stock. CarritoService conserva la selección en localStorage. No sustituye la base de datos: un pedido solo existe después del POST exitoso.

PedidoService.CrearAsync:
1. Validar líneas y evitar productos repetidos.
2. Abrir transacción y tomar WeCutBack:Stock.
3. Leer productos en orden estable y verificar activo/stock.
4. Calcular precios desde SQL y descontar cantidades.
5. Guardar pedido y detalles históricos.
6. Confirmar todo junto; cualquier fallo revierte toda la operación.

El bloqueo de stock también se usa para edición administrativa y cancelación. Solo PendienteDePago puede pasar a Entregado o Cancelado. Una segunda cancelación del mismo pedido retorna sin devolver stock otra vez. No se cancela un pedido ya entregado.

Entregado significa que el administrador verificó pago y retiro en el local. No se integra ni simula pago electrónico.

## 9. Imágenes y diseño

El inicio se rediseñó con una portada de gran formato, galería editorial y una sección breve de servicios. La referencia de dirección visual fue https://www.tesla.com/es_uy; se utilizaron únicamente las fotografías propias de la barbería. Los precios y duraciones se consultan en la API.

El menú se compacta en pantallas pequeñas. El carrusel avanza automáticamente cada cinco segundos y permite flechas, teclado y deslizamiento táctil. Al avanzar o retroceder manualmente, los cinco segundos vuelven a empezar. El módulo `wwwroot/js/home.js` usa IntersectionObserver para animaciones de entrada, desconecta sus observadores al salir de la página y mantiene el contenido visible si JavaScript no puede inicializarse. Las animaciones de entrada respetan `prefers-reduced-motion`; no hay desplazamiento forzado.

La galería obtiene ImagenesInicio desde API, ordenadas y filtradas por Activo. La primera fotografía es la principal de la portada; las restantes se muestran debajo en CarruselFotos, con una fotografía a la vez, flechas circulares, contador y navegación automática cada cinco segundos. El temporizador se detiene al salir de la página. El administrador puede reemplazar, ordenar, ocultar y agregar imágenes sin cambiar código.

Se incorporaron las cinco fotografías proporcionadas el 13/12/2026, copiadas sin modificar a `WeCutBack.Api/wwwroot/images/cortes`. La foto 2 tiene orden 0 y aparece como principal; las fotos 1, 3, 4 y 5 forman el carrusel. Para cambiar la principal, asignar a otra fotografía el menor valor de Orden desde Administración → Imágenes de inicio.

Las fotografías de pomada capilar, peine profesional y cera mate se guardan en `WeCutBack.Api/wwwroot/images/productos` y se muestran completas tanto en el catálogo como en el detalle. Para una base existente, `database/ActualizarFotosProductos.sql` asigna las tres imágenes. Las instalaciones nuevas ya tienen esas rutas en `database/WeCutBack.sql`.

`database/WeCutBack.sql` incluye estas referencias para instalaciones nuevas. Para una base ya instalada, `database/ActualizarGaleria.sql` incorpora las cinco fotos sin duplicarlas y oculta la ilustración provisional, sin eliminarla. Esta actualización ya se aplicó en esta computadora. Las imágenes originales del Escritorio se conservaron.

Carga PNG/JPEG/WebP hasta 5 MB, validación de firma binaria básica, nombre GUID y almacenamiento en wwwroot/uploads. SQL guarda la referencia. No es una validación de decodificación completa. Los archivos reemplazados se conservan para no romper referencias; respaldar uploads junto con SQL.

Variables CSS: terracota #7F4B43, azul #164A64 y rosa #FFCDBC. Se implementaron breakpoints a 900 y 600 px. La verificación visual quedó pendiente por falta de acceso al navegador automatizado; compilación Razor no equivale a prueba interactiva.

## 10. Endpoints

Prefijo http://localhost:5100. Los campos completos están en DTOs/Contratos.cs.

| Método / ruta | Entrada o salida | Permiso |
|---|---|---|
| POST /api/auth/login | LoginDto → SesionDto | Público |
| POST /api/auth/registro | RegistroDto → UsuarioDto | Público |
| GET /api/auth/perfil | UsuarioDto | Propio |
| PUT /api/auth/perfil | PerfilDto → UsuarioDto | Propio |
| GET /api/auth/usuarios | UsuarioDto[] activos | Admin |
| GET /api/servicios | ServicioDto[]; ?todos=true | Público; todos solo admin |
| POST /api/servicios | ServicioDto → ID | Admin |
| PUT /api/servicios/{id} | ServicioDto → ID | Admin |
| GET /api/barberos | BarberoDto[]; ?todos=true | Público; todos solo admin |
| POST /api/barberos | GuardarBarberoDto → ID | Admin |
| PUT /api/barberos/{id} | GuardarBarberoDto → ID | Admin |
| GET /api/barberos/{id}/horarios | HorarioDto[] | Propietario/admin |
| PUT /api/barberos/{id}/horarios | Seis HorarioDto → 204 | Propietario/admin |
| PUT /api/barberos/{id}/configuracion | ConfiguracionDto → 204 | Propietario/admin |
| GET /api/turnos/disponibilidad | barberoId, fecha, servicios → DisponibilidadDto | Autenticado |
| POST /api/turnos | CrearTurnoDto → TurnoDto | Autenticado |
| GET /api/turnos | Propios; barberoId y fecha para agenda | Propio/propietario/admin |
| PUT /api/turnos/{id}/estado | EstadoDto → 204 | Cancelar propio futuro/admin |
| GET /api/productos | ProductoDto[]; ?todos=true | Público; todos solo admin |
| GET /api/productos/{id} | ProductoDto activo | Público |
| POST /api/productos | ProductoDto → ID | Admin |
| PUT /api/productos/{id} | ProductoDto → ID | Admin |
| GET /api/pedidos | PedidoDto[]; ?todos=true | Propio; todos solo admin |
| POST /api/pedidos | CrearPedidoDto → PedidoDto | Autenticado |
| PUT /api/pedidos/{id}/estado | Cancelado/Entregado → 204 | Admin |
| GET /api/imagenes-inicio | ImagenDto[]; ?todos=true | Público; todos solo admin |
| POST /api/imagenes-inicio | ImagenDto → ID | Admin |
| PUT /api/imagenes-inicio/{id} | ImagenDto → ID | Admin |
| POST /api/archivos | Multipart campo archivo → {url} | Admin |
| GET /health | Conectividad SQL | Público |

Altas: 200 con DTO/ID. No hay DELETE: baja y reactivación usan PUT con Activo. 400 validación, 401 sesión, 403 permisos, 404 inexistente y 409 conflicto. Fallos internos se registran en servidor y devuelven mensaje genérico.

Ejemplo: /api/turnos/disponibilidad?barberoId=1&fecha=2026-12-28&servicios=1&servicios=2. Fecha/hora de reserva: 2026-12-28T10:00:00, hora civil de Uruguay.

## 11. Recorridos completos

**Reserva:** Reservar.razor arma CrearTurnoDto → ApiService.Post envía JSON y Bearer JWT → TurnoController obtiene Actor/Admin → TurnoService.CrearAsync bloquea y valida → Repository consulta vía AppDbContext → SQL guarda cabecera/detalles → Commit → TurnoDto JSON → modal. El cliente no determina precio ni duración.

**Compra:** Carrito.razor envía ProductoId/Cantidad → PedidoController pasa identidad → PedidoService lee precio y stock SQL → Repository guarda pedido/detalles y stock dentro de la transacción → Commit → PedidoDto → se vacía el carrito y se indica pago pendiente.

## 12. Pruebas y diagnóstico

Con API iniciada:

```powershell
node scripts/verificar.mjs
node scripts/verificar-adicional.mjs
```

Los scripts modifican la base de desarrollo. Conservan turnos/pedidos cancelados y catálogo/barberos inactivos identificados como Prueba. La prueba adicional conserva una cuenta Cliente con correo @example.invalid y un archivo PNG. No usarlos en producción.

Ver VERIFICACION.md para resultados reales y DEFENSA.md para estudiar.

| Problema | Resolución |
|---|---|
| SQL no conecta | Revisar MSSQL$SQLEXPRESS, instancia y permisos Windows; consultar /health. |
| Base con tablas | El instalador no es una migración. No borrar datos para forzarlo. |
| QUOTED_IDENTIFIER | Usar SQL definitivo y sqlcmd -I. |
| 401 tras reinicio | Volver a ingresar; cambia la clave efímera. |
| CORS | Mantener localhost:5200 o ajustar origen API y ApiUrl web. |
| Puerto ocupado | Usar/detener la instancia existente antes de iniciar otra. |
| Build no copia ejecutable | Detener la API antes de recompilar. |
| Sin horarios | Revisar día, servicios activos, duración, cierre y reservas. |
| Jornada rechazada | Resolver turnos futuros incompatibles. |
| Stock insuficiente | Actualizar cantidades; toda la operación se revierte. |
| Imágenes ausentes | Conservar uploads y revisar URL/visibilidad. |

Antes de uso público faltan revisión visual manual, configuración HTTPS, claves estables y respaldos. No se implementaron recuperación de contraseña, notificaciones ni pagos externos.

El runtime compartido instalado es ASP.NET Core 10.0.12. Actualizarlo a 10.0.16 o posterior antes de exponer la aplicación: actualizar paquetes NuGet no reemplaza el runtime de la máquina. Véase el [aviso de Microsoft publicado en GitHub](https://github.com/advisories/GHSA-rqwp-67g9-2w53). No se modificó la instalación global de .NET.

