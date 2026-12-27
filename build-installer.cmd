@echo off
setlocal DisableDelayedExpansion

rem An explicit path takes precedence over installed copies and PATH.
set "compiler=%ISCC_PATH%"
if not defined compiler (
    for %%D in ("%LOCALAPPDATA%\Programs" "%USERPROFILE%\AppData\Local\Programs" "%ProgramFiles(x86)%" "%ProgramFiles%") do (
        if not defined compiler if exist "%%~D\Inno Setup 7\ISCC.exe" set "compiler=%%~D\Inno Setup 7\ISCC.exe"
    )
)
if not defined compiler for %%I in (ISCC.exe) do set "compiler=%%~$PATH:I"
if not exist "%compiler%" (
    echo Inno Setup compiler not found. Install Inno Setup 7 or set ISCC_PATH to the full path of ISCC.exe. 1>&2
    exit /b 1
)

echo Compiler: "%compiler%"
"%compiler%" "%~dp0installer\WellLauncher.iss"
exit /b %errorlevel%
