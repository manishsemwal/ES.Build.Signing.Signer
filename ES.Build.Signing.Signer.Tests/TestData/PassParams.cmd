@REM SPLITS THE INPUT PARAMS AND Re-ASSIGNS ALL EXCEPT FIRST
@for /f "tokens=1,* delims= " %%a in ("%*") do @set _CMD_LINE_=%%b

@REM EXECUTES THE VARIABLE
%_CMD_LINE_%
