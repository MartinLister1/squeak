@echo off
cd /d "%~dp0.."
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
"%CSC%" /nologo /langversion:5 /main:Squeak.Tests /out:Tests.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll src\Squeak.cs tests\Tests.cs || exit /b 1
Tests.exe %*
