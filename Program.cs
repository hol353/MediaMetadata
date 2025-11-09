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
                Run(directory);
            }
            return 0;
        }
        catch (Exception err)
        {
            Console.WriteLine(err.ToString());
            return 1;
        }
    }

    private static void Run(string directory)
    {
        var filePaths = Directory.GetFiles(directory);

        var supportedFiles = filePaths.Where(fp => supportedExtensions.Contains(Path.GetExtension(fp).ToLower()));

        string geoFilePath = filePaths.FirstOrDefault(p => Path.GetFileName(p).Equals("geo.jpg", StringComparison.InvariantCultureIgnoreCase));
        if (!File.Exists(geoFilePath))
            throw new Exception($"Cannot find file geo.jpg");

        string processedDirectory = Path.Combine(Path.GetDirectoryName(geoFilePath), "processed");
        if (Directory.Exists(processedDirectory))
            throw new Exception($"Directory {processedDirectory} already exists");

        using StreamWriter script = OpenScript(directory);
        script.WriteLine($"mkdir {processedDirectory}");
        script.WriteLine($"cd {processedDirectory}");

        foreach (string filePath in supportedFiles.Where(fp => fp != geoFilePath))
            Process(geoFilePath, filePath, script);

        script.WriteLine("pause");
    }

    private static StreamWriter OpenScript(string directoryPath)
    {
        string scriptPath = Path.Combine(directoryPath, "process-files");
        if (OperatingSystem.IsWindows())
            scriptPath += ".bat";
        else if (OperatingSystem.IsLinux())
            scriptPath += ".sh";
        return new(scriptPath);
    }

    private static void Process(string geoFilePath, string filePath, StreamWriter script)
    {
        string fileName = Path.GetFileName(filePath);
        var geoFileMetadata = ExtractMetadata(geoFilePath);

        string exifArguments = null;

        script.WriteLine($"copy ..\\{fileName} .");

        // If file is a video then process it to h264/aac using ffmpeg
        if (videoExtensions.Any(ext => ext.Equals(Path.GetExtension(filePath), StringComparison.InvariantCultureIgnoreCase)))
            script.WriteLine($"ffmpeg -hide_banner -loglevel error -i ../{fileName} -map_metadata 0 -vcodec h264 -acodec aac -y {fileName}");

        // If "Create Date" is missing from metadata then add it from geoFile.
        var metadata = ExtractMetadata(filePath);
        if (!metadata.ContainsKey("Create Date"))
        {
            var geoCreateDate = geoFileMetadata["Create Date"];

            exifArguments += $" \"-CreateDate={geoCreateDate}\"";
        }

        if (photoExtensions.Any(ext => ext.Equals(Path.GetExtension(filePath), StringComparison.InvariantCultureIgnoreCase)))
        {
            exifArguments += $"-tagsfromfile {geoFilePath} -gps:all";  // -wm cg
        }
        else
        {
            // If Latitude/Longitude is missing from metadata then add it from geoFile.
            if (!metadata.ContainsKey("GPS Latitude"))
            {
                if (!geoFileMetadata.ContainsKey("GPS Latitude"))
                    throw new Exception($"No latitude in file {filePath}");

                double latitude = ConvertLatLongToDecimal(geoFileMetadata["GPS Latitude"]);
                double longitude = ConvertLatLongToDecimal(geoFileMetadata["GPS Longitude"]);
                double altitude = 0;
                if (geoFileMetadata.ContainsKey("GPS Altitude"))
                {
                    string[] tokens = geoFileMetadata["GPS Altitude"].Split(" ");
                    if (tokens.Length > 0)
                        double.TryParse(tokens[0], out altitude);
                }

                exifArguments += $" \"-GPSCoordinates={latitude}, {longitude}, {altitude}\"";
            }
        }

        // Run exiftool if necessary.
        if (exifArguments != null)
            script.WriteLine($"exiftool {fileName} {exifArguments} -overwrite_original");
    }

    private static double ConvertLatLongToDecimal(string latitude)
    {
        // Example input: "151 deg 57' 13.43\" E"
        var parts = latitude.Split(new[] { "deg", "'", "\"", " " }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 4)
            throw new FormatException($"Invalid latitude format: {latitude}");

        double degrees = double.Parse(parts[0]);
        double minutes = double.Parse(parts[1]);
        double seconds = double.Parse(parts[2]);
        string direction = parts[3].ToUpper();

        double decimalValue = degrees + (minutes / 60.0) + (seconds / 3600.0);

        if (direction == "S" || direction == "W")
            decimalValue *= -1;

        return decimalValue;
    }    

    /// <summary>
    /// Extract metadata from a file.
    /// </summary>
    /// <param name="filePath">File path.</param>
    private static Dictionary<string, string> ExtractMetadata(string filePath)
    {
        var stdout = RunApplication("exiftool", filePath);
        return ParseKeyValueText(stdout);
    }

    /// <summary>
    /// Runs external application
    /// </summary>
    /// <param name="exeFilePath">Path to the executable file.</param>
    /// <returns>Standard out.</returns>
    private static string RunApplication(string exeFilePath, string arguments)
    {
        //Console.WriteLine($"{exeFilePath} {arguments}");
        var processStartInfo = new System.Diagnostics.ProcessStartInfo
        {
            FileName = FindExecutableOnPath(exeFilePath),
            Arguments = arguments,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = System.Diagnostics.Process.Start(processStartInfo)
            ?? throw new InvalidOperationException($"Failed to start {exeFilePath}.");
        string output = process.StandardOutput.ReadToEnd();
        string error = process.StandardError.ReadToEnd();
        process.WaitForExit();

        if (process.ExitCode != 0)
            throw new Exception($"{exeFilePath} exited with code {process.ExitCode}: {error}");

        return output;
    }

    /// <summary>
    /// Converts a block of text with 'Key: Value' pairs into a dictionary.
    /// Ignores lines that do not contain a colon.
    /// </summary>
    /// <param name="text">Input text containing key/value pairs.</param>
    /// <returns>Dictionary of key/value pairs.</returns>
    private static Dictionary<string, string> ParseKeyValueText(string text)
    {
        var dict = new Dictionary<string, string>();
        if (string.IsNullOrWhiteSpace(text))
            return dict;

        var lines = text.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        foreach (var line in lines)
        {
            var idx = line.IndexOf(':');
            if (idx > 0)
            {
                var key = line.Substring(0, idx).Trim();
                var value = line.Substring(idx + 1).Trim();
                dict[key] = value;
            }
        }
        return dict;
    }

    /// <summary>
    /// Finds the full path to an executable in the system PATH.
    /// Returns null if not found.
    /// </summary>
    /// <param name="exeName">Executable name (e.g., "exiftool.exe").</param>
    /// <returns>Full path to executable or null.</returns>
    private static string FindExecutableOnPath(string exeName)
    {
        var paths = Environment.GetEnvironmentVariable("PATH")?.Split(';') ?? Array.Empty<string>();
        foreach (var dir in paths)
        {
            var candidate = Path.Combine(dir.Trim(), exeName);
            if (File.Exists(candidate))
                return candidate;
            candidate = Path.ChangeExtension(candidate, ".exe");
            if (File.Exists(candidate))
                return candidate;
        }
        return null;
    }

}