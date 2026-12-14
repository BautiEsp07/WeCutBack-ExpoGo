@echo off
setlocal
cd /d "%~dp0"
if exist "%ProgramFiles%\dotnet\dotnet.exe" set "PATH=%ProgramFiles%\dotnet;%PATH%"
where dotnet >nul 2>&1 || (echo Falta .NET 10 SDK. & pause & exit /b 1)
dotnet --list-sdks | findstr /r "^10\." >nul || (echo Falta .NET 10 SDK. & pause & exit /b 1)
where node >nul 2>&1 || (echo Instala Node.js LTS desde https://nodejs.org/ & pause & exit /b 1)
where npm >nul 2>&1 || (echo Falta npm. Reinstala Node.js LTS. & pause & exit /b 1)
node -e "const [a,b]=process.versions.node.split('.').map(Number);process.exit(a>22||(a===22&&b>=13)?0:1)" || (echo Expo SDK 58 requiere Node.js 22.13 o superior. & pause & exit /b 1)
echo IMPORTANTE: si tenes Iniciar.cmd abierto, detenelo con Ctrl+C antes de seguir.
echo Si Windows pide permiso de firewall, permite el acceso en redes privadas.
echo Iniciando API y Blazor en la red local...
set "WECUTBACK_EXPO=1"
start "We Cut Back - Servidor" cmd /k dotnet run --project WeCutBack.csproj
cd /d "%~dp0mobile"
if not exist "node_modules\expo\package.json" (
    echo Instalando dependencias de Expo. Se necesita Internet la primera vez.
    call npm install
    if errorlevel 1 goto error
)
echo.
echo Si Expo Go te pide iniciar sesion, usa la misma cuenta en el celular y en la PC.
echo Para iniciar sesion en la PC: abrir INICIAR_SESION_EXPO.cmd.
echo Escanea el QR desde Expo Go. Mantene ambas ventanas abiertas.
call npm start
if errorlevel 1 goto error
exit /b 0
:error
echo No se pudo iniciar Expo. Revisa el error anterior.
pause
exit /b 1
