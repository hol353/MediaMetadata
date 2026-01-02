namespace MediaMetadata;

class Program
{
    private static IEnumerable<string> videoExtensions = [".mov", ".avi", ".mp4"];
    private static IEnumerable<string> photoExtensions = [".jpg", ".png"];
    private static IEnumerable<string> supportedExtensions = videoExtensions.Concat(photoExtensions);

    /// <summary>
    /// Main program entrypoint.
    /// </summary>
    /// <param name="args">Command line arguments.</param>
    public static int Main(string[] args)
    {
        try
        {
            if (args.Length == 0)
                ThrowUsageException();
            foreach (var directory in args)
            {
                if (!Directory.Exists(directory))   
                    throw new Exception($"Cannot find directory {directory}");
                ProcessDirectory(directory);
            }
            return 0;
        }
        catch (Exception err)
        {
            Console.WriteLine(err.ToString());
            return 1;
        }
    }

    /// <summary>
    /// Throw usage message.
    /// </summary>
    /// <exception cref="Exception"></exception>
    private static void ThrowUsageException()
    {
        string message = 
            $"Usage: MediaFileProcessor 'FileDirectory'" + Environment.NewLine +
            $"This program writes a script to process image and video files." + Environment.NewLine +
            $"   1. It will convert video files (.mov, .avi, .mp4) to .mp4 (h264/aac)" + Environment.NewLine +
            $"   2. If there is no DateTaken metadata, it will use the DateTaken metadata from a file" + Environment.NewLine +
            $"      a 'geo' sub-directory. There can only be one file in this directory." + Environment.NewLine +
            $"   3. It adds latitude/longitude to metadata of files (.jpg, .png, .mp4) if it doesn't exist." + Environment.NewLine +
            $"      It will locate an image in a 'geo' sub-directory that has the closest 'DateTaken' metadata" + Environment.NewLine +
            $"      and use that latitude/longitude." + Environment.NewLine;
        throw new Exception(message);
    }

    /// <summary>
    /// Process a directory of files.
    /// </summary>
    /// <param name="directoryPath">Directory path</param>
    private static void ProcessDirectory(string directoryPath)
    {
        var filePaths = Directory.GetFiles(directoryPath);

        var supportedFiles = filePaths.Where(fp => supportedExtensions.Contains(Path.GetExtension(fp).ToLower()));

        Geo geo = new(directoryPath);

        string processedDirectory = Path.Combine(directoryPath, "processed");
        if (Directory.Exists(processedDirectory))
            throw new Exception($"Directory {processedDirectory} already exists");

        using StreamWriter script = OpenScript(directoryPath);
        script.WriteLine($"mkdir {processedDirectory}");
        script.WriteLine($"cd {processedDirectory}");

        foreach (string filePath in supportedFiles)
            ProcessFile(filePath, geo, script);

        script.WriteLine("pause");
        script.Close();
    }

    /// <summary>
    /// Process a file, writing to a script.
    /// </summary>
    /// <param name="geoFilePath"></param>
    /// <param name="filePath"></param>
    /// <param name="script"></param>
    /// <exception cref="Exception"></exception>
    private static void ProcessFile(string filePath, Geo geo, StreamWriter script)
    {
        string fileName = Path.GetFileName(filePath);
        var file = new FileMetadata(filePath);

        string exifArguments = null;

        script.WriteLine($"copy ..\\{fileName} .");

        // If file is a video then process it to h264/aac using ffmpeg
        if (videoExtensions.Any(ext => ext.Equals(Path.GetExtension(filePath), StringComparison.InvariantCultureIgnoreCase)))
        {
            script.WriteLine($"ffmpeg -hide_banner -loglevel error -i ../{fileName} -map_metadata 0 -vcodec h264 -acodec aac -y {fileName}");

            // For some reason Make and Model get stripped from metadata put back in.
            if (file.Metadata.TryGetValue("Make", out string make))
                exifArguments += $" -Make=\"{make}\"";
            if (file.Metadata.TryGetValue("Camera Model Name", out string model))
                exifArguments += $" -Model=\"{model}\"";
        }

        // If "Create Date" is missing from metadata then add it from geoFile.
        string createDateString = file.Metadata["Create Date"];
        if (createDateString == null)
            createDateString = geo.GetCreateDate();

        DateTime createDate = createDateString.ToDateTime();

        // rewrite the create date. Need to always rewrite it just in case the time zone is missing from original.
        // This happens with Olympus OMD EM5 .MOV files.
        exifArguments += $" \"-CreateDate={createDate.ToExifString()}\"";

        // If Latitude/Longitude is missing from metadata then add it from geoFile.
        if (!file.Metadata.ContainsKey("GPS Latitude"))
        {
            var coords = geo.Coordinates(createDate);
            exifArguments += $" -GPSLatitude={coords.latitude} -GPSLatitudeRef={coords.latitudeRef} " +
                             $"-GPSLongitude={coords.longitude} -GPSLongitudeRef={coords.longitudeRef} " +
                             $"-GPSAltitude={coords.altitude} -GPSAltitudeRef={coords.altitudeRef}";
        }

        // Run exiftool if necessary.
        if (exifArguments != null)
            script.WriteLine($"exiftool {fileName} {exifArguments} -overwrite_original");

        script.WriteLine($"exiftool {fileName} > ..\\{fileName}.processed.txt");
        script.WriteLine($"exiftool ..\\{fileName} > ..\\{fileName}.original.txt");
    }

    /// <summary>
    /// Open
    /// </summary>
    /// <param name="directoryPath"></param>
    /// <returns></returns>
    private static StreamWriter OpenScript(string directoryPath)
    {
        string scriptPath = Path.Combine(directoryPath, "process-files");
        if (OperatingSystem.IsWindows())
            scriptPath += ".bat";
        else if (OperatingSystem.IsLinux())
            scriptPath += ".sh";
        return new(scriptPath);
    }
}