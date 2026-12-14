# We Cut Back

> README de diseño y guía de defensa. Este documento describe la implementación propuesta, no una aplicación ya construida ni probada. Codex debe actualizarlo al finalizar con los nombres, comandos, rutas y comportamiento reales del proyecto.

## 1. Objetivo

Aplicación web para gestionar reservas de una barbería con tres barberos iniciales, catálogo de productos y administración. Se separa la interfaz Blazor del backend ASP.NET Core Web API y de la base SQL Server.

## 2. Arquitectura propuesta

```text
WeCutBack/
  WeCutBack.sln (o .slnx según SDK)
  src/
    WeCutBack.Api/
      Controllers/
      Services/Interfaces/
      Services/Implementations/
      Repositories/Interfaces/
      Repositories/Implementations/
      DTOs/
      Models/
      Data/
      Program.cs
      appsettings.json
    WeCutBack.Web/
      Pages/
      Components/
      Layout/
      Services/
      DTOs/
      Authentication/
      wwwroot/css/
      wwwroot/images/
      Program.cs
  database/WeCutBack.sql
  README.md
```

La web es Blazor WebAssembly independiente; la API es ASP.NET Core. Se puede usar un tercer proyecto de contratos compartidos si resulta útil, pero no es obligatorio. Adaptar esta estructura al proyecto de referencia si existe. C# y EF Core permiten modelar las relaciones de SQL Server.

Flujo: `Componente Blazor -> ApiService (HttpClient/JSON) -> Controller -> Service -> Repository -> DbContext -> SQL Server`. La respuesta recorre el camino inverso. La web nunca accede directamente a SQL Server.

- **Controller:** define rutas y métodos HTTP, recibe DTOs, verifica autorización y devuelve códigos de estado.
- **Service:** aplica las reglas de negocio, coordina repositorios y transacciones. Por ejemplo, calcula la disponibilidad y valida que un barbero pueda editar su propio horario.
- **Repository:** consulta y persiste entidades utilizando Entity Framework Core. No decide reglas comerciales.
- **DTO:** contrato de entrada o salida. Evita exponer entidades completas, hashes de contraseñas o permitir que el cliente determine precios y roles.
- **DbContext:** configura tablas, relaciones, índices y tipos SQL; gestiona el seguimiento de entidades y el guardado.
- **ApiService en Blazor:** encapsula solicitudes HTTP, transforma JSON en DTOs y gestiona errores; no contiene la lógica de negocio definitiva.
- **Program.cs:** registra dependencias, autenticación, autorización, CORS y configuración de cada proyecto. La inyección de dependencias permite recibir interfaces en constructores.

## 3. Roles y usuarios de demostración

Todas las contraseñas de prueba son `Demo1234`. Son exclusivamente para un entorno de desarrollo.

| Usuario | Rol |
|---|---|
| Cliente@gmail.com | Cliente |
| Mateo@gmail.com | Barbero: Mateo Nassif |
| Joel@gmail.com | Barbero: Joel Mayo |
| Thiago@gmail.com | Barbero: Thiago Chevalier |
| Admin@gmail.com | Administrador |

Cliente: reservar y comprar. Barbero: todas las funciones de cliente más ver su agenda y gestionar sus horarios, intervalo y duración de sus servicios. Administrador: todas las anteriores sobre cualquier barbero y gestión completa de servicios, barberos, productos, imágenes y pedidos.

La API autentica por correo y contraseña mediante `PasswordHasher<Usuario>`; el script contiene hashes compatibles con el formato Identity V3, no contraseñas en texto plano. No confundir el uso de PasswordHasher con una instalación completa de ASP.NET Core Identity. JWT firmado por el servidor contiene identidad y rol. El middleware valida el token, las acciones sensibles usan autorización por roles y el service verifica la propiedad del recurso. El identificador de usuario se obtiene del token, nunca de un ID arbitrario enviado por el cliente. La clave JWT y la conexión se guardan fuera del repositorio. Una cuenta desactivada debe quedar bloqueada también para operaciones con tokens previos.

## 4. Base de datos y relaciones

| Tabla | Responsabilidad |
|---|---|
| Roles | Tres perfiles del sistema. |
| Usuarios | Identidad, correo único, hash, nombre y rol. |
| Barberos | Perfil profesional, intervalo de inicio y foto; FK única a Usuarios. |
| HorariosBarbero | Un horario por día y barbero, de lunes a sábado; sábado opcional. |
| Servicios | Nombre, precio y duración general de cada servicio. |
| BarberoServicios | Relación N:M; duración personalizada opcional y disponibilidad por barbero. |
| Turnos | Reserva, cliente, barbero, inicio, fin, total y estado. |
| TurnoServicios | Servicios elegidos; copia histórica de nombre, duración y precio. |
| Productos | Catálogo, descripción, precio, imagen, stock y estado. |
| Pedidos | Compra, usuario, total y estado. |
| PedidoDetalles | Productos, cantidades y precios históricos. |
| ImagenesInicio | Galería administrable, orden, texto alternativo y visibilidad. |

Relaciones principales: Roles 1:N Usuarios; Usuarios 1:0..1 Barberos; Barberos 1:N HorariosBarbero; Barberos N:M Servicios; Usuarios 1:N Turnos; Barberos 1:N Turnos; Turnos N:M Servicios; Usuarios 1:N Pedidos; Pedidos N:M Productos.

Las claves primarias identifican registros; las foráneas garantizan que las referencias existan. Las restricciones CHECK impiden stock negativo, horas invertidas y estados inválidos. Los índices aceleran consultas por barbero, fecha y usuario. Una baja lógica conserva el historial; no se deben borrar registros referenciados. Las copias históricas permiten mostrar qué compró o reservó el usuario aunque cambie el catálogo.

El script instala la base `WeCutBack` en una instancia SQL Server y crea datos de demostración. No debe ejecutarse encima de una base poblada; se detiene si encuentra tablas dbo. Configurar el mapeo de EF Core para el esquema existente, incluidas las columnas calculadas, los tipos `decimal(12,2)`, `time(0)` y las claves compuestas. No ejecutar automáticamente `EnsureCreated` ni una migración inicial incompatible sobre este esquema. Documentar el flujo de migraciones para cambios futuros.

## 5. Cómo funciona la agenda

1. El cliente selecciona uno o más servicios activos.
2. La API muestra los barberos que pueden realizar todos esos servicios.
3. Selecciona fecha y barbero, y la API calcula las horas disponibles.
4. El servidor confirma la reserva después de revalidar todas las condiciones; solo entonces la interfaz muestra el modal de éxito.

### Algoritmo de disponibilidad

Buscar el horario del día del barbero. Si no trabaja, la lista queda vacía. Sumar la duración efectiva de cada servicio: usar la duración personalizada del barbero si existe y, en caso contrario, la duración del servicio general. Generar candidatos desde la hora de apertura, avanzando por el intervalo propio del barbero. Descartar candidatos pasados o cuyo fin exceda la hora de cierre. Excluir aquellos que se solapen con turnos no cancelados.

Dos intervalos se solapan cuando `inicioCandidato < finExistente && finCandidato > inicioExistente`. Una reserva que termina exactamente cuando otra comienza no se solapa.

Ejemplo: Mateo trabaja 10:00–22:00, intervalo 30 min y corte de 30 min. Joel trabaja 09:00–21:00, intervalo 60 min y corte de 60 min. Si Joel tiene una reserva 10:00–11:00, no ofrecer 10:00, pero 11:00 puede ser válido. Si el cliente añade barba de 20 min, el turno de Joel dura 80 min. El intervalo de comienzo sigue siendo 60 min, pero no significa que se puedan aceptar dos turnos solapados. Para una reserva de 80 minutos, el inicio a las 20:00 no cabe antes de las 21:00.

El día de semana se representa con lunes=1, sábado=6, domingo no disponible. No aceptar horarios invertidos ni domingo; lunes a viernes son obligatorios y sábado opcional. Se propone hora civil de Montevideo para agenda (Inicio y Fin) y UTC para auditoría. El cálculo de “ahora” debe convertir desde UTC en la API a la zona de la barbería.

### Concurrencia

Una consulta que devuelve un horario libre no garantiza que siga libre cuando el cliente confirma. La creación de turnos debe abrir una transacción y adquirir `sp_getapplock` exclusivo por barbero, con propietario `Transaction`, antes de consultar y guardar. Todas las escrituras relevantes de agenda y horarios deben respetar el mismo mecanismo. Si otro usuario reservó antes, el segundo recibe HTTP 409 y actualiza disponibilidad. Para cambios globales de servicios, adquirir los bloqueos de barberos afectados en orden estable o usar un mecanismo equivalente documentado. Un índice no basta para evitar solapamientos de intervalos arbitrarios.

No se deben cambiar horarios o desactivar barberos si dejan reservas futuras confirmadas sin solución; informar el conflicto y exigir resolverlas antes. Los cambios de duración/precio no alteran los turnos confirmados anteriores. La configuración de horarios no puede eliminar los cinco días obligatorios.

## 6. Agenda del barbero

La pantalla parte de la fecha actual en Montevideo y usa flechas para navegar por fechas reales, no solo nombres de días. Mostrar día y fecha, nombre del cliente y hora, ordenados ascendentemente. Agregar servicios y hora de fin si ayudan. En un día sin turnos, mostrar un estado vacío. El barbero solo ve y modifica su propio perfil profesional. El administrador puede elegir cualquier barbero. Cancelaciones y cambios de estado, si se implementan, deben respetar permisos, historial y las reglas de concurrencia.

## 7. Catálogo y compras

El catálogo muestra productos activos, imagen, nombre y precio. En el detalle se muestra también descripción y stock. Agregar al carrito con cantidad, editar o quitar, confirmar pedido. El cliente no puede enviar precios confiables: el servidor vuelve a consultar los productos y calcula el total. El stock se descuenta mediante una actualización condicionada `WHERE Stock >= cantidad`, junto con la creación del pedido y sus detalles dentro de una transacción. Procesar los productos por ID para reducir interbloqueos. Si falta stock, se revierte todo. Para evitar descontar dos veces, las solicitudes duplicadas deben prevenirse y las cancelaciones autorizadas deben reponer el stock exactamente una vez bajo transacción.

El flujo propuesto es pedido con pago y retiro en la barbería, no cobro electrónico. Los estados son PendienteDePago, Entregado y Cancelado. Administrador gestiona pedidos; no afirmar que un pedido está pagado si no se procesó el cobro.

## 8. Endpoints propuestos (verificar contra el código final)

| Método / ruta | Función |
|---|---|
| POST /api/auth/login | Autenticar y devolver token y usuario. |
| GET /api/servicios | Listar servicios activos. |
| GET /api/barberos?servicioIds=... | Listar barberos compatibles. |
| GET /api/barberos/{id}/disponibilidad?fecha=...&servicioIds=... | Calcular horas libres. |
| POST /api/turnos | Confirmar reserva. |
| GET /api/turnos/mios | Reservas del usuario autenticado. |
| GET /api/barberos/{id}/turnos?fecha=... | Agenda del barbero (propietario o administrador). |
| GET/PUT /api/barberos/{id}/horarios | Leer y editar horario completo autorizado. |
| PUT /api/barberos/{id}/configuracion | Intervalo y duraciones propias, autorización por propiedad. |
| GET /api/productos | Catálogo activo. |
| GET /api/productos/{id} | Detalle de producto. |
| POST /api/pedidos | Crear pedido. |
| GET /api/pedidos/mios | Consultar pedidos propios. |
| GET /api/imagenes-inicio | Galería de inicio. |
| POST/PUT/DELETE /api/admin/... | CRUD administrativo y acciones sobre pedidos e imágenes. |

GET consulta, POST crea, PUT actualiza, DELETE desactiva cuando hay historial. HTTP 200/201 indica éxito; 400 datos inválidos; 401 no autenticado; 403 sin permisos; 404 no encontrado; 409 conflicto de reserva o stock. El frontend debe manejar estos estados sin mostrar mensajes falsos de éxito.

## 9. Cómo ejecutar (propuesta, adaptar al resultado real)

1. Instalar un SDK .NET compatible con la solución y SQL Server; opcionalmente SSMS. Verificar `dotnet --list-sdks`.
2. Abrir `database/WeCutBack.sql` en SSMS y ejecutarlo contra la instancia elegida. O con sqlcmd: `sqlcmd -S localhost -E -b -i database/WeCutBack.sql` (adaptar nombre de instancia y autenticación).
3. Desde la raíz de la solución ejecutar `dotnet restore` y `dotnet build`.
4. Configurar la cadena de conexión y JWT en secretos de usuario de la API. Ejemplo local con autenticación integrada de Windows: `Server=localhost;Database=WeCutBack;Trusted_Connection=True;TrustServerCertificate=True;`. Ajustar instancia, cifrado y credenciales según entorno; TrustServerCertificate solo para desarrollo local.
5. Si no se inicializó antes, ejecutar `dotnet user-secrets init --project src/WeCutBack.Api`. Luego `dotnet user-secrets set "ConnectionStrings:DefaultConnection" "CADENA_LOCAL" --project src/WeCutBack.Api` y `dotnet user-secrets set "Jwt:Key" "CLAVE_ALEATORIA_SEGURA" --project src/WeCutBack.Api`. La clave debe tener al menos 32 bytes aleatorios para HS256. Definir issuer y audience de forma consistente.
6. En dos terminales: `dotnet run --project src/WeCutBack.Api` y `dotnet run --project src/WeCutBack.Web`.
7. Ajustar la URL base de API y los orígenes CORS a los puertos de los launch profiles reales. Abrir la URL de la web e iniciar sesión con las cuentas demo. Si corresponde, confiar en el certificado local mediante `dotnet dev-certs https --trust`.

## 10. Diseño

Paleta: terracota `#7F4B43`, azul `#164A64`, rosa claro `#FFCDBC`. Fondo claro, azul para navegación y texto principal, terracota para acciones y rosa para superficies secundarias; verificar contraste. Inicio con nombre y galería, sin eslóganes ni textos de relleno. Reservas con indicador de tres pasos. Diseño responsive, etiquetas de formulario, foco visible, mensajes de error y estados de carga. Usar fotografías aportadas por el usuario o placeholders claramente identificados, sin presentarlos como cortes reales de los tres barberos.

## 11. Pruebas que conviene demostrar

- Ingresar con las cinco cuentas; verificar los menús y que un cliente no pueda usar endpoints administrativos.
- Reservar el mismo corte con Mateo y Joel; verificar diferencias de duración e intervalo.
- Seleccionar varios servicios, una fecha pasada, domingo, sábado activo/inactivo y un turno cercano al cierre.
- Confirmar simultáneamente el mismo horario con dos solicitudes; solo una debe tener éxito.
- Reservar intervalos parcialmente superpuestos y adyacentes.
- Intentar que Mateo edite el horario de Joel y que el administrador edite ambos.
- Editar horarios con reservas confirmadas futuras y verificar que se rechacen cambios incompatibles.
- Comprar un producto, revisar stock, intentar comprar más que lo disponible y comprobar rollback de un pedido con varios productos.
- Probar CRUD administrativo, imágenes y conservación del historial.
- Reiniciar la aplicación para comprobar persistencia SQL Server.

## 12. Preguntas probables en la defensa

**¿Por qué separar API y web?** Para separar presentación de negocio y persistencia, reutilizar la API y facilitar mantenimiento y pruebas.

**¿Por qué usar interfaces?** Para desacoplar consumidores de implementaciones y permitir sustitución y pruebas mediante inyección de dependencias.

**¿Qué diferencia hay entre entidad y DTO?** Una entidad modela datos persistentes; un DTO define qué datos entran o salen de la API. No se devuelve PasswordHash al navegador.

**¿Por qué IQueryable y ToListAsync?** IQueryable permite construir la consulta antes de enviarla a SQL; ToListAsync la materializa de manera asíncrona.

**¿Cómo se evita una doble reserva?** Con la regla de solapamiento, revalidación y bloqueo transaccional por barbero. Consultar antes de reservar sin bloqueo deja una condición de carrera.

**¿Qué es una relación muchos a muchos?** Un turno contiene varios servicios y un servicio participa en muchos turnos; TurnoServicios representa esa relación y registra sus valores históricos.

**¿Qué diferencia hay entre autenticación y autorización?** Identificar quién inicia sesión frente a comprobar qué tiene permitido hacer.

**¿Qué sucede si cambia el precio de un producto?** Los futuros pedidos usan el nuevo precio; los detalles anteriores preservan el precio original.

**¿Por qué una transacción en compras?** El pedido y el descuento del stock deben confirmarse juntos o revertirse juntos.

**¿Dónde se calcula el horario disponible?** En el service de la API, consultando los repositorios; Blazor muestra la respuesta y el backend revalida al confirmar.

**¿Cuál es el límite de este diseño?** No incluye pago en línea ni fotos reales suministradas. La ejecución, compilación y pruebas de la aplicación todavía deben realizarse y documentarse. El SQL es un esquema inicial, no fue ejecutado en una instancia de SQL Server en esta entrega.
