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
