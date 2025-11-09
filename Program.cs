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
                throw new Exception("Usage: MediaMetadata files");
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

        foreach (string filePath in supportedFiles.Where(fp => fp != geo.FilePath))
            ProcessFile(filePath, geo, script);

        script.WriteLine("pause");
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
            script.WriteLine($"ffmpeg -hide_banner -loglevel error -i ../{fileName} -map_metadata 0 -vcodec h264 -acodec aac -y {fileName}");

        // If "Create Date" is missing from metadata then add it from geoFile.
        if (!file.Metadata.ContainsKey("Create Date"))
        {
            var geoCreateDate = geo.ExifCreateDate;

            exifArguments += $" \"-CreateDate={geoCreateDate}\"";
        }

        // If Latitude/Longitude is missing from metadata then add it from geoFile.
        if (!file.Metadata.ContainsKey("GPS Latitude"))
        {
            var coords = geo.Coordinates();
            exifArguments += $"-GPSLatitude={coords.latitude} -GPSLatitudeRef={coords.latitudeRef} " +
                             $"-GPSLongitude={coords.longitude} -GPSLongitudeRef={coords.longitudeRef} " +
                             $"-GPSAltitude={coords.altitude} -GPSAltitudeRef={coords.altitudeRef}";
        }

        // Run exiftool if necessary.
        if (exifArguments != null)
            script.WriteLine($"exiftool {fileName} {exifArguments} -overwrite_original");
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