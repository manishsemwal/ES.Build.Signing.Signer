@echo off 
@REM In the mobile call path URTRUN is not in the PATH envrionmental variable so path to it specifically.
@REM Note, mobile BuildXL build pips do define RAZZLETOOLPATH but we may find other call paths that require
@REM a different pathing.
@%RAZZLETOOLPATH%\urtrun.cmd 4.Latest %osbuildtoolsroot%\signing\oemresign.exe %*
@REM This script should not reach this line. The script above is intentionally jumped to rather than "CALL"ed.
