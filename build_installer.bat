@echo off
title KepsLocker WinUI 3 - Setup Derleyici
color 0b
cls
echo ========================================================
echo    KEPSLOCKER WINUI 3 - KURULUM DOSYASI OLUSTURUCU
echo ========================================================
echo.

if exist "dist_winui\KepsLocker" rmdir /s /q "dist_winui\KepsLocker"
if exist "dist_winui\KepsLocker-Setup-x64.exe" del /f /q "dist_winui\KepsLocker-Setup-x64.exe"

echo [1/3] Tam bagimsiz Release paketi derleniyor (.NET 9 + WinUI 3)...
dotnet publish "KepsLocker.WinUI\KepsLocker.WinUI.csproj" -c Release -r win-x64 --self-contained true -p:Platform=x64 -o "dist_winui\KepsLocker"

if %errorlevel% neq 0 (
    echo.
    echo [HATA] Derleme basarisiz oldu!
    pause
    exit /b 1
)

echo [2/3] Gereksiz debug (.pdb) dosyalari temizleniyor...
del /q "dist_winui\KepsLocker\*.pdb" >nul 2>&1

echo [3/3] Inno Setup ile kurulum dosyasi derleniyor...
set "ISCC_PATH="
if exist "%LocalAppData%\Programs\Inno Setup 6\ISCC.exe" set "ISCC_PATH=%LocalAppData%\Programs\Inno Setup 6\ISCC.exe"
if exist "%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe" set "ISCC_PATH=%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
if exist "%ProgramFiles%\Inno Setup 6\ISCC.exe" set "ISCC_PATH=%ProgramFiles%\Inno Setup 6\ISCC.exe"

if "%ISCC_PATH%"=="" (
    echo [HATA] Inno Setup 6 ^(ISCC.exe^) bulunamadi!
    pause
    exit /b 1
)

"%ISCC_PATH%" "installer\KepsLocker.iss"

if exist "dist_winui\KepsLocker-Setup-x64.exe" (
    echo.
    echo ========================================================
    echo  [BASARILI!] Kurulum dosyasi hazir:
    echo  dist_winui\KepsLocker-Setup-x64.exe
    echo ========================================================
) else (
    echo [HATA] Kurulum dosyasi olusturulamadi!
)

echo.
pause
