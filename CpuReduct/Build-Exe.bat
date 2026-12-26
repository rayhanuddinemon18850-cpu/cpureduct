@echo off
cd /d "%~dp0"
set CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe
"%CSC%" /nologo /target:winexe /out:CpuReduct.exe /reference:System.dll /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Management.dll CpuReduct.cs
if exist CpuReduct.exe (
  echo.
  echo CpuReduct.exe built. Starting it now...
  start "" CpuReduct.exe
) else (
  echo.
  echo Build failed. Please check the error above.
  pause
)
