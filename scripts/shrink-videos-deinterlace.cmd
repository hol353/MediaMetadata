@echo off

"C:\Repos\MediaFileProcessor\bin\Debug\net9.0\MediaFileProcessor.exe" %*  --Overwrite "--ConvertVideo=-vcodec h264 -acodec aac -vf yadif"

pause
