# We Cut Back — Expo Go (Android/iOS)

## Inicio rápido en Windows

1. Extraé el ZIP completo. Si ya tenías We Cut Back funcionando, no borres esa carpeta ni vuelvas a ejecutar el SQL. Esta versión apunta a la misma base `WeCutBack` en `.\SQLEXPRESS`, tal como el proyecto recibido. Si habías cambiado la cadena de conexión local, conservá ese ajuste. Si habías subido imágenes que solo existen en `src/WeCutBack.Api/wwwroot/uploads`, copiá esa carpeta de tu proyecto anterior: no venía incluida en el ZIP original.
2. Instalá Node.js LTS (22.13 o superior), Expo Go SDK 58 y mantené tu .NET SDK 10 y SQL Server existentes. Conectá la PC y el teléfono a la misma red privada. Actualizá Expo Go si es necesario.
3. Cerrá las instancias anteriores de la API/web (Ctrl+C). Abrí `INICIAR_EXPO.cmd` con doble clic. Se abren el servidor ASP.NET/Blazor y Metro; la primera vez se descargan dependencias por Internet. Si Windows pide permisos, autorizá las redes privadas solamente. No cierres ninguna de las dos ventanas.
4. Escaneá el QR de Metro desde Expo Go. Si Expo pide cuenta, iniciá sesión en la app y ejecutá `INICIAR_SESION_EXPO.cmd` con esa misma cuenta (luego reiniciá Metro si hace falta). La cuenta Expo es distinta de la cuenta de la barbería.
5. La app detecta la IP de la PC automáticamente. Si aparece la pantalla de conexión, ejecutá `ipconfig` en Windows, buscá la IPv4 de Ethernet o Wi-Fi activa y escribila en la app. Ejemplo: `192.168.1.10`. Si los servidores todavía están compilando, pulsá Reintentar cuando estén escuchando.

## Si necesitás arrancar manualmente desde PowerShell

Terminal 1 (raíz):

```powershell
$env:WECUTBACK_EXPO='1'
dotnet run --project WeCutBack.csproj
```

Terminal 2 (raíz):

```powershell
cd mobile
npm install
npx expo login  # si Expo Go pide iniciar sesión
npx expo start --go --lan
```

Para la web original, el archivo `Iniciar.cmd` sigue funcionando de la misma manera (sin habilitar LAN). No uses ambos iniciadores al mismo tiempo: comparten los puertos 5100 y 5200.

## Diagnóstico

- Comprobá en la PC `http://localhost:5100/health` (debe informar que SQL Server está conectado) y `http://localhost:5200` (debe cargar la web).
- En el navegador del teléfono abrí `http://IP_DE_PC:5200` y `http://IP_DE_PC:5100/health`. Si no abren, es un problema de conexión al servidor, no de Expo. Verificá la misma red, que no sea Wi-Fi de invitados, VPN desactivada y firewall de Windows. Los puertos TCP 5100, 5200 y el de Metro (8081 por defecto) deben permitir tráfico de red privada. No desactives el firewall ni abras puertos del router a Internet.
- Si el QR no funciona por versión, instalá Expo Go SDK 58 desde https://expo.dev/go. Si npm informa dependencias incompatibles, ejecutá `npx expo install --fix` dentro de `mobile` y volvé a iniciar Metro.
- En Android, mantené actualizado Android System WebView y Chrome para que Blazor WebAssembly pueda ejecutarse. En iOS, autorizá red local para Expo Go si se solicita.
- El proyecto necesita conexión al servidor y a SQL Server: no es offline. Esta configuración usa HTTP local para demostración; no debe exponerse a Internet ni a redes públicas.

## Arquitectura y alcance

Expo SDK 58 + React Native + react-native-webview. Se mantiene toda la aplicación Blazor dentro de la vista web nativa, sin duplicar sus reglas de negocio. Se conserva la API C#, Entity Framework, JWT, servicios, repositorios, modelos, SQL, páginas Razor, CSS y flujos existentes. No es una reimplementación del frontend con componentes React Native nativos.

Cambios: `mobile/`, perfiles de ejecución Expo para la API y la web, selección del perfil en `scripts/Inicio.cs`, resolución del host de API a partir del host real de Blazor, CORS limitado a los orígenes locales de la PC en modo Expo, iniciadores y exclusión de archivos generados móviles.

## Pruebas de aceptación a realizar en el dispositivo

- Inicio, navegación, login, registro, cierre de sesión y perfil.
- Reserva de varios servicios, selección de profesional, fecha/hora, confirmación, mis turnos y cancelaciones según reglas existentes.
- Catálogo, detalle, carrito, compra, historial de compras.
- Barbero: agenda, horarios, excepciones, servicios y duración.
- Administrador: catálogo, imágenes, galería, barberos y pedidos.
- Validar que los cambios realizados desde móvil se vean en la web y viceversa.

Validación en el entorno de entrega: comprobaciones estáticas de los archivos y pruebas unitarias de resolución de direcciones. No se pudo ejecutar .NET, SQL Server, instalar npm (sin acceso al registro) ni abrir Expo Go en un teléfono. Las pruebas funcionales anteriores están pendientes de ejecución real.
