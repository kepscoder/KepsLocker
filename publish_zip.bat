@echo off
title KepsLocker WinUI 3 - ZIP Paketleyici
color 0b
cls
echo ========================================================
echo    KEPSLOCKER WINUI 3 - TASINABILIR ZIP OLUSTURUCU
echo ========================================================
echo.

if exist "dist_winui\KepsLocker" rmdir /s /q "dist_winui\KepsLocker"
if exist "dist_winui\KepsLocker-WinUI-x64.zip" del /f /q "dist_winui\KepsLocker-WinUI-x64.zip"

echo [1/3] Tam bagimsiz Release paketi derleniyor (.NET 9 + WinUI 3)...
dotnet publish "KepsLocker.WinUI\KepsLocker.WinUI.csproj" -c Release -r win-x64 --self-contained true -p:Platform=x64 -o "dist_winui\KepsLocker"

if %errorlevel% neq 0 (
    echo.
    echo [HATA] Derleme basarisiz oldu!
    pause
    exit /b 1
)

echo.
echo [2/3] Gereksiz debug (.pdb) dosyalari temizleniyor...
del /q "dist_winui\KepsLocker\*.pdb" >nul 2>&1

echo [3/3] ZIP arsivi olusturuluyor...
powershell -NoProfile -Command "Compress-Archive -Path 'dist_winui\KepsLocker\*' -DestinationPath 'dist_winui\KepsLocker-WinUI-x64.zip' -Force"

if exist "dist_winui\KepsLocker-WinUI-x64.zip" (
    echo.
    echo ========================================================
    echo  [BASARILI!] ZIP paketi hazir:
    echo  dist_winui\KepsLocker-WinUI-x64.zip
    echo ========================================================
    echo.
    echo Arkadaslarina bu ZIP dosyasini gonderebilirsin.
    echo ZIP'i klasore cikarip KepsLocker.exe'yi calistirmalari yeterli!
) else (
    echo [HATA] ZIP olusturulamadi!
)

echo.
pause
