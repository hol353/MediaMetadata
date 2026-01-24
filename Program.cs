using System.Text.RegularExpressions;
using CommandLine;

namespace MediaMetadata;

partial class Program
{
    private static IEnumerable<string> videoExtensions = [".mpg", ".wmv", ".mod", ".mov", ".avi", ".mp4"];

    /// <summary>
    /// Main program entrypoint.
    /// </summary>
    /// <param name="args">Command line arguments.</param>
    public static int Main(string[] args)
    {
        int errorCode = 0;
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
                    try
                    {
                        Console.WriteLine($"Processing {f}");
                        string fileName = f;

                        // Copy file to originals directory if it doesn't exist.
                        if (!options.Overwrite)
                        {
                            string originalsDirectory = Path.Combine(Path.GetDirectoryName(fileName), "Originals");
                            Directory.CreateDirectory(originalsDirectory);
                            string originalsPath = Path.Combine(originalsDirectory, Path.GetFileName(fileName));
                            if (!File.Exists(originalsPath))
                                File.Copy(fileName, originalsPath);
                        }

                        var file = new FileMetadata(fileName);

                        if (options.ConvertVideo != null)
                            fileName = ConvertVideo(fileName, file, options.ConvertVideo);
                        if (options.CreateDate != null)
                            AddCreateDate(fileName, options.CreateDate);
                        if (options.GeoPath != null)
                            AddLatitudeLongitude(fileName, file, options.GeoPath);
                        if (options.Description)
                            AddDescription(fileName);
                        if (options.AddMissingTimeZone != null)
                            AddTimeZone(fileName, file, options.AddMissingTimeZone);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine(ex.ToString());
                        errorCode = 1;
                    }
                }
            });
        }
        catch (Exception err)
        {
            Console.WriteLine(err.ToString());
            errorCode = 1;
        }

        return errorCode;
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
            Console.WriteLine($"    Adding CreateDate {d:yyyy-MM-dd HH-mm-ss}");
            SetCreateDate(fileName, d, timeZoneOffset);
        }
    }

    /// <summary>
    /// Add timezone to 'CreateDate' metadata tag if it doesn't already have one.
    /// </summary>
    /// <param name="fileName">The file to modify.</param>
    /// <param name="timeZoneOffset">The timezone to add.</param>
    private static void AddTimeZone(string fileName, FileMetadata file, string timeZoneOffset)
    {
       
        string createDate = GetCreateDate(file);
        if (GetCreateDate(file) != null)
        {
            if (!file.Metadata.TryGetValue("Offset Time Original", out _))
            {
                Console.WriteLine($"    Adding missing timezone {timeZoneOffset}");
                SetCreateDate(fileName, createDate.ToDateTime(), timeZoneOffset);
            }
        }
        else
            Console.WriteLine($"    WARNING: No 'Create Date' found. Cannot add time zone");
    }

    /// <summary>
    /// Get media create date
    /// </summary>
    /// <param name="fileName">The file to modify.</param>
    private static string GetCreateDate(FileMetadata file)
    {
        if (!file.Metadata.TryGetValue("Create Date", out string createDate))
            if (!file.Metadata.TryGetValue("Media Create Date", out createDate))
                file.Metadata.TryGetValue("DateTimeOriginal", out createDate);

        return createDate;
    }

    /// <summary>
    /// Set create date.
    /// </summary>
    /// <param name="fileName">The file to modify.</param>
    /// <param name="createDate">The date</param>
    /// <param name="timeZoneOffset">The timezone offset</param>
    private static void SetCreateDate(string fileName, DateTime createDate, string timeZoneOffset)
    {
        // rewrite the create date. Lots of cameras store the create date without a timezone. Add the timezone on the next line.
        string exifString = createDate.ToExifString(timeZoneOffset);

        if (videoExtensions.Any(ext => ext.Equals(Path.GetExtension(fileName), StringComparison.InvariantCultureIgnoreCase)))
            Process.RunApplication("exiftool", [ fileName,
                                                        $"-CreateDate={exifString}",
                                                        $"-overwrite_original" ]);

        else
            Process.RunApplication("exiftool", [ fileName,
                                                        $"-SubSecDateTimeOriginal={exifString}",
                                                        $"-SubSecCreateDate={exifString}",
                                                        $"-overwrite_original" ]);
    }

    /// <summary>
    /// Convert a video file to a different format.
    /// </summary>
    /// <param name="fileName">The filename to modify.</param>
    /// <param name="format">The format of the file to create.</param>
    /// <returns>The updated file name.</returns>
    private static string ConvertVideo(string fileName, FileMetadata file, string format)
    {
        if (videoExtensions.Any(ext => ext.Equals(Path.GetExtension(fileName), StringComparison.InvariantCultureIgnoreCase)))
        {
            Console.WriteLine($"    Converting video to {format}");

            string tempFileName = Path.ChangeExtension(fileName, ".new.mp4");

            List<string> arguments = ["-i", fileName,
                                      "-map_metadata", "0",
                                      "-y", tempFileName];

            arguments.AddRange(format.Split(' ', StringSplitOptions.RemoveEmptyEntries));

            Process.RunApplication("ffmpeg", arguments.ToArray());  

            // For some reason Make and Model get stripped from metadata put back in.
            List<string> exifArguments = [ tempFileName ];
            if (file.Metadata.TryGetValue("Make", out string make))
                exifArguments.Add($"-Make={make}");
            if (file.Metadata.TryGetValue("Camera Model Name", out string model))
                exifArguments.Add($"-Model={model}");
            exifArguments.Add("-overwrite_original");

            if (exifArguments != null)
                Process.RunApplication("exiftool", exifArguments.ToArray());

            File.Delete(fileName);
            string newFileName = tempFileName.Replace(".new", string.Empty);
            File.Move(tempFileName, newFileName, overwrite: true);

            fileName = newFileName;
           
        }
        return fileName;
    }

    /// <summary>
    /// Add latitude/longitude to file.
    /// </summary>
    /// <param name="fileName">The filename to modify.</param>
    /// <param name="geoPath">The name of the subdirectory to search for the closest image.</param>
    private static void AddLatitudeLongitude(string fileName, FileMetadata file, string geoPath)
    {
        if (file.Metadata.TryGetValue("Create Date", out string createDateString))
        {
            DateTime createDate = createDateString.ToDateTime();
            
            // If Latitude/Longitude is missing from metadata then add it from geoFile.
            if (!file.Metadata.ContainsKey("GPS Latitude"))
            {
                Console.WriteLine($"    Adding latitude/longitude");

                string fullGeoPath = Path.Combine(Path.GetDirectoryName(fileName), geoPath);
                var geo = new Geo(fullGeoPath);
                var coords = geo.Coordinates(createDate);
                Process.RunApplication("exiftool", [ fileName,
                                                     $"-GPSLatitude={coords.latitude}",
                                                     $"-GPSLatitudeRef={coords.latitudeRef}",
                                                     $"-GPSLongitude={coords.longitude}",
                                                     $"-GPSLongitudeRef={coords.longitudeRef}",
                                                     $"-GPSAltitude={coords.altitude}",
                                                     $"-GPSAltitudeRef={coords.altitudeRef}",
                                                     $"-overwrite_original"]);
            }
        }
        else
            Console.WriteLine($"    WARNING: No 'Create Date' found. Cannot add latitude/longitude");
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
            Process.RunApplication("exiftool", [fileName,
                                                $"-ImageDescription={description}",
                                                $"-XPTitle={description}",
                                                $"-Title={description}",
                                                $"-Description={description}",
                                                $"-overwrite_original"]);
        }
    }

    /// <summary>
    /// Try and do a regex date match for a date
    /// </summary>
    /// <param name="st">The string to search for the date.</param>
    /// <returns>Date or null if not found.</returns>
    private static Match GetDateMatchFromFileName(string st)
    {
        string[] patterns = [@"(?<year>\d{4})[-|_](?<month>\d{1,2})[-|_](?<day>\d{1,2}) (?<hour>\d{1,2})\.(?<minute>\d{1,2})\.(?<second>\d{1,2})", 
                             @"(?<year>\d{4})[-|_](?<month>\d{1,2})[-|_](?<day>\d{1,2})", 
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

        // Look for hour, minute, second
        int hour;
        int minute;
        int second;
        if (match.Groups.TryGetValue("hour", out var g))
        {
            hour = Convert.ToInt32(g.Value);
            minute = Convert.ToInt32(match.Groups["minute"].Value);
            second = Convert.ToInt32(match.Groups["second"].Value);
            return new DateTime(year, month, day, hour, minute, second);
        }
        
        return new DateTime(year, month, day);
    }    
}