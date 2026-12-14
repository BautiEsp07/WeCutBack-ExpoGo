# Defensa oral — We Cut Back

## Recorrido recomendado

Mostrar Program.cs de API y Web, el diagrama del README y las tablas SQL. Reservar como cliente con Mateo y Joel; explicar sus duraciones distintas. Abrir TurnoService y Repository para explicar el bloqueo. Mostrar agenda profesional, compra y cancelación administrativa. Terminar con los scripts y VERIFICACION.md, distinguiendo pruebas HTTP de revisión visual pendiente.

## Arquitectura y lenguaje

**¿Por qué separar Web y API?** Para separar presentación, negocio y persistencia. Blazor no accede a SQL; otro cliente podría utilizar la misma API.

**¿Qué es Blazor WebAssembly?** Componentes C# ejecutados en el navegador mediante runtime .NET. HttpClient comunica con el backend.

**¿Qué hace un Controller?** Define rutas, recibe DTO, verifica autorización declarativa, obtiene identidad y llama al servicio. No consulta EF.

**¿Qué hace un Service?** Aplica reglas: disponibilidad, permisos sobre recursos, duración, stock y coordinación de transacciones.

**¿Qué hace Repository?** Encapsula consultas EF y persistencia. Su interfaz genérica evita repetir operaciones básicas por tabla; no decide reglas comerciales.

**¿Qué es un DTO?** Contrato HTTP. CrearTurnoDto recibe IDs y fecha, pero no un precio confiable. UsuarioDto no expone PasswordHash.

**¿Qué hace DbContext?** Mapea tablas, relaciones, tipos e índices y rastrea cambios. SaveChangesAsync envía INSERT/UPDATE correspondientes.

**¿Por qué no EnsureCreated?** El SQL proporcionado es la fuente del esquema, con índices y restricciones. No debe generarse un segundo esquema incompatible.

**¿Qué es DI?** Registrar implementaciones y pedir interfaces en constructores. AddScoped<IRepository, Repository> permite resolver la dependencia sin new manual.

**¿Qué significa Scoped?** Una instancia por solicitud HTTP en API. El contexto no se comparte entre solicitudes concurrentes.

**¿Async crea otro hilo?** No necesariamente. Await evita bloquear mientras termina I/O. No autoriza consultas paralelas sobre un DbContext.

**¿Dónde se ejecuta LINQ?** El predicado recibido por Repository se traduce a SQL antes de ToListAsync. Las operaciones posteriores sobre listas se ejecutan en memoria.

**¿Por qué decimal?** Es apropiado para importes con precisión decimal; corresponde a decimal(12,2).

**¿Cómo se comparte un DTO sin compartir la API?** MSBuild enlaza Contratos.cs para compilarlo en ambos proyectos. La web no referencia el ensamblado API ni EF.

## Base de datos e historial

**¿Qué es una FK?** Obliga a que exista el registro relacionado: Turnos.BarberoId apunta a Barberos.Id.

**¿Qué es una clave compuesta?** Varias columnas forman la identidad, como TurnoId/ServicioId. Impide duplicar el mismo servicio en el turno.

**¿Cómo se representa muchos a muchos?** BarberoServicios relaciona barberos y servicios con duración propia. TurnoServicios relaciona turnos y servicios con instantáneas históricas.

**¿Qué pasa si cambia un precio?** Solo se usa en nuevas operaciones; los detalles conservan el precio anterior.

**¿Por qué una baja lógica?** Mantiene FKs e historial. Activo=false oculta un elemento sin borrarlo.

**¿Cómo se evitan correos duplicados?** EmailNormalizado calculado e índice único, además de validación previa. El índice protege también la concurrencia.

## Autenticación y autorización

**¿Cómo se guarda una contraseña?** PasswordHasher genera un hash Identity V3 con sal y parámetros de derivación. VerifyHashedPassword comprueba la candidata; no descifra.

**¿Autenticación y autorización?** La primera verifica quién es el usuario; la segunda qué operaciones puede hacer.

**¿Por qué no basta ocultar botones?** Puede enviarse HTTP fuera de Blazor. La API comprueba roles y propiedad.

**¿Puede el registro crear un admin?** No. RegistrarAsync fija RolId=1 aunque se envíe otro campo.

**¿Cómo se protege la agenda de Joel frente a Mateo?** BarberoService.AutorizarAsync compara UsuarioId con Actor y solo exceptúa al administrador.

**¿Cómo se acumulan roles?** Endpoints de cliente aceptan cualquier autenticado; profesionales aceptan Barbero o Administrador; administración solo Administrador.

**¿Qué contiene JWT?** ID, nombre, rol, emisor, audiencia y vencimiento. La firma permite detectar cambios. La API también consulta que la cuenta esté activa.

**¿Qué ocurre al cerrar sesión?** Se elimina sessionStorage. No hay revocación individual de un token copiado; expira o queda inválido al desactivar la cuenta. La clave efímera cambia al reiniciar desarrollo.

**¿Dónde está la clave?** Se genera en memoria en Development; fuera de ese entorno debe inyectarse desde configuración externa, nunca Git.

## Métodos que hay que saber explicar

### TurnoService.DisponibilidadAsync

Obtiene el barbero activo, valida servicios y suma duraciones personalizadas o generales. Lee la jornada ISO, descarta días cerrados y pasado, obtiene turnos que intersectan el día y recorre inicios desde apertura por el intervalo.

La condición central es:

```csharp
inicio < t.Fin && fin > t.Inicio
```

Deben cumplirse ambas desigualdades. Intervalos adyacentes son válidos. Si existe 10:00–11:00, se rechaza 10:30–11:00 y se acepta 11:00–11:30.

**¿Intervalo es duración?** No. Intervalo define cada cuánto se ofrecen inicios. Corte 30 + barba 20 + cejas 10 ocupa 60, aunque se generen candidatos cada 30.

### TurnoService.CrearAsync

Abre transacción, bloquea catálogo y barbero, recalcula disponibilidad y rechaza con 409 si el horario ya no figura. Guarda cabecera para obtener TurnoId, luego detalles con valores históricos, y confirma.

**¿Por qué dos SaveChanges?** Los detalles necesitan el ID de la cabecera. Ambos guardados están dentro de una transacción: si el segundo falla, se revierte el primero.

**¿Por qué no lock de C#?** Solo coordina un proceso. sp_getapplock en SQL coordina varias instancias de API.

**¿Por qué recalcular al confirmar?** La disponibilidad mostrada puede haber cambiado por otra solicitud.

### BarberoService.GuardarHorariosAsync

Exige seis días sin repetir, lunes a viernes activos, entrada anterior a salida y minutos completos. Bajo el bloqueo del barbero comprueba que ningún turno futuro confirmado quede fuera del nuevo horario.

**¿Cambiar duración altera reservas?** No, TurnoServicios conserva la duración histórica. ConfigurarAsync afecta nuevas reservas.

### PedidoService.CrearAsync

Valida líneas, toma el bloqueo global de stock y lee productos desde SQL. Comprueba activo, cantidad y disponibilidad. Descuenta stock, calcula total, guarda cabecera/detalles y confirma. Un fallo revierte todo.

**¿Se confía en el precio del carrito?** No. La API usa precios SQL aunque se manipule localStorage.

### PedidoService.EstadoAsync

Solo PendienteDePago puede pasar a Entregado o Cancelado. Si ya está en el estado solicitado retorna sin actuar. Lee bajo el bloqueo de stock: dos cancelaciones no pueden devolver cantidades dos veces.

**¿Entregado significa pago electrónico?** No. El administrador confirma pago y retiro en el local.

### Repository.BloquearAsync

Usa sp_getapplock Exclusive/Transaction sobre la misma conexión y transacción de EF. Comprueba el código de retorno; si es negativo aborta. Commit o rollback libera el bloqueo.

**¿Cuál es el costo?** El bloqueo global de catálogo serializa confirmaciones y el de stock serializa escrituras de productos. Es deliberadamente sencillo para esta escala, no una solución de alto volumen.

## Frontend y archivos

**¿Cuándo aparece el modal?** Después de un POST exitoso. Un 409 refresca horarios y muestra error.

**¿Dónde persiste el carrito?** En localStorage; es una selección local. El pedido confirmado persiste en SQL.

**¿Dónde están las imágenes?** Archivos en wwwroot/uploads y URL/metadatos en SQL. Nombres GUID evitan usar rutas del usuario. La galería se obtiene de API.

**¿Qué valida la carga?** Tamaño máximo y firma básica PNG/JPEG/WebP. No decodifica completamente la imagen.

**¿Por qué America/Montevideo?** Las reservas son hora civil de la barbería; campos de creación se guardan UTC. Domingo no tiene horario.

## Límites y preguntas finales

**¿Qué se probó?** Restore/build, SQL real, cinco logins, permisos, reservas simultáneas, intersecciones parciales, jornadas, compras, rollback, devolución simultánea, CRUD/reativación, registro, perfil, imágenes, CORS e historial tras reinicio. Los scripts y VERIFICACION.md son evidencia.

**¿Se probó en celular?** No. Hay CSS responsive, pero el navegador automatizado no estuvo disponible. La compilación no sustituye la revisión visual.

**¿Qué falta antes de publicar?** Revisión visual, fotografías reales, HTTPS, clave estable externa, cuentas reales y respaldos de base más uploads.

**¿Qué mejoras propondrías?** Paginación, consultas de detalles por lote, DTO separado para editar barberos sin contraseña, recuperación de cuenta y pruebas visuales. No se presentan como implementadas.

