@echo off
cd /d "%~dp0"
echo VizTools - Grafik provasi - Engine baglantisi yok
python -B -X utf8 grafik_prova.py "scenes\_proje\HT_SPOR_2025\REJI"
if errorlevel 1 pause
