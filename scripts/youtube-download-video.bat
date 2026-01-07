@echo off
setlocal enabledelayedexpansion

rem https://github.com/ytdl-org/youtube-dl?tab=readme-ov-file#format-selection-examples

rem This lists all video formats.
rem D:\Tools\yt-dlp.exe https://youtu.be/MVTjKJSKqOA --list-formats

rem This downloads a 1920x1080 video.
D:\Tools\yt-dlp.exe https://youtu.be/MVTjKJSKqOA -f "worstvideo[height=1080]+bestaudio/best"

pause