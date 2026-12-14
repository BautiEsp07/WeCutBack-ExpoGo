# Verificación

## Rediseño del inicio — 13/12/2026

- Portada de gran formato, galería editorial, servicios desde API y menú móvil.
- `dotnet build src/WeCutBack.Web/WeCutBack.Web.csproj --no-restore`: cero errores y advertencias.
- `node --check src/WeCutBack.Web/wwwroot/js/home.js`: sintaxis correcta.
- Revisión del código: flechas y miniaturas, teclado, deslizamiento táctil, reducción de movimiento y desconexión de observadores al abandonar la página.
- No se ejecutó una prueba visual en navegador; esa revisión sigue pendiente.

## Galería actualizada — 13/12/2026

- Se incorporaron las cinco fotos originales sin editarlas; foto 2 principal y fotos 1, 3, 4 y 5 en el carrusel inferior.
- Compilación completa correcta: cero errores y cero advertencias.
- Actualización SQL aplicada: cinco fotos activas en el orden esperado; ilustración anterior conservada inactiva.
- API verificada: cinco referencias; cada JPEG respondió HTTP 200 y tipo image/jpeg.
- Web y nueva hoja home.css respondieron HTTP 200 con ambos servidores iniciados mediante el iniciador.
- La navegación del carrusel se implementó en Blazor (flechas, miniaturas y teclado); no se comprobó visualmente en navegador en esta sesión.
- Se detuvieron los servidores temporales de verificación; iniciar con dotnet run desde la raíz.

Fecha: 12/12/2026. Windows, SDK .NET 10.0.401 y SQL Server Express, base WeCutBack.

## Ejecutado

Actualización del iniciador: se verificó `dotnet run` desde la raíz. Inició API y Web; /health confirmó SQL Server y la web respondió HTTP 200. Se envió Ctrl+C y se comprobó que ambos puertos quedaron libres. La compilación de la solución con el iniciador terminó sin errores ni advertencias.

- dotnet restore: correcto.
- dotnet build --no-restore: correcto, cero errores y cero advertencias en la última compilación completa registrada.
- SQL inicial instalado sobre base nueva; opciones SET del instalador definitivo corregidas para el índice calculado.
- GET /health: SQL Server conectado.
- node scripts/verificar.mjs: comprobaciones completadas.
- node scripts/verificar-adicional.mjs: comprobaciones completadas.
- Reinicio real de API y recuperación posterior de turnos/pedidos: persistencia verificada.

| Área | Evidencia |
|---|---|
| Identidad | Cinco logins, registro exclusivo Cliente, perfil y correo duplicado. |
| Autorización | 401 anónimo, 403 cliente en administración, 403 barbero en jornada ajena y 403 cancelación de reserva ajena. |
| Disponibilidad | Mateo 30 y Joel 60; tres servicios 60 minutos / UYU 950; domingo, pasado y sábado inactivo vacíos. |
| Concurrencia | Dos POST simultáneos para un mismo horario producen 200 y 409. |
| Superposición | Intersección parcial rechazada. |
| Horarios | Modificación incompatible rechazada; aceptada al cancelar; jornada original restaurada. |
| Historial | Cambio de duración afecta disponibilidad futura y conserva la duración del turno creado. |
| Compras | Stock descontado y estado PendienteDePago; falta de stock revierte todas las líneas. |
| Cancelación | Dos solicitudes simultáneas restituyen stock una sola vez. |
| CRUD | Alta, modificación, baja y reactivación de servicios, productos, imágenes y barberos; seis horarios al crear barbero. |
| Validación | Precio y stock negativos rechazados. |
| Archivos | PNG subido y servido; contenido falso rechazado. |
| CORS | Permite origen localhost:5200. |

Los primeros intentos del script PowerShell tuvieron problemas de serialización de arrays del propio script. Se sustituyó por Node.js, se restauró la jornada de Mateo y se cancelaron sus reservas de prueba. Los resultados anteriores corresponden a las ejecuciones completas posteriores.

## Datos conservados

Los scripts dejan historial cancelado y registros Prueba inactivos. El stock original se restituye al cancelar los pedidos. La prueba adicional conserva una cuenta Cliente @example.invalid y un PNG. No se eliminó información histórica.

## Pendiente de comprobación visual

El host devolvió “The browser access host is unavailable” y no había superficies nativas disponibles. No se afirma haber comprobado visualmente la interfaz, modal, accesibilidad o responsive. Se compiló Razor y se probaron endpoints reales.

Prueba manual recomendada:
1. Abrir localhost:5200 a ancho de escritorio y 375 px.
2. Ingresar como cliente, recorrer los tres pasos, volver atrás y confirmar.
3. Comprobar modal, cancelación, carrito y compra.
4. Ingresar como barbero y editar jornadas/duraciones.
5. Ingresar como admin, cargar fotos y recorrer las pantallas CRUD.
6. Revisar menú, foco, mensajes y desbordamientos.

No hubo despliegue público. La configuración actual es de desarrollo, con HTTP local, cuentas demo e imágenes provisionales.

El runtime compartido de ASP.NET Core sigue en 10.0.12; queda pendiente su actualización global antes de uso público, como explica el README. Las advertencias de NuGet se resolvieron con referencias corregidas, pero eso no actualiza el runtime del sistema.

