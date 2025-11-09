namespace MediaMetadata;

public class Utility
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
}