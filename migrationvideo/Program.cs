
using System.Diagnostics;
using System.Globalization;

// Splits videos into HLS segments (.ts) plus an .m3u8 playlist.
// Also extracts the first frame of each segment as a JPEG image.

const int DefaultSegmentSeconds = 5;

string[] videoExtensions =
[
    ".mp4", ".mkv", ".mov", ".avi", ".wmv",
    ".flv", ".webm", ".m4v", ".mpg", ".mpeg"
];

if (args.Length == 0)
{
    ResetOutputRoot(AppContext.BaseDirectory);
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
        .Where(f => videoExtensions.Contains(
            Path.GetExtension(f).ToLowerInvariant()))
        .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
        .ToList();

    if (videos.Count == 0)
    {
        Console.WriteLine("No video files found.");
        return 0;
    }

    int done = 0, failed = 0;

    for (int i = 0; i < videos.Count; i++)
    {
        string video = videos[i];
        string outputDir = DefaultOutputDir(video);

        Console.WriteLine(
            $"=== [{i + 1}/{videos.Count}] {Path.GetFileName(video)} ===");

        if (SplitVideo(video, outputDir, DefaultSegmentSeconds, false))
            done++;
        else
            failed++;

        Console.WriteLine();
    }

    Console.WriteLine(
        $"Finished: {done} processed, {failed} failed.");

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
                if (++i >= arguments.Length)
                    return Fail("Missing value for --out.");

                outputDir = arguments[i];
                break;

            case "--segment":
                if (++i >= arguments.Length ||
                    !int.TryParse(arguments[i], out segmentSeconds) ||
                    segmentSeconds <= 0)
                    return Fail("--segment must be positive.");

                break;

            case "--copy":
                copyMode = true;
                break;

            default:
                if (arguments[i].StartsWith("--"))
                    return Fail($"Unknown option: {arguments[i]}");

                if (inputPath != null)
                    return Fail($"Unexpected argument: {arguments[i]}");

                inputPath = arguments[i];
                break;
        }
    }

    if (inputPath == null)
        return Fail("Input video path is required.");

    inputPath = Path.GetFullPath(inputPath);

    if (!File.Exists(inputPath))
        return Fail($"Video not found: {inputPath}");

    outputDir = Path.GetFullPath(
        outputDir ?? DefaultOutputDir(inputPath));

    if (IsNonEmptyDirectory(outputDir))
        return Fail($"Output directory is not empty: {outputDir}");

    return SplitVideo(
        inputPath, outputDir, segmentSeconds, copyMode) ? 0 : 1;
}

bool SplitVideo(
    string inputPath,
    string outputDir,
    int segmentSeconds,
    bool copyMode)
{
    Directory.CreateDirectory(outputDir);

    string playlistPath =
        Path.Combine(outputDir, "index.m3u8");

    string segmentPattern =
        Path.Combine(outputDir, "segment_%04d.ts");

    var ffmpegArgs = new List<string>
    {
        "-hide_banner",
        "-loglevel", "error",
        "-stats",
        "-i", inputPath
    };

    if (copyMode)
    {
        ffmpegArgs.AddRange(["-c", "copy"]);
    }
    else
    {
        ffmpegArgs.AddRange([
            "-c:v", "libx264",
            "-preset", "veryfast",
            "-crf", "20",
            "-force_key_frames",
            $"expr:gte(t,n_forced*{segmentSeconds})",
            "-sc_threshold", "0",
            "-c:a", "aac",
            "-b:a", "128k"
        ]);
    }

    ffmpegArgs.AddRange([
        "-f", "hls",
        "-hls_time", segmentSeconds.ToString(
            CultureInfo.InvariantCulture),
        "-hls_playlist_type", "vod",
        "-hls_segment_filename", segmentPattern,
        playlistPath
    ]);

    Console.WriteLine($"Input:   {inputPath}");
    Console.WriteLine($"Output:  {outputDir}");
    Console.WriteLine($"Segment: {segmentSeconds}s");

    var startInfo = new ProcessStartInfo("ffmpeg")
    {
        UseShellExecute = false
    };

    foreach (var arg in ffmpegArgs)
        startInfo.ArgumentList.Add(arg);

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
        Fail("ffmpeg was not found. Install FFmpeg and add it to PATH.");
        return false;
    }

    stopwatch.Stop();

    if (exitCode != 0)
    {
        Fail($"FFmpeg exited with code {exitCode}.");
        return false;
    }

    // Count generated TS segments.
    var tsFiles = Directory.GetFiles(outputDir, "*.ts")
        .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
        .ToList();

    Console.WriteLine();
    Console.WriteLine($"Created {tsFiles.Count} TS segments.");

    // Extract first frame from each segment into JPEG files.
    string imageDir = Path.Combine(outputDir, "images");
    Directory.CreateDirectory(imageDir);

    int imageSuccess = 0;
    int imageFailed = 0;

    Console.WriteLine("Extracting JPEG images...");

    foreach (string tsFile in tsFiles)
    {
        string jpgPath = Path.Combine(
            imageDir,
            Path.GetFileNameWithoutExtension(tsFile) + ".jpg"
        );

        if (ConvertTsToJpg(tsFile, jpgPath))
        {
            imageSuccess++;
        }
        else
        {
            imageFailed++;
            Console.WriteLine(
                $"Failed: {Path.GetFileName(tsFile)}");
        }
    }

    Console.WriteLine();
    Console.WriteLine("========== RESULT ==========");
    Console.WriteLine($"TS segments: {tsFiles.Count}");
    Console.WriteLine($"JPG created: {imageSuccess}");
    Console.WriteLine($"JPG failed:  {imageFailed}");
    Console.WriteLine($"Playlist:    {playlistPath}");
    Console.WriteLine($"Images:      {imageDir}");
    Console.WriteLine($"Elapsed:     {stopwatch.Elapsed.TotalSeconds:F1}s");

    return imageFailed == 0;
}

// Extract the first video frame of a TS segment as JPEG.
bool ConvertTsToJpg(string tsPath, string outputPath)
{
    var startInfo = new ProcessStartInfo("ffmpeg")
    {
        UseShellExecute = false
    };

    string[] arguments =
    [
        "-hide_banner",
        "-loglevel", "error",
        "-y",
        "-i", tsPath,
        "-frames:v", "1",
        "-q:v", "2",
        outputPath
    ];

    foreach (var arg in arguments)
        startInfo.ArgumentList.Add(arg);

    try
    {
        using var process = Process.Start(startInfo)!;
        process.WaitForExit();

        return process.ExitCode == 0 &&
               File.Exists(outputPath);
    }
    catch
    {
        return false;
    }
}

// Deletes the shared "output" folder before a fresh run, so leftovers from a
// previous video never mix with the new one.
static void ResetOutputRoot(string folder)
{
    string outputRoot = Path.Combine(Path.GetFullPath(folder), "output");

    if (!Directory.Exists(outputRoot))
        return;

    Console.WriteLine($"Resetting output folder: {outputRoot}");
    Directory.Delete(outputRoot, recursive: true);
    Console.WriteLine();
}

static string DefaultOutputDir(string inputPath) =>
    Path.Combine(
        Path.GetDirectoryName(inputPath)!,
        "output",
        Path.GetFileNameWithoutExtension(inputPath));

static bool IsNonEmptyDirectory(string path) =>
    Directory.Exists(path) &&
    Directory.EnumerateFileSystemEntries(path).Any();

static int Fail(string message)
{
    Console.Error.WriteLine($"[Error] {message}");
    return 1;
}

static void WaitForKey()
{
    if (Console.IsInputRedirected)
        return;

    Console.WriteLine();
    Console.WriteLine("Press any key to close...");
    Console.ReadKey(intercept: true);
}

static void PrintUsage()
{
    Console.WriteLine("Usage:");
    Console.WriteLine(
        "  migrationvideo");

    Console.WriteLine(
        "  migrationvideo <input-video> [--out <dir>] [--segment <seconds>] [--copy]");

    Console.WriteLine();
    Console.WriteLine("Options:");
    Console.WriteLine("  --out       Output directory");
    Console.WriteLine("  --segment   Segment length (default: 5 seconds)");
    Console.WriteLine("  --copy      Stream copy without re-encoding");
}
