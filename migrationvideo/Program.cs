using System.Diagnostics;
using System.Globalization;

// Splits videos into HLS segments (.ts) plus an .m3u8 playlist using ffmpeg.
//
// Double-click mode (no arguments):
//   Processes every video file in the folder that contains the executable.
//   Each video goes to output/<video-name>/. Videos that already have output are skipped.
//
// Command-line mode:
//   migrationvideo <input-video> [--out <dir>] [--segment <seconds>] [--copy]
//
//   --out       Output directory (default: output/<video-name> next to the input file)
//   --segment   Target segment length in seconds (default: 5)
//   --copy      Do not re-encode; segments are cut only at existing keyframes,
//               so their lengths may differ from --segment.

const int DefaultSegmentSeconds = 5;
string[] videoExtensions = [".mp4", ".mkv", ".mov", ".avi", ".wmv", ".flv", ".webm", ".m4v", ".mpg", ".mpeg"];

if (args.Length == 0)
{
    int code = RunFolderMode(AppContext.BaseDirectory);
    WaitForKey();
    return code;
}

if (args.Contains("-h") || args.Contains("--help"))
{
    PrintUsage();
    return 0;
}

return RunCommandLineMode(args);

int RunFolderMode(string folder)
{
    folder = Path.GetFullPath(folder);
    Console.WriteLine($"Scanning for videos in: {folder}");
    Console.WriteLine();

    var videos = Directory.GetFiles(folder)
        .Where(f => videoExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
        .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
        .ToList();

    if (videos.Count == 0)
    {
        Console.WriteLine("No video files found. Put videos next to this program and run it again.");
        return 0;
    }

    int done = 0, skipped = 0, failed = 0;
    for (int i = 0; i < videos.Count; i++)
    {
        string video = videos[i];
        string outputDir = DefaultOutputDir(video);
        Console.WriteLine($"=== [{i + 1}/{videos.Count}] {Path.GetFileName(video)} ===");

        if (IsNonEmptyDirectory(outputDir))
        {
            Console.WriteLine($"Skipped: output already exists ({outputDir}). Delete it to re-process.");
            Console.WriteLine();
            skipped++;
            continue;
        }

        if (SplitVideo(video, outputDir, DefaultSegmentSeconds, copyMode: false)) done++;
        else failed++;
        Console.WriteLine();
    }

    Console.WriteLine($"Finished: {done} processed, {skipped} skipped, {failed} failed.");
    return failed > 0 ? 1 : 0;
}

int RunCommandLineMode(string[] arguments)
{
    string? inputPath = null;
    string? outputDir = null;
    int segmentSeconds = DefaultSegmentSeconds;
    bool copyMode = false;

    for (int i = 0; i < arguments.Length; i++)
    {
        switch (arguments[i])
        {
            case "--out":
                if (++i >= arguments.Length) return Fail("Missing value for --out.");
                outputDir = arguments[i];
                break;
            case "--segment":
                if (++i >= arguments.Length || !int.TryParse(arguments[i], out segmentSeconds) || segmentSeconds <= 0)
                    return Fail("--segment must be a positive integer (seconds).");
                break;
            case "--copy":
                copyMode = true;
                break;
            default:
                if (arguments[i].StartsWith("--")) return Fail($"Unknown option: {arguments[i]}");
                if (inputPath != null) return Fail($"Unexpected argument: {arguments[i]}");
                inputPath = arguments[i];
                break;
        }
    }

    if (inputPath == null) return Fail("Input video path is required.");

    inputPath = Path.GetFullPath(inputPath);
    if (!File.Exists(inputPath)) return Fail($"Input video not found: {inputPath}");

    outputDir = Path.GetFullPath(outputDir ?? DefaultOutputDir(inputPath));
    if (IsNonEmptyDirectory(outputDir))
        return Fail($"Output directory is not empty: {outputDir}\nDelete it or pass a different --out.");

    return SplitVideo(inputPath, outputDir, segmentSeconds, copyMode) ? 0 : 1;
}

bool SplitVideo(string inputPath, string outputDir, int segmentSeconds, bool copyMode)
{
    Directory.CreateDirectory(outputDir);

    string playlistPath = Path.Combine(outputDir, "index.m3u8");
    string segmentPattern = Path.Combine(outputDir, "segment_%04d.ts");

    var ffmpegArgs = new List<string> { "-hide_banner", "-loglevel", "error", "-stats", "-i", inputPath };

    if (copyMode)
    {
        ffmpegArgs.AddRange(["-c", "copy"]);
    }
    else
    {
        // Re-encode and force a keyframe every N seconds so every segment is exactly N seconds
        // (except possibly the last one).
        ffmpegArgs.AddRange([
            "-c:v", "libx264", "-preset", "veryfast", "-crf", "20",
            "-force_key_frames", $"expr:gte(t,n_forced*{segmentSeconds})",
            "-sc_threshold", "0",
            "-c:a", "aac", "-b:a", "128k",
        ]);
    }

    ffmpegArgs.AddRange([
        "-f", "hls",
        "-hls_time", segmentSeconds.ToString(CultureInfo.InvariantCulture),
        "-hls_playlist_type", "vod",
        "-hls_segment_filename", segmentPattern,
        playlistPath,
    ]);

    Console.WriteLine($"Input:   {inputPath}");
    Console.WriteLine($"Output:  {outputDir}");
    Console.WriteLine($"Segment: {segmentSeconds}s ({(copyMode ? "stream copy" : "re-encode H.264/AAC")})");

    var startInfo = new ProcessStartInfo("ffmpeg") { UseShellExecute = false };
    foreach (var arg in ffmpegArgs) startInfo.ArgumentList.Add(arg);

    int exitCode;
    var stopwatch = Stopwatch.StartNew();
    try
    {
        using var process = Process.Start(startInfo)!;
        process.WaitForExit();
        exitCode = process.ExitCode;
    }
    catch (System.ComponentModel.Win32Exception)
    {
        Fail("ffmpeg was not found. Install it and make sure it is on PATH.");
        return false;
    }
    stopwatch.Stop();
    Console.WriteLine();

    if (exitCode != 0)
    {
        Fail($"ffmpeg exited with code {exitCode}.");
        return false;
    }

    int segmentCount = Directory.GetFiles(outputDir, "*.ts").Length;
    Console.WriteLine($"[Success] Created {segmentCount} segments in {stopwatch.Elapsed.TotalSeconds:F1}s");
    Console.WriteLine($" - Playlist: {playlistPath}");
    return true;
}

static string DefaultOutputDir(string inputPath) =>
    Path.Combine(Path.GetDirectoryName(inputPath)!, "output", Path.GetFileNameWithoutExtension(inputPath));

static bool IsNonEmptyDirectory(string path) =>
    Directory.Exists(path) && Directory.EnumerateFileSystemEntries(path).Any();

static int Fail(string message)
{
    Console.Error.WriteLine($"[Error] {message}");
    return 1;
}

static void WaitForKey()
{
    if (Console.IsInputRedirected) return;
    Console.WriteLine();
    Console.WriteLine("Press any key to close...");
    Console.ReadKey(intercept: true);
}

static void PrintUsage()
{
    Console.WriteLine("Usage:");
    Console.WriteLine("  migrationvideo                 Process all videos in the program's folder");
    Console.WriteLine("  migrationvideo <input-video> [--out <dir>] [--segment <seconds>] [--copy]");
    Console.WriteLine();
    Console.WriteLine("  --out       Output directory (default: output/<video-name> next to the input file)");
    Console.WriteLine("  --segment   Target segment length in seconds (default: 5)");
    Console.WriteLine("  --copy      Do not re-encode (faster, but segment lengths follow existing keyframes)");
}
