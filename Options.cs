using CommandLine;

namespace MediaMetadata;

public class Options
{

    [Option("GeoSubDir", Required = false, HelpText = "Set the latitude/longitude from a file with the closest CreateDate in a directory.")]
    public string GeoPath { get; set; }
    
    [Option("CreateDate", Required = false, HelpText = "Set the CreateDate from the filename")]
    public string CreateDate { get; set; }

    [Option("ConvertVideo", Required = false, HelpText = "Convert video (vcodec/acodec)")]
    public string ConvertVideo { get; set; }

    [Option("Description", Required = false, HelpText = "Get description from filename")]
    public bool Description { get; set; }

    [Option("TimeZone", Required = false, HelpText = "If timezone is missing from CreateDate, add tz (e.g. +10:00)")]
    public string AddMissingTimeZone { get; set; }        

    [Option("Overwrite", Required = false, HelpText = "Overwrite?")]
    public bool Overwrite { get; set; }        

    [Value(0, HelpText = "Filenames / Directories")]
    public IEnumerable<string> Paths { get; set; }
}
