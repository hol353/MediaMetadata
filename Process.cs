using System.Diagnostics;
using System.Text;

namespace MediaMetadata;

public class Process
{
    private static StringBuilder output = new();
    private static StringBuilder error = new();

    /// <summary>
    /// Runs external application
    /// </summary>
    /// <param name="exeFilePath">Path to the executable file.</param>
    /// <returns>Standard out.</returns>
    public static string RunApplication(string exeFilePath, string[] arguments)
    {
        output.Clear();
        error.Clear();

        StringBuilder argumentString = new();
        foreach (var arg in arguments)
            argumentString.Append($" \"{arg}\"");
        
        var processStartInfo = new ProcessStartInfo
        {
            FileName = exeFilePath,
            Arguments = argumentString.ToString(),
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        using var process = System.Diagnostics.Process.Start(processStartInfo)
            ?? throw new InvalidOperationException($"Failed to start {exeFilePath}.");
        process.EnableRaisingEvents = true;
        process.OutputDataReceived += Process_OutputDataReceived;
        process.ErrorDataReceived += Process_ErrorDataReceived;

        process.BeginErrorReadLine();
        process.BeginOutputReadLine(); 

        process.WaitForExit();

        if (process.ExitCode != 0)
            throw new Exception($"{exeFilePath} exited with code {process.ExitCode}: {error}{Environment.NewLine}{output}");

        return output.ToString();
    }

    private static void Process_ErrorDataReceived(object sender, DataReceivedEventArgs e)
    {
        if (e.Data != null)
            error.AppendLine(e.Data);
    }

    private static void Process_OutputDataReceived(object sender, DataReceivedEventArgs e)
    {
        if (e.Data != null)
            output.AppendLine(e.Data);
    }    
}