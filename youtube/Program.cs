using System.ComponentModel;
using System.Diagnostics;
using System.Text;

const string DefaultOutputDirectory = @"D:\0 Tutorial\Database";
const int MaxHeight = 1080;

Console.OutputEncoding = Encoding.UTF8;

var url = args.Length > 0 ? args[0] : Prompt("Paste a YouTube playlist or video link: ");
var outputDirectory = args.Length > 1 ? args[1] : DefaultOutputDirectory;

if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || !IsYoutubeHost(uri.Host))
{
    Console.Error.WriteLine($"Error: not a YouTube link: '{url}'");
    return 1;
}

foreach (var tool in new[] { "yt-dlp", "ffmpeg" })
{
    if (!IsOnPath(tool))
    {
        Console.Error.WriteLine($"Error: '{tool}' was not found on PATH. Install it with: winget install {(tool == "ffmpeg" ? "Gyan.FFmpeg" : "yt-dlp.yt-dlp")}");
        return 1;
    }
}

Directory.CreateDirectory(outputDirectory);

string[] commonArguments =
[
    "--paths", outputDirectory,
    "--output", "%(playlist_index&{} - |)s%(title)s.%(ext)s",
    "--windows-filenames",
    "--ignore-errors",
];

var videoExitCode = RunYtDlp(
[
    // Prefer MP4/M4A streams up to MaxHeight and merge them into a single MP4 file.
    "--format-sort", $"res:{MaxHeight},vcodec:h264,acodec:m4a",
    "--format", $"bv*[height<={MaxHeight}]+ba/b[height<={MaxHeight}]",
    "--merge-output-format", "mp4",
    // Videos listed in the archive are skipped, so an interrupted run can simply be restarted.
    "--download-archive", Path.Combine(outputDirectory, "downloaded.txt"),
    .. commonArguments,
    "--",
    url,
]);

// Subtitles are fetched in a separate pass without the archive, so videos downloaded earlier get them too.
// yt-dlp does not download a subtitle file that already exists.
var subtitleExitCode = RunYtDlp(
[
    "--skip-download",
    "--write-subs",
    "--sub-langs", "en",
    "--sub-format", "srt/best",
    "--convert-subs", "srt",
    .. commonArguments,
    "--",
    url,
]);

var exitCode = videoExitCode != 0 ? videoExitCode : subtitleExitCode;

var videoCount = Directory.GetFiles(outputDirectory, "*.mp4").Length;
Console.WriteLine();
Console.WriteLine($"MP4 files in output folder: {videoCount}");
Console.WriteLine($"Subtitle files in output folder: {Directory.GetFiles(outputDirectory, "*.srt").Length}");
Console.WriteLine($"Output folder: {outputDirectory}");
if (exitCode != 0)
{
    Console.Error.WriteLine($"Error: yt-dlp exited with code {exitCode}. Run again to retry failed downloads.");
}

return exitCode;

static int RunYtDlp(string[] arguments)
{
    var startInfo = new ProcessStartInfo("yt-dlp") { UseShellExecute = false };
    foreach (var argument in arguments)
    {
        startInfo.ArgumentList.Add(argument);
    }

    using var process = Process.Start(startInfo)!;
    process.WaitForExit();
    return process.ExitCode;
}

static string Prompt(string message)
{
    Console.Write(message);
    return Console.ReadLine()?.Trim().Trim('"') ?? string.Empty;
}

static bool IsYoutubeHost(string host) =>
    host.Equals("youtu.be", StringComparison.OrdinalIgnoreCase) ||
    host.Equals("youtube.com", StringComparison.OrdinalIgnoreCase) ||
    host.EndsWith(".youtube.com", StringComparison.OrdinalIgnoreCase);

static bool IsOnPath(string tool)
{
    try
    {
        var startInfo = new ProcessStartInfo(tool, tool == "ffmpeg" ? "-version" : "--version")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        using var process = Process.Start(startInfo)!;
        process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return true;
    }
    catch (Win32Exception)
    {
        return false;
    }
}
