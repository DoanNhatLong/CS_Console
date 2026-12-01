using System.Diagnostics;
using System.Globalization;

// Splits a video into HLS segments (.ts) plus an .m3u8 playlist using ffmpeg.
//
// Usage:
//   migrationvideo <input-video> [--out <dir>] [--segment <seconds>] [--copy]
//
//   --out       Output directory (default: output/<video-name> next to the input file)
//   --segment   Target segment length in seconds (default: 5)
//   --copy      Do not re-encode; segments are cut only at existing keyframes,
//               so their lengths may differ from --segment.

const int DefaultSegmentSeconds = 5;

if (args.Length == 0 || args.Contains("-h") || args.Contains("--help"))
{
    PrintUsage();
    return args.Length == 0 ? 1 : 0;
}

string? inputPath = null;
string? outputDir = null;
int segmentSeconds = DefaultSegmentSeconds;
bool copyMode = false;

for (int i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--out":
            if (++i >= args.Length) return Fail("Missing value for --out.");
            outputDir = args[i];
            break;
        case "--segment":
            if (++i >= args.Length || !int.TryParse(args[i], out segmentSeconds) || segmentSeconds <= 0)
                return Fail("--segment must be a positive integer (seconds).");
            break;
        case "--copy":
            copyMode = true;
            break;
        default:
            if (args[i].StartsWith("--")) return Fail($"Unknown option: {args[i]}");
            if (inputPath != null) return Fail($"Unexpected argument: {args[i]}");
            inputPath = args[i];
            break;
    }
}

if (inputPath == null) return Fail("Input video path is required.");

inputPath = Path.GetFullPath(inputPath);
if (!File.Exists(inputPath)) return Fail($"Input video not found: {inputPath}");

string videoName = Path.GetFileNameWithoutExtension(inputPath);
outputDir = Path.GetFullPath(outputDir
    ?? Path.Combine(Path.GetDirectoryName(inputPath)!, "output", videoName));

if (Directory.Exists(outputDir) && Directory.EnumerateFileSystemEntries(outputDir).Any())
    return Fail($"Output directory is not empty: {outputDir}\nDelete it or pass a different --out.");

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
Console.WriteLine();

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
    return Fail("ffmpeg was not found. Install it and make sure it is on PATH.");
}
stopwatch.Stop();

if (exitCode != 0) return Fail($"ffmpeg exited with code {exitCode}.");

int segmentCount = Directory.GetFiles(outputDir, "*.ts").Length;
Console.WriteLine();
Console.WriteLine($"[Success] Created {segmentCount} segments in {stopwatch.Elapsed.TotalSeconds:F1}s");
Console.WriteLine($" - Playlist: {playlistPath}");
return 0;

static int Fail(string message)
{
    Console.Error.WriteLine($"[Error] {message}");
    return 1;
}

static void PrintUsage()
{
    Console.WriteLine("Usage: migrationvideo <input-video> [--out <dir>] [--segment <seconds>] [--copy]");
    Console.WriteLine();
    Console.WriteLine("  --out       Output directory (default: output/<video-name> next to the input file)");
    Console.WriteLine("  --segment   Target segment length in seconds (default: 5)");
    Console.WriteLine("  --copy      Do not re-encode (faster, but segment lengths follow existing keyframes)");
}
