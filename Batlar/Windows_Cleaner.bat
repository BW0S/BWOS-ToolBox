@echo off
chcp 65001 >nul
title Windows Cleaner
color 0a

net session >nul 2>&1
if %errorlevel% neq 0 (
    echo HATA: Bu script yonetici olarak calistirilmalidir.
    echo BWOS Toolbox icinden "Yonetici" butonunu kullanin.
    pause
    exit /b 1
)

set "ERRORS=0"
set "CLEANED=0"

echo [1/4] Kullanici Temp temizleniyor...
del /s /f /q "%temp%\*" 2>nul
for /d %%x in ("%temp%\*") do (
    if /i not "%%~nx"=="com_proximabeta" (
        rd /s /q "%%x" 2>nul
        if errorlevel 1 (
            echo  ATLANDI: %%x
            set /a ERRORS+=1
        ) else (
            set /a CLEANED+=1
        )
    )
)

echo [2/4] Windows Temp temizleniyor...
del /s /f /q "C:\Windows\Temp\*" 2>nul
for /d %%x in ("C:\Windows\Temp\*") do (
    rd /s /q "%%x" 2>nul
)

echo [3/4] Windows Update cache temizleniyor...
net stop wuauserv >nul 2>&1
del /s /f /q "C:\Windows\SoftwareDistribution\Download\*" 2>nul
for /d %%x in ("C:\Windows\SoftwareDistribution\Download\*") do rd /s /q "%%x" 2>nul
net start wuauserv >nul 2>&1

echo [4/4] Hata raporlama cache temizleniyor...
del /s /f /q "C:\ProgramData\Microsoft\Windows\WER\*" 2>nul

echo.
echo Temizlik tamamlandi.
echo Silinen klasor sayisi: %CLEANED%
if %ERRORS% gtr 0 echo Atlanilan klasor sayisi: %ERRORS%
echo.
pause
exit /b 0
