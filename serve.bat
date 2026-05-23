@echo off
pushd "%~dp0"
powershell -ExecutionPolicy Bypass -File "serve.ps1"
popd
pause
