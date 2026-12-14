@echo off
setlocal
cd /d "%~dp0"

if exist "%ProgramFiles%\dotnet\dotnet.exe" (
    set "PATH=%ProgramFiles%\dotnet;%PATH%"
)

where dotnet >nul 2>&1
if errorlevel 1 (
    echo No se encontro .NET. Instala el SDK de .NET 10 y vuelve a abrir este archivo.
    pause
    exit /b 1
)

dotnet --list-sdks | findstr /r "^10\." >nul
if errorlevel 1 (
    echo Falta el SDK de .NET 10. Instalalo desde https://dotnet.microsoft.com/download/dotnet/10.0
    pause
    exit /b 1
)

echo Iniciando We Cut Back. Mantene esta ventana abierta mientras usas la aplicacion.
dotnet run --project "%~dp0WeCutBack.csproj"
set "resultado=%ERRORLEVEL%"

if not "%resultado%"=="0" (
    echo.
    echo No se pudo iniciar la aplicacion. El error aparece arriba.
    pause
)

exit /b %resultado%
