@echo off
setlocal

REM This script is deployed with the tool vpack and takes responsibility of running the tool.
REM OS build uses this script to invoke the tool. This helps us to decouple OS and the vpack.
REM Also enables running multiple versions side-by-side if required, without change in OS repo,
REM and only this script can be adapted to run the different versions as desired.
REM TODO: How to probe devs to rename the exe here when the exe name changes in csproj?

REM The exe path obtained is with trailing backslash.
set exePath=%~dp0
%exePath%signer.exe %*
exit /b %ERRORLEVEL%
