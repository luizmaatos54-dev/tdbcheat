@echo off
REM Compila o TDB CHEAT (requer .NET 8 SDK: https://dotnet.microsoft.com/download/dotnet/8.0)
dotnet build -c Release
if errorlevel 1 (echo. & echo ERRO na compilacao. & pause & exit /b 1)
echo. & echo Compilado em bin\Release\net8.0-windows\TDBCheat.exe
pause
