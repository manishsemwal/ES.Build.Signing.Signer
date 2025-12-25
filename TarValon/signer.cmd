@echo off
setlocal EnableDelayedExpansion

set ERRORLEVEL=

rem UrtRun.cmd will not update the env if it has been set.
rem We clear them in a SETLOCAL to allow UrtRun to establish the proper values.
set COMPLUS_DbgJitDebugLaunchSetting=
set COMPLUS_DEFAULTVERSION=
set COMPLUS_INSTALLROOT=
set COMPLUS_NOGUIFROMSHIM=
set COMPLUS_ONLYUSELATESTCLR=
set COMPLUS_VERSION=

set SignerArguments=%*

set MACHINE_DATA_SIGNING_DEF_FILE=%ToolDefinitionsPath%\MACHINE_DATA_SIGNING.txt
set SIGNING_STATIC_RESPONSE_FILE_DEF=%ToolDefinitionsPath%\SIGNING_STATIC_RESPONSE_FILE.txt
set TARVALON_CMD_TOOL_DEF_FILE=%ToolDefinitionsPath%\TARVALON_CMD.txt
set THEWAYSDIR_DEF_FILE=%ToolDefinitionsPath%\THEWAYSDIR.txt

if exist "%MACHINE_DATA_SIGNING_DEF_FILE%" (
    for /f "usebackq delims=" %%a in ("%MACHINE_DATA_SIGNING_DEF_FILE%") do set "MACHINE_DATA_SIGNING=%%a"

    rem Expand any lazy environment variables in the path coming from tool definition.
    call set MACHINE_DATA_SIGNING=!MACHINE_DATA_SIGNING!
) else (
    set MACHINE_DATA_SIGNING=%OSBUILDTOOLSROOT%\.machinedata\%_BuildArch%%_BuildType%\signing
)

if exist "%THEWAYSDIR_DEF_FILE%" (
    for /f "usebackq delims=" %%a in ("%THEWAYSDIR_DEF_FILE%") do set "THEWAYSDIR=%%a"
) else (
    set THEWAYSDIR=%OSBUILDTOOLSROOT%\Ringed\TheWays
    if not exist "!THEWAYSDIR!" (
        set THEWAYSDIR=%OSBUILDTOOLSROOT%\TheWays
    )
)

if exist "%TARVALON_CMD_TOOL_DEF_FILE%" (
    for /f "usebackq delims=" %%a in ("%TARVALON_CMD_TOOL_DEF_FILE%") do set "TARVALON_CMD=%%a"
) else (
    set TARVALON_CMD=%THEWAYSDIR%\TarValon\TarValon.cmd
)

if exist "%SIGNING_STATIC_RESPONSE_FILE_DEF%" (
    for /f "usebackq delims=" %%a in ("%SIGNING_STATIC_RESPONSE_FILE_DEF%") do set "SIGNING_STATIC_RESPONSE_FILE=%%a"

    rem Expand any lazy environment variables in the path coming from tool definition.
    call set SIGNING_STATIC_RESPONSE_FILE=!SIGNING_STATIC_RESPONSE_FILE!
) else (
    set SIGNING_STATIC_RESPONSE_FILE=%MACHINE_DATA_SIGNING%\SigningStaticOptions.rsp
)

rem The marker file is only created in MediaSigningComponents chunk to determine if running under media creation environment.
rem Will be changed to using an environment variable when available, to determine the same.
if exist "%MACHINE_DATA_SIGNING%\MediaCreation.marker" (
    call %TARVALON_CMD% %SignerArguments%
    exit /b !ERRORLEVEL!
)

if not exist "%SIGNING_STATIC_RESPONSE_FILE%" (
    call %TARVALON_CMD% GenerateStaticResponseFile /cfg=%BUILD_CONFIG_FILE% /rsp=%SIGNING_STATIC_RESPONSE_FILE%
)

call %TARVALON_CMD% %SignerArguments% @%SIGNING_STATIC_RESPONSE_FILE%
exit /b !ERRORLEVEL!
