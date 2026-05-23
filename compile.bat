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

echo Compiling wrapper.cs into serve.exe...
if exist "app.ico" (
    "%CSC_PATH%" /target:winexe /win32icon:app.ico /reference:System.Windows.Forms.dll /out:serve.exe wrapper.cs
) else (
    "%CSC_PATH%" /target:winexe /reference:System.Windows.Forms.dll /out:serve.exe wrapper.cs
)

if %errorlevel% equ 0 (
    echo Success! Created serve.exe
) else (
    echo Compilation failed.
)

popd
pause
