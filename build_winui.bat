@echo off
title KepsLocker WinUI 3 - Derleyici
color 0b
cls
echo ========================================================
echo      KEPSLOCKER WINUI 3 - RELEASE DERLEME ARACI
echo ========================================================
echo.
dotnet build "KepsLocker.WinUI\KepsLocker.WinUI.csproj" -c Release -p:Platform=x64
echo.
if %errorlevel% equ 0 (
    echo [BASARILI!] Uygulama hazir:
    echo KepsLocker.WinUI\bin\x64\Release\net9.0-windows10.0.19041.0\KepsLocker.exe
) else (
    echo [HATA] Derleme basarisiz oldu.
)
echo.
pause
