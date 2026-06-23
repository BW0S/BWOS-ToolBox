@echo off
chcp 65001 >nul
color 0A
title Tracert Test (8.8.8.8)

:loop
echo Tarih: %date% Saat: %time%
tracert -d 8.8.8.8
echo ==========================
timeout /t 10 >nul
goto loop
