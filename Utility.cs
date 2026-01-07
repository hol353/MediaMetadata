using System.Text.RegularExpressions;

namespace MediaMetadata;

public static class Utility
{
    /// <summary>
    /// Runs external application
    /// </summary>
    /// <param name="exeFilePath">Path to the executable file.</param>
    /// <returns>Standard out.</returns>
    public static string RunApplication(string exeFilePath, string arguments)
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

    /// <summary>
    /// Convert an EXIF string (YYYY:MM:DD HH:MM:SS[.fff][ ±HH:MM|Z]) to DateTime
    public static DateTime ToDateTime(this string dateTimeString)
    {
        if (string.IsNullOrWhiteSpace(dateTimeString))
            throw new ArgumentNullException(nameof(dateTimeString));

        const string pattern = @"^\s*(\d{4}):(\d{2}):(\d{2})[ T](\d{2}):(\d{2}):(\d{2})(?:\.(\d+))?(?:\s*([+-]\d{2}:?\d{2}|Z))?\s*$";
        var m = Regex.Match(dateTimeString, pattern, RegexOptions.Compiled | RegexOptions.CultureInvariant);
        if (!m.Success)
            throw new FormatException($"Invalid EXIF date/time format: '{dateTimeString}'.");

        int year = int.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        int month = int.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
        int day = int.Parse(m.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture);
        int hour = int.Parse(m.Groups[4].Value, System.Globalization.CultureInfo.InvariantCulture);
        int minute = int.Parse(m.Groups[5].Value, System.Globalization.CultureInfo.InvariantCulture);
        int second = int.Parse(m.Groups[6].Value, System.Globalization.CultureInfo.InvariantCulture);

        int millisecond = 0;
        if (m.Groups[7].Success)
        {
            var frac = m.Groups[7].Value;
            // Convert variable-length fractional seconds to milliseconds (pad/truncate to 3 digits)
            millisecond = int.Parse((frac + "000").Substring(0, 3), System.Globalization.CultureInfo.InvariantCulture);
        }

        if (m.Groups[8].Success)
        {
            var tz = m.Groups[8].Value;
            TimeSpan offset;
            if (tz.Equals("Z", StringComparison.OrdinalIgnoreCase))
            {
                offset = TimeSpan.Zero;
            }
            else
            {
                if (!tz.Contains(":"))
                    tz = tz.Insert(3, ":");  // +hhmm -> +hh:mm
                tz = tz.Replace("+", ""); // +hh:mm -> hh:mm

                offset = TimeSpan.Parse(tz, System.Globalization.CultureInfo.InvariantCulture);
            }

            var dto = new DateTimeOffset(year, month, day, hour, minute, second, offset).AddMilliseconds(millisecond);
            return dto.UtcDateTime;
        }
        else
        {
            return new DateTime(year, month, day, hour, minute, second, millisecond, DateTimeKind.Local);
        }
    }
    
    /// <summary>
    /// Converts a DateTime to an EXIF string (YYYY:MM:DD HH:MM:SS[.fff][ ±HH:MM|Z]).
    /// </summary>
    /// <param name="dateTime">The DateTime to convert.</param>
    /// <returns>EXIF formatted string.</returns>
    public static string ToExifString(this DateTime dateTime, string timeZoneOffset)
    {
        var utcDateTime = dateTime.ToUniversalTime();
        TimeSpan offset;
        if (string.IsNullOrEmpty(timeZoneOffset))
            offset = TimeZoneInfo.Local.GetUtcOffset(dateTime);
        else
            offset = TimeSpan.Parse(timeZoneOffset.Replace("+", string.Empty));
        string offsetString = offset == TimeSpan.Zero ? "Z" : 
            $"{(offset >= TimeSpan.Zero ? "+" : "-")}{Math.Abs(offset.Hours):D2}:{Math.Abs(offset.Minutes):D2}";

        return $"{dateTime:yyyy:MM:dd HH:mm:ss}{(dateTime.Millisecond > 0 ? $".{dateTime.Millisecond:D3}" : "")} {offsetString}";
    }
}