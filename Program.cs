using System.Text.RegularExpressions;
using CommandLine;

namespace MediaMetadata;

partial class Program
{
    private static IEnumerable<string> videoExtensions = [".mov", ".avi", ".mp4"];

    /// <summary>
    /// Main program entrypoint.
    /// </summary>
    /// <param name="args">Command line arguments.</param>
    public static int Main(string[] args)
    {
        try
        {
            Parser.Default.ParseArguments<Options>(args)
                          .WithParsed(options =>
            {
                // Convert all paths to filenames.
                List<string> fileNames = new();
                foreach (string path in options.Paths)
                {
                    if (File.Exists(path))
                        fileNames.Add(path);
                    else
                    {
                        if (Directory.Exists(path))
                            fileNames.AddRange(Directory.GetFiles(path));
                        else
                            throw new Exception($"Unknown path {path}");
                    }
                }

                foreach (string f in fileNames)
                {
                    Console.WriteLine($"Processing {f}");
                    string fileName = f;

                    // Copy file to originals directory if it doesn't exist.
                    string originalsDirectory = Path.Combine(Path.GetDirectoryName(fileName), "Originals");
                    Directory.CreateDirectory(originalsDirectory);
                    string originalsPath = Path.Combine(originalsDirectory, Path.GetFileName(fileName));
                    if (!File.Exists(originalsPath))
                        File.Copy(fileName, originalsPath);

                    if (options.CreateDate != null)
                        AddCreateDate(fileName, options.CreateDate);
                    if (options.ConvertVideo != null)
                        fileName = ConvertVideo(fileName, options.ConvertVideo);
                    if (options.GeoPath != null)
                        AddLatitudeLongitude(fileName, options.GeoPath);
                    if (options.Description)
                        AddDescription(fileName);
                    if (options.AddMissingTimeZone != null)
                        AddTimeZone(fileName, options.AddMissingTimeZone);
                }
            });
        }
        catch (Exception err)
        {
            Console.WriteLine(err.ToString());
            return 1;
        }

        return 0;
    }

    /// <summary>
    /// Add a 'CreateDate' metadata tag to a file if the file doesn't have one.
    /// </summary>
    /// <param name="fileName">The filename to modify.</param>
    /// <param name="timeZoneOffset">The timezone offset to embed in the file.</param>
    private static void AddCreateDate(string fileName, string timeZoneOffset)
    {
        // If "Create Date" is missing from metadata then add it from geoFile.
        Match match = GetDateMatchFromFileName(fileName);
        if (match != null)
        {
            DateTime d = MatchToDateTime(match);
            Console.WriteLine($"    Adding CreateDate {d:yyyy-mm-dd}");
            Utility.RunApplication("exiftool", $" \"{fileName}\" \"-CreateDate={d.ToExifString(timeZoneOffset)}\" -overwrite_original");
            Utility.RunApplication("exiftool", $" \"{fileName}\" \"-DateTimeOriginal={d.ToExifString(timeZoneOffset)}\" -overwrite_original");
        }
    }

    /// <summary>
    /// Add timezone to 'CreateDate' metadata tag if it doesn't already have one.
    /// </summary>
    /// <param name="fileName">The file to modify.</param>
    /// <param name="timeZoneOffset">The timezone to add.</param>
    private static void AddTimeZone(string fileName, string timeZoneOffset)
    {
        var file = new FileMetadata(fileName);
        string createDate = file.Metadata["Create Date"];
        if (!file.Metadata.TryGetValue("Offset Time Original", out _))
        {
            Console.WriteLine($"    Adding missing timezone {timeZoneOffset}");

            // rewrite the create date. Lots of cameras store the create date without a timezone. Add the timezone on the next line.
            Utility.RunApplication("exiftool", $" \"{fileName}\" \"-SubSecDateTimeOriginal={createDate.ToDateTime().ToExifString(timeZoneOffset)}\" -overwrite_original");        
        }
    }    

    /// <summary>
    /// Convert a video file to a different format.
    /// </summary>
    /// <param name="fileName">The filename to modify.</param>
    /// <param name="format">The format of the file to create.</param>
    /// <returns>The updated file name.</returns>
    private static string ConvertVideo(string fileName, string format)
    {
        if (videoExtensions.Any(ext => ext.Equals(Path.GetExtension(fileName), StringComparison.InvariantCultureIgnoreCase)))
        {
            Console.WriteLine($"    Converting video to {format}");

            var file = new FileMetadata(fileName);

            string[] tokens = format.Split('/');
            if (tokens.Length != 3)
                throw new Exception($"Invalid video format {format}. Should be vcodec/acodec e.g. h264/aac/mp4");
            string destinationFileName = Path.ChangeExtension(fileName, "." + tokens[2]);
            Utility.RunApplication("ffmpeg", $"-hide_banner -loglevel error -i \"{fileName}\"\"-map_metadata 0 -vcodec {tokens[0]} -acodec {tokens[1]} -y \"{destinationFileName}\"");
            File.Delete(fileName);

            fileName = destinationFileName;
            
            // For some reason Make and Model get stripped from metadata put back in.
            string exifArguments = null;
            if (file.Metadata.TryGetValue("Make", out string make))
                exifArguments += $" -Make=\"{make}\"";
            if (file.Metadata.TryGetValue("Camera Model Name", out string model))
                exifArguments += $" -Model=\"{model}\"";
            if (exifArguments != null)
                Utility.RunApplication("exiftool", $" \"{fileName}\" {exifArguments} -overwrite_original");
        }
        return fileName;
    }

    /// <summary>
    /// Add latitude/longitude to file.
    /// </summary>
    /// <param name="fileName">The filename to modify.</param>
    /// <param name="geoPath">The name of the subdirectory to search for the closest image.</param>
    private static void AddLatitudeLongitude(string fileName, string geoPath)
    {
        var file = new FileMetadata(fileName);

        string createDateString = file.Metadata["Create Date"];
        DateTime createDate = createDateString.ToDateTime();
        
        // If Latitude/Longitude is missing from metadata then add it from geoFile.
        if (!file.Metadata.ContainsKey("GPS Latitude"))
        {
            Console.WriteLine($"    Adding latitude/longitude");

            string fullGeoPath = Path.Combine(Path.GetDirectoryName(fileName), geoPath);
            var geo = new Geo(fullGeoPath);
            var coords = geo.Coordinates(createDate);
            string exifArguments = $"-GPSLatitude={coords.latitude} -GPSLatitudeRef={coords.latitudeRef} " +
                                   $"-GPSLongitude={coords.longitude} -GPSLongitudeRef={coords.longitudeRef} " +
                                   $"-GPSAltitude={coords.altitude} -GPSAltitudeRef={coords.altitudeRef}";
            Utility.RunApplication("exiftool", $" \"{fileName}\" {exifArguments} -overwrite_original");
        }
    }  
    
    /// <summary>
    /// Add a 'description' tag to a file. The filename (without the date) will be used as the description.
    /// </summary>
    /// <param name="fileName">The file name to modify</param>
    private static void AddDescription(string fileName)
    {
        Match match = GetDateMatchFromFileName(fileName);
        if (match != null)
        {
            var description = fileName.Remove(match.Index, match.Length);
            description = Path.GetFileNameWithoutExtension(description).Trim();
            Console.WriteLine($"    Adding Description: {description}");
            Utility.RunApplication("exiftool", $" \"{fileName}\" -ImageDescription=\"{description}\" -XPTitle=\"{description}\" -Title=\"{description}\" -Description=\"{description}\" -overwrite_original");
        }
    }

    /// <summary>
    /// Try and do a regex date match for a date
    /// </summary>
    /// <param name="st">The string to search for the date.</param>
    /// <returns>Date or null if not found.</returns>
    private static Match GetDateMatchFromFileName(string st)
    {
        string[] patterns = [@"(?<year>\d{4})[-|_](?<month>\d{1,2})[-|_](?<day>\d{1,2})", 
                             @"(?<year>\d{4})[-|_](?<month>\d{1,2})",
                             @"(?<year>\d{4})"];

        foreach (var pattern in patterns)
        {
            var match = Regex.Match(st, pattern);
            if (match.Success)
                return match;
        }
        return null;
    }

    /// <summary>
    /// Convert the date regex match to a datetime.
    /// </summary>
    /// <param name="match">The regex match containing year, month, day groups.</param>
    /// <returns></returns>
    private static DateTime MatchToDateTime(Match match)
    {
        int year = Convert.ToInt32(match.Groups["year"].Value);
        int month = 1;
        int day = 1;
        if (match.Groups.TryGetValue("month", out var m))
            month = Convert.ToInt32(m.Value);
        if (match.Groups.TryGetValue("day", out var d))
            day = Convert.ToInt32(d.Value);
        return new DateTime(year, month, day);
    }    
}