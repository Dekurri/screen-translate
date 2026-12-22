@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /nowarn:28,649,1690 /optimize /target:winexe /win32icon:app.ico /resource:icon.png /resource:ball.png /resource:app.ico /r:System.Net.Http.dll /r:System.Security.dll /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:screen-translate.exe VnTranslate.cs
if errorlevel 1 (echo Build failed.) else (echo Done: screen-translate.exe)
pause
