# Media File Processor

This program contains several tools that process image and video files. It creates a backup of the files (into a sub directory called 'original') before modifying any files. It relies on [ExifTool](https://exiftool.org/) and [FFmpeg](https://ffmpeg.org/) to make the modifications. These tools need to be on the system PATH.

## Compile

To compile the application, open the .sln in VS Code or Visual Studio and select build.

## Usage

The application is a command line app (no user interface) with several switches. To run it, open a Windows command prompt and type:

```
MediaFileProcessor.exe directories_or_files  switches
```

Switches:

    * --GeoSubDir                  Set the latitude/longitude from a file with the closest CreateDate in a directory.
    * --CreateDate                 Set the CreateDate from the filename
    * --ConvertVideo               Convert video (vcodec/acodec)
    * --Description                Get description from filename
    * --TimeZone                   If timezone is missing from CreateDate, add tz (e.g. +10:00)
    * --help                       Display this help screen.


## Use cases

**Process files from mirrorless camera**

* Convert the .mov files into a format that works well in [Immich](https://immich.app/).
* Add a timezone to the ```CreateDate``` metadata.
* Add latitude/longitude to image and video files by seaching a ```geo``` sub directory for the closest taken photo.

```
MediaFileProcessor.exe C:\Desktop\Photos --ConvertVideo=h264/aac/mp4 --TimeZone=+10:00 --GeoSubDir=geo
```

**Add metadata to old scanned photos**

* Add ```CreateDate``` metadata by extracting the date from the filename.
* Add ```Description``` metadata using the filename (withou any date).

```
MediaFileProcessor.exe C:\Desktop\Photos --CreateDate=+10:00 --DescriptionFromFilename
```
