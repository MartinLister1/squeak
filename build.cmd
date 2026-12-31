@echo off
rem Builds Squeak.exe with the C# compiler that ships inside Windows.
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
"%CSC%" /nologo /langversion:5 /optimize /target:winexe /win32icon:src\squeak.ico /out:Squeak.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll src\Squeak.cs || exit /b 1
echo Built Squeak.exe
