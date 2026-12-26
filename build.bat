@echo off
chcp 65001 >nul
cd /d "%~dp0"

echo [1/3] Building light .NET Framework 4.7.1 build...
dotnet build netfx\LiteCross.NetFx.csproj -c Release --nologo
if errorlevel 1 goto fail

if not exist dist mkdir dist
copy /y netfx\bin\Release\LiteCross.exe dist\ >nul
copy /y netfx\bin\Release\LiteCross.exe.config dist\ >nul

echo [2/3] Building self-contained .NET 8 build...
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o dist-net8 --nologo
if errorlevel 1 goto fail

echo [3/3] Packing portable archive...
if exist dist\LiteCross-portable.zip del /f /q dist\LiteCross-portable.zip
powershell -NoProfile -ExecutionPolicy Bypass -Command "Compress-Archive -Path 'dist\LiteCross.exe','dist\LiteCross.exe.config','packaging\README.txt' -DestinationPath 'dist\LiteCross-portable.zip' -Force"
if errorlevel 1 goto fail

echo.
echo Done:
echo   dist\LiteCross.exe           - light build (~200 KB, needs built-in .NET Framework 4.7.1+)
echo   dist\LiteCross-portable.zip  - portable archive for sharing (exe + config + README.txt)
echo   dist-net8\LiteCross.exe      - self-contained .NET 8 build (~66 MB)
pause
exit /b 0

:fail
echo.
echo Build failed.
pause
exit /b 1
