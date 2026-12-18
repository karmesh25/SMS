@echo off
setlocal EnableExtensions

set "DRIVE=%~d0"
set "ROOT=%DRIVE%\"
set "UPDATE=%~dp0"

echo ========================================
echo  ABR Application Update (keep client data)
echo ========================================
echo USB: %DRIVE%
echo Update source: %UPDATE%
echo.

if not exist "%UPDATE%api\ABR.Api.exe" (
    echo ERROR: This update package is incomplete. api\ABR.Api.exe is missing.
    pause
    exit /b 1
)

if not exist "%ROOT%api\ABR.Api.exe" (
    echo ERROR: ABR is not installed on this drive.
    echo Copy the full package first, then use this update only for later patches.
    pause
    exit /b 1
)

echo Stopping ABR if it is running...
taskkill /IM ABR.Api.exe /F >nul 2>&1
if exist "%ROOT%db\bin\pg_ctl.exe" if exist "%ROOT%db\data" (
    "%ROOT%db\bin\pg_ctl.exe" -D "%ROOT%db\data" stop -m fast >nul 2>&1
)

echo.
echo This update replaces application files only.
echo These folders are NOT changed:
echo   db\data     - your database
echo   config\     - master password secrets and device licence
echo   backup\     - encrypted backups
echo   exports\    - saved reports
echo.

echo Copying application files...
xcopy /E /I /Y /Q "%UPDATE%api\*" "%ROOT%api\"
if errorlevel 1 goto COPYFAIL

if exist "%UPDATE%tools\ABR.Secrets.exe" (
    xcopy /E /I /Y /Q "%UPDATE%tools\*" "%ROOT%tools\"
    if errorlevel 1 goto COPYFAIL
)

copy /Y "%UPDATE%01_VALIDATE_PACKAGE.bat" "%ROOT%" >nul
copy /Y "%UPDATE%02_SETUP_FIRST_RUN.bat" "%ROOT%" >nul
copy /Y "%UPDATE%03_REGISTER_THIS_PC.bat" "%ROOT%" >nul
copy /Y "%UPDATE%04_START.bat" "%ROOT%" >nul
copy /Y "%UPDATE%05_STOP.bat" "%ROOT%" >nul
copy /Y "%UPDATE%06_DAILY_BACKUP.bat" "%ROOT%" >nul
copy /Y "%UPDATE%07_RESTORE_BACKUP.bat" "%ROOT%" >nul
copy /Y "%UPDATE%08_UPGRADE_SECURITY.bat" "%ROOT%" >nul
copy /Y "%UPDATE%09_APPLY_APP_UPDATE.bat" "%ROOT%" >nul
copy /Y "%UPDATE%load_master_password.bat" "%ROOT%" >nul
copy /Y "%UPDATE%prompt_master_password.ps1" "%ROOT%" >nul
copy /Y "%UPDATE%prompt_setup_master_password.ps1" "%ROOT%" >nul
copy /Y "%UPDATE%harden_pg_hba.ps1" "%ROOT%" >nul
copy /Y "%UPDATE%CLIENT_SETUP_AND_START.txt" "%ROOT%" >nul

echo.
echo Update complete.
echo Next:
echo   1. Double-click 01_VALIDATE_PACKAGE.bat
echo   2. Double-click 04_START.bat and enter the master password
echo   3. Login as usual. Do NOT run 02_SETUP_FIRST_RUN.bat again.
echo.
pause
exit /b 0

:COPYFAIL
echo ERROR: File copy failed. Close the app, check USB write access, and try again.
pause
exit /b 1
