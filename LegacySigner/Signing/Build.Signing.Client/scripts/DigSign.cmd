@ECHO off

SETLOCAL ENABLEEXTENSIONS

SET WinVer=

FOR /F "TOKENS=4-5 DELIMS=. " %%i IN ('ver') DO (
    SET WinVer=%%i
)

echo DigSign.cmd: WinVer = %WinVer%

IF %WinVer% GEQ 10 (
    set _DIGSIGN_CMD=%RazzleToolPath%\urtrun.cmd 4.latest %OsBuildToolsRoot%\signing\digsign2.exe %*
) ELSE (
    set _DIGSIGN_CMD=%RazzleToolPath%\urtrun.cmd 4.latest %OsBuildToolsRoot%\signing\digsign.exe %*
)

echo Executing: %_DIGSIGN_CMD%
call %_DIGSIGN_CMD%

if "%ERRORLEVEL%"=="0" (
    @echo signed: %FILELIST%
) else (
    @echo digsign : error: Fligth signing failed with %ERRORLEVEL%
)

exit /B %ERRORLEVEL%

ENDLOCAL

