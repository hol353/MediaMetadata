# Media File Processor

This program writes a script to process image and video files. This application does NOT modify any files, instead it creates a script (process-files.bat - in the same directory as the images/video files) that calls [ExifTool](https://exiftool.org/) and [FFmpeg](https://ffmpeg.org/). These tools need to be on the system PATH.

## Use cases

I have used this application to:

* Add latitude/longitude to image and video files from my mirrorless camera.
* Convert the .mov files from my mirrorless camera into a format that works well in [Immich](https://immich.app/) (web site and mobile app).
* Add ```DateTaken``` metadata to old scanned photos.

## Compile

To compile the application, open the .sln in VS Code or Visual Studio and select build.

## Usage

The application is a command line app (no user interface). To run it, open a Windows command prompt and type:

```
C:\Repos\MediaFileProcessor\bin\Debug\net9.0\MediaFileProcessor.exe C:\Desktop\Photos
```

You will of course need to change the paths to suit. Once the program has finished, you can examine the generated script (C:\Desktop\Photos\process-files.bat) and run it. This will create a sub-directory C:\Desktop\Photos\processed containing all files, regardless of whether they needed modifications or not. **The original files are not modified**

## Application Logic

1. It will convert video files (.mov, .avi, .mp4) to .mp4 (h264/aac)
2. If there is no ```DateTaken``` metadata, it will use the ```DateTaken``` metadata from a file a ```geo``` sub-directory. There can only be one file in this directory." + Environment.NewLine +
3. It adds latitude/longitude to metadata of files (.jpg, .png, .mp4) if it doesn't exist. It will locate an image in a ```geo``` sub-directory that has the closest ```DateTaken``` metadata and use that latitude/longitude