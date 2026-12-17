@echo off
cd /d "%~dp0"
echo Kayitli taramalarla cevrimdisi reji provasi hazirlaniyor...
python -B -X utf8 reji_prova.py
if errorlevel 1 pause
