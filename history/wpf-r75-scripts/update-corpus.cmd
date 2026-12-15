@echo off
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0Update-Corpus.ps1" %*
if errorlevel 1 echo Update failed. See error above.
pause
