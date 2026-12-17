@echo off
cd /d "%~dp0"
echo viztools - simulasyon ve istege bagli yerel prova (127.0.0.1:6100).
python -B -X utf8 vizscan_web.py --yerel-prova --port 8766
pause
