@echo off
rem Removes the automatic start, the settings and the exe. Does not touch the controller, the patch or the backups.
"%~dp0Ultimate2CBattery.exe" --uninstall --quiet
timeout /t 2 /nobreak >nul
del "%~dp0Ultimate2CBattery.exe"
echo Ultimate 2C Battery removed.
pause
