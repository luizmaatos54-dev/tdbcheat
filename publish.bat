@echo off
REM Gera um unico TDBCheat.exe autocontido (nao precisa instalar .NET para rodar)
dotnet publish -c Release -r win-x64 --self-contained true ^
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true ^
  -p:EnableCompressionInSingleFile=true -o publish
if errorlevel 1 (echo. & echo ERRO ao publicar. & pause & exit /b 1)
echo. & echo Pronto: publish\TDBCheat.exe
pause
