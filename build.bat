@echo off
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /optimize+ /out:"%~dp0LangIndicator.exe" /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll "%~dp0Program.cs"
if %ERRORLEVEL% EQU 0 (
    echo Build succeeded: %~dp0LangIndicator.exe
) else (
    echo Build failed!
)
