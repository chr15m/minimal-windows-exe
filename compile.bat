@echo off
pushd "%~dp0"

set "CSC_PATH=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC_PATH%" (
    set "CSC_PATH=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
)

if not exist "%CSC_PATH%" (
    echo Error: C# Compiler csc.exe not found.
    pause
    exit /b 1
)

if not exist "app.ico" (
    if exist "icon.png" (
        echo Generating app.ico from icon.png...
        powershell -NoProfile -ExecutionPolicy Bypass -Command "Add-Type -AssemblyName System.Drawing; $png = [System.IO.File]::ReadAllBytes('icon.png'); $bmp = [System.Drawing.Bitmap]::FromFile('icon.png'); $w = if ($bmp.Width -ge 256) { 0 } else { $bmp.Width }; $h = if ($bmp.Height -ge 256) { 0 } else { $bmp.Height }; $bmp.Dispose(); $ico = New-Object Byte[] (22 + $png.Length); $ico[0..5] = 0,0,1,0,1,0; $ico[6] = $w; $ico[7] = $h; $ico[10..11] = 1,0; $ico[12..13] = 32,0; $len = $png.Length; $ico[14] = $len -band 0xff; $ico[15] = ($len -shr 8) -band 0xff; $ico[16] = ($len -shr 16) -band 0xff; $ico[17] = ($len -shr 24) -band 0xff; $ico[18] = 22; [System.Array]::Copy($png, 0, $ico, 22, $len); [System.IO.File]::WriteAllBytes('app.ico', $ico)"
    )
)

echo Compiling server.cs into serve.exe...
set "REFS=/reference:System.Windows.Forms.dll /reference:System.Drawing.dll"
if exist "app.ico" (
    "%CSC_PATH%" /target:winexe /win32icon:app.ico %REFS% /out:serve.exe server.cs
) else (
    "%CSC_PATH%" /target:winexe %REFS% /out:serve.exe server.cs
)

if %errorlevel% equ 0 (
    echo Success! Created serve.exe
) else (
    echo Compilation failed.
)

popd
