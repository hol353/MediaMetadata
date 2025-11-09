namespace MediaMetadata;

/// <summary>
/// Encapsulates the return geo location coordinates for a datetime.
/// </summary>
public class Geo
{
    private FileMetadata geoFile;

    /// <summary>
    /// Constructor
    /// </summary>
    /// <param name="directoryPath"></param>
    public Geo(string directoryPath)
    {
        string geoFilePath = Path.Combine(directoryPath, "geo.jpg");
        geoFile = new FileMetadata(geoFilePath);
    }

    public string FilePath => geoFile.FilePath;

    /// <summary>
    /// Gets the geo coordinates from the metadata.
    /// </summary>
    public (double latitude, char latitudeRef, double longitude, char longitudeRef, double altitude, int altitudeRef) Coordinates()
    {
        return geoFile.Coordinates();
    }

    /// <summary>
    /// Gets the creation date
    /// </summary>
    /// <returns></returns>
    public string ExifCreateDate()
    {
        return geoFile.Metadata["Create Date"];
    }
}