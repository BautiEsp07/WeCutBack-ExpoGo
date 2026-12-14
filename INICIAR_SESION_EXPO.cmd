@echo off
setlocal
cd /d "%~dp0mobile"
if not exist "node_modules\expo\package.json" (
    call npm install
    if errorlevel 1 goto error
)
call npx expo login
if errorlevel 1 goto error
pause
exit /b 0
:error
echo No se pudo iniciar sesion en Expo.
pause
exit /b 1
