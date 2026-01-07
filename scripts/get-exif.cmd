@echo off

rem Loop through all command line arguments.
for %%f in (%*) do (
	echo ----------------------------------------
	exiftool "%%f" 
)

pause
