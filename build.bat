@echo off
echo ==============================================
echo  OpenTasker - Budowanie z csc.exe (.NET Framework)
echo ==============================================

set CSC="C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist %CSC% set CSC="C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe"

if not exist %CSC% (
    echo [BLAD] Nie znaleziono csc.exe w systemie Windows!
    pause
    exit /b 1
)

echo Kompilacja OpenTasker.exe...
%CSC% /target:winexe /optimize+ /platform:anycpu /out:OpenTasker.exe /r:System.dll,System.Drawing.dll,System.Windows.Forms.dll,System.Web.Extensions.dll /recurse:src\*.cs

if %ERRORLEVEL% equ 0 (
    echo [SUKCES] Pomyslnie utworzono OpenTasker.exe!
) else (
    echo [BLAD] Kompilacja zakonczona niepowodzeniem.
)
pause
