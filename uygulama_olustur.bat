@echo off
cd /d "%~dp0"
echo VizTools - uygulama olusturucu, cevrimdisi
python -B -X utf8 vizscan_web.py --offline --port 8767
if errorlevel 1 pause
