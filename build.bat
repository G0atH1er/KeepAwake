@echo off
rem Rebuilds KeepAwake.exe from KeepAwake.cs using the C# compiler that ships with Windows.
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
"%CSC%" /nologo /target:winexe /out:KeepAwake.exe /win32icon:KeepAwake.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll "%~dp0KeepAwake.cs"
if errorlevel 1 (echo Build failed.) else (echo Built KeepAwake.exe)
pause
