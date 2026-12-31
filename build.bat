@echo off
cd /d "%~dp0"
set S=
if exist skin\app.ico if exist skin\icon.png if exist skin\ball.png set S=skin\
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /nowarn:28,649,1690 /optimize /target:winexe /win32icon:%S%app.ico /resource:%S%icon.png,icon.png /resource:%S%ball.png,ball.png /resource:%S%app.ico,app.ico /r:System.Net.Http.dll /r:System.Security.dll /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:screen-translate.exe VnTranslate.cs Page.cs
if errorlevel 1 (echo Build failed.) else (echo Done: screen-translate.exe)
pause
