@echo off
cd /d "%~dp0"
del screen-translate.exe 2>nul
call build.bat <nul
if not exist screen-translate.exe exit /b 1
if not exist skin\app.ico echo NOTE: no skin folder, packing with the plain icon.
if not exist release mkdir release
powershell -NoProfile -Command "Compress-Archive -Force -Path screen-translate.exe,LICENSE,dist\* -DestinationPath release\screen-translate.zip; Write-Host Packed: screen-translate.zip"
