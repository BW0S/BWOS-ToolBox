@echo off
chcp 65001 >nul
title Windows Sistem Dosya Duzeltici

echo Windows sistem dosyalari taraniyor...
DISM /Online /Cleanup-Image /RestoreHealth

echo.
echo DISM tamamlandi. SFC taramasi baslatiliyor...
sfc /scannow

echo.
echo Tum islemler tamamlandi.
pause
