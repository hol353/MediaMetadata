@echo off

"C:\Repos\MediaFileProcessor\bin\Debug\net9.0\MediaFileProcessor.exe" %*  --Overwrite "--ConvertVideo=-init_hw_device qsv:hw -hwaccel qsv -hwaccel_output_format qsv -extra_hw_frames 3 -c:v h264_qsv -f mp4"

pause
