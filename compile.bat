@echo off
setlocal enabledelayedexpansion
pushd "%~dp0"

if "%1"=="clean" goto do_clean
if "%1"=="--clean" goto do_clean
if "%1"=="/clean" goto do_clean
goto skip_clean

:do_clean
echo Cleaning .ico and .exe files...
del *.ico 2>nul
del *.exe 2>nul
popd
exit /b 0

:skip_clean

set "CSC_PATH=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC_PATH%" (
    set "CSC_PATH=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
)

if not exist "%CSC_PATH%" (
    echo Error: C# Compiler csc.exe not found.
    pause
    exit /b 1
)

set "REFS=/reference:System.Windows.Forms.dll /reference:System.Drawing.dll"

for %%F in (*.cs) do (
    set "FILE_NAME=%%~nF"
    set "TARGET=/target:winexe"
    set "OUT_NAME=%%~nF.exe"
    
    if "%%~nF"=="hello-cli" (
        set "TARGET=/target:exe"
    )
    if "%%~nF"=="hello-systray" (
        set "TARGET=/target:exe"
    )
    if "%%~nF"=="server" (
        set "OUT_NAME=serve.exe"
    )
    
    if not exist "%%~nF.ico" (
        if exist "%%~nF.png" (
            echo Generating %%~nF.ico from %%~nF.png...
            powershell -NoProfile -ExecutionPolicy Bypass -Command "Add-Type -AssemblyName System.Drawing; $png = [System.IO.File]::ReadAllBytes('%%~nF.png'); $bmp = [System.Drawing.Bitmap]::FromFile('%%~nF.png'); $w = if ($bmp.Width -ge 256) { 0 } else { $bmp.Width }; $h = if ($bmp.Height -ge 256) { 0 } else { $bmp.Height }; $bmp.Dispose(); $ico = New-Object Byte[] (22 + $png.Length); $ico[2] = 1; $ico[4] = 1; $ico[6] = $w; $ico[7] = $h; $ico[10] = 1; $ico[12] = 32; [System.Array]::Copy([System.BitConverter]::GetBytes($png.Length), 0, $ico, 14, 4); $ico[18] = 22; [System.Array]::Copy($png, 0, $ico, 22, $png.Length); [System.IO.File]::WriteAllBytes('%%~nF.ico', $ico)"
        )
    )
    
    echo Compiling %%F into !OUT_NAME!...
    if exist "%%~nF.ico" (
        "%CSC_PATH%" !TARGET! /win32icon:%%~nF.ico %REFS% /out:!OUT_NAME! %%F
    ) else (
        "%CSC_PATH%" !TARGET! %REFS% /out:!OUT_NAME! %%F
    )
    
    if !errorlevel! equ 0 (
        echo Success! Created !OUT_NAME!
    ) else (
        echo Compilation of %%F failed.
    )
    echo.
)

popd
