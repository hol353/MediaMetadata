namespace MediaMetadata;

/// <summary>
/// Encapsulates the return geo location coordinates for a datetime.
/// </summary>
public class Geo
{
    private readonly List<FileMetadata> geoFiles;

    /// <summary>
    /// Constructor
    /// </summary>
    /// <param name="directoryPath"></param>
    public Geo(string directoryPath)
    {
        string geoDirectoryPath = Path.Combine(directoryPath, "geo");
        geoFiles = Directory.GetFiles(geoDirectoryPath)
                            .Select(f => new FileMetadata(f))
                            .ToList();
        if (geoFiles.Count == 0)
            throw new Exception("Cannot find any files in a 'geo' sub directory.");
    }

        /// <summary>
    /// Gets the geo coordinates from the metadata.
    /// </summary>
    public (double latitude, char latitudeRef, double longitude, char longitudeRef, double altitude, int altitudeRef) Coordinates(DateTime dateTime)
    {
        var orderedPhotos = geoFiles.OrderBy(g => Math.Abs((g.Metadata["Create Date"].ToDateTime() - dateTime).Minutes));
        return orderedPhotos.First().Coordinates();
    }

    /// <summary>
    /// Gets the creation date
    /// </summary>
    /// <returns></returns>
    public string GetCreateDate()
    {
        if (geoFiles.Count != 1)
            throw new Exception("Can only get a creation date when there is 1 geo file.");
        return geoFiles.First().Metadata["Create Date"];
    }
}