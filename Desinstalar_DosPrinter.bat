@echo off
setlocal
title Desinstalador de DosPrinter
echo ============================================================
echo   Desinstalador de DosPrinter (Clipper / Harbour)
echo ============================================================
echo.
echo Este proceso realizara lo siguiente:
echo   1. Cerrara DosPrinter.exe si esta abierto.
echo   2. Quitara el inicio automatico con Windows.
echo   3. Desconectara el mapeo de LPT1.
echo   4. Eliminara la impresora virtual DosPrinterLPT1, su puerto
echo      y la carpeta C:\DosPrinter.
echo   5. Ofrecera eliminar las colas "(RAW)" creadas por DosPrinter.
echo   6. Borrara el registro y la configuracion de respaldo
echo      (%APPDATA%\DosPrinter).
echo.
set /p "CONFIRMAR=Deseas continuar con la desinstalacion? (S/N): "
if /I not "%CONFIRMAR%"=="S" (
    echo.
    echo Desinstalacion cancelada.
    pause
    exit /b 0
)

set "DP_BAT=%~f0"

echo.
echo [1/6] Cerrando DosPrinter.exe...
taskkill /F /IM DosPrinter.exe >nul 2>&1

echo [2/6] Quitando inicio automatico con Windows...
reg delete "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v "DosPrinter" /f >nul 2>&1

echo [3/6] Eliminando mapeo de LPT1 en tu sesion...
net use LPT1 /delete /y >nul 2>&1

echo [4/6] Eliminando impresora virtual DosPrinterLPT1...
echo       (Windows pedira permiso de Administrador)
call :run_admin_section ADMIN_CLEANUP

echo [5/6] Buscando colas "(RAW)" creadas por DosPrinter...
powershell -NoProfile -ExecutionPolicy Bypass -Command "$l = @(Get-Printer -ErrorAction SilentlyContinue | Where-Object { $_.Name -like '* (RAW)' -and ($_.Comment -eq 'Creado por DosPrinter' -or $_.DriverName -eq 'Generic / Text Only') }); if ($l.Count -gt 0) { $l | ForEach-Object { Write-Host ('        - ' + $_.Name) }; exit 1 } else { exit 0 }"
if errorlevel 1 goto ask_raw
echo       No se encontraron colas "(RAW)" de DosPrinter.
goto clean_user

:ask_raw
set /p "QUITAR_RAW=      Deseas eliminar las colas listadas arriba? (S/N): "
if /I not "%QUITAR_RAW%"=="S" goto clean_user
call :run_admin_section RAW_CLEANUP

:clean_user
echo [6/6] Borrando registro y configuracion de respaldo...
if exist "%APPDATA%\DosPrinter" rmdir /s /q "%APPDATA%\DosPrinter" >nul 2>&1

echo.
echo ============================================================
echo   DosPrinter ha sido desinstalado correctamente.
echo   Ya puedes borrar la carpeta donde guardaste DosPrinter.exe.
echo ============================================================
pause
exit /b 0

rem ------------------------------------------------------------------
rem  Ejecuta como Administrador el bloque PowerShell indicado (al final
rem  de este archivo, entre las marcas #BEGIN_<nombre> y #END_<nombre>).
rem ------------------------------------------------------------------
:run_admin_section
set "DP_SECTION=%~1"
powershell -NoProfile -ExecutionPolicy Bypass -Command "$t = [IO.File]::ReadAllText($env:DP_BAT); $b = '#BEGIN_' + $env:DP_SECTION; $e = '#END_' + $env:DP_SECTION; $i = $t.IndexOf($b); $j = $t.IndexOf($e); if ($i -lt 0 -or $j -lt 0) { Write-Host '      Error interno: bloque no encontrado.'; exit 1 }; $i += $b.Length; $code = $t.Substring($i, $j - $i); $enc = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($code)); try { Start-Process powershell -Verb RunAs -Wait -WindowStyle Hidden -ArgumentList ('-NoProfile -ExecutionPolicy Bypass -EncodedCommand ' + $enc) -ErrorAction Stop } catch { Write-Host '      Se cancelo el permiso de Administrador; este paso no se realizo.' }"
exit /b 0

rem ===== Bloques PowerShell (no se ejecutan directamente como .bat) =====

#BEGIN_ADMIN_CLEANUP
$ErrorActionPreference = 'SilentlyContinue'
$ports = @('C:\DosPrinter\Spool\lpt1.prn', 'C:\DosPrinter\Spool\dos_spool.prn')
$p = Get-Printer -Name 'DosPrinterLPT1'
if ($p) {
    $ports += $p.PortName
    Get-PrintJob -PrinterName 'DosPrinterLPT1' | Remove-PrintJob
    Remove-Printer -Name 'DosPrinterLPT1'
    Start-Sleep -Seconds 2
}
foreach ($pt in ($ports | Select-Object -Unique)) {
    if (Get-PrinterPort -Name $pt) { Remove-PrinterPort -Name $pt }
    if (Test-Path -LiteralPath $pt) { Remove-Item -LiteralPath $pt -Force }
}
if (Test-Path 'C:\DosPrinter') { Remove-Item 'C:\DosPrinter' -Recurse -Force }
# Solo si algo quedo bloqueado por el servicio de impresion, se reinicia como ultimo recurso
if (Test-Path 'C:\DosPrinter') {
    Restart-Service -Name Spooler -Force
    Start-Sleep -Seconds 2
    Remove-Item 'C:\DosPrinter' -Recurse -Force
}
#END_ADMIN_CLEANUP

#BEGIN_RAW_CLEANUP
$ErrorActionPreference = 'SilentlyContinue'
Get-Printer | Where-Object { $_.Name -like '* (RAW)' -and ($_.Comment -eq 'Creado por DosPrinter' -or $_.DriverName -eq 'Generic / Text Only') } | ForEach-Object {
    Get-PrintJob -PrinterName $_.Name | Remove-PrintJob
    Remove-Printer -Name $_.Name
}
#END_RAW_CLEANUP
