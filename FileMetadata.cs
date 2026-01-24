namespace MediaMetadata;

/// <summary>
/// Encapsulates metadata from a file.
/// </summary>
public class FileMetadata
{
    /// <summary>
    /// Constructor
    /// </summary>
    /// <param name="filePath">File path.</param>
    public FileMetadata(string filePath)
    {
        FilePath = filePath;
        if (!File.Exists(filePath))
            throw new Exception($"Cannot find file geo.jpg");

        if (Path.GetExtension(filePath).Equals(".mpg", StringComparison.InvariantCultureIgnoreCase))
            Metadata = new();
        else
        {
            var stdout = Process.RunApplication("exiftool", [ filePath ]);
            Metadata = ParseKeyValueText(stdout);
        }
    }

    /// <summary>The filepath.</summary>
    public string FilePath { get; }

    /// <summary>The metadata.</summary>
    public Dictionary<string, string> Metadata { get; }

    /// <summary>
    /// Gets the coordinates from the metadata.
    /// </summary>
    public (double latitude, char latitudeRef, double longitude, char longitudeRef, double altitude, int altitudeRef) Coordinates()
    {
        if (!Metadata.ContainsKey("GPS Latitude"))
            throw new Exception($"No latitude in file {FilePath}");

        double latitude = ConvertLatLongToDecimal(Metadata["GPS Latitude"]);
        double longitude = ConvertLatLongToDecimal(Metadata["GPS Longitude"]);
        double altitude = 0;
        if (Metadata.ContainsKey("GPS Altitude"))
        {
            string[] tokens = Metadata["GPS Altitude"].Split(" ");
            if (tokens.Length > 0)
                double.TryParse(tokens[0], out altitude);
        }
        char latitudeRef = latitude >= 0 ? 'N' : 'S';
        char longitudeRef = longitude >= 0 ? 'E' : 'W';
        int altitudeRef = altitude >= 0 ? 0 : 1;
        return (latitude, latitudeRef, longitude, longitudeRef, altitude, altitudeRef);
    }

    /// <summary>
    /// Convert a EXIF lat/long string to decimal.
    /// </summary>
    /// <param name="latitude"></param>
    /// <returns></returns>
    /// <exception cref="FormatException"></exception>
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
}