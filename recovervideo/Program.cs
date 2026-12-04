// recovervideo: turns disguised segments (segment_XXXX.jpg with an 8-byte header)
// back into HLS .ts segments plus a playlist.m3u8.

using System.Globalization;
using System.Text;

const int BytesToStrip = 8;
const int SegmentSeconds = 5;

Console.Write("Enter segment folder path: ");
string? input = Console.ReadLine();
string inputDir = (input ?? string.Empty).Trim().Trim('"').TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

if (string.IsNullOrWhiteSpace(inputDir))
{
    Console.Error.WriteLine("Error: no path provided.");
    return 1;
}

if (!Directory.Exists(inputDir))
{
    Console.Error.WriteLine($"Error: folder not found: {inputDir}");
    return 1;
}

string[] segments = Directory.GetFiles(inputDir, "*.jpg")
    .OrderBy(f => Path.GetFileName(f), StringComparer.OrdinalIgnoreCase)
    .ToArray();

if (segments.Length == 0)
{
    Console.Error.WriteLine($"Error: no .jpg segments found in: {inputDir}");
    return 1;
}

string outputDir = Path.Combine(FindToolDirectory(), "output", Path.GetFileName(inputDir));
if (Directory.Exists(outputDir) && Directory.EnumerateFileSystemEntries(outputDir).Any())
{
    Console.Error.WriteLine($"Error: output folder already exists and is not empty: {outputDir}");
    return 1;
}
Directory.CreateDirectory(outputDir);

var playlist = new StringBuilder();
playlist.AppendLine("#EXTM3U");
playlist.AppendLine("#EXT-X-VERSION:3");
playlist.AppendLine($"#EXT-X-TARGETDURATION:{SegmentSeconds}");
playlist.AppendLine("#EXT-X-MEDIA-SEQUENCE:0");

long totalBytes = 0;
foreach (string segment in segments)
{
    byte[] data = File.ReadAllBytes(segment);
    if (data.Length < BytesToStrip)
    {
        Console.Error.WriteLine($"Error: file is smaller than {BytesToStrip} bytes: {segment}");
        return 1;
    }

    string tsName = Path.GetFileNameWithoutExtension(segment) + ".ts";
    File.WriteAllBytes(Path.Combine(outputDir, tsName), data[BytesToStrip..]);
    totalBytes += data.Length - BytesToStrip;

    playlist.AppendLine(string.Create(CultureInfo.InvariantCulture, $"#EXTINF:{SegmentSeconds:0.000},"));
    playlist.AppendLine(tsName);
}

playlist.AppendLine("#EXT-X-ENDLIST");
string playlistPath = Path.Combine(outputDir, "playlist.m3u8");
File.WriteAllText(playlistPath, playlist.ToString(), new UTF8Encoding(false));

Console.WriteLine($"Converted {segments.Length} segments ({totalBytes} bytes, ~{segments.Length * SegmentSeconds}s).");
Console.WriteLine($"Output folder: {outputDir}");
Console.WriteLine($"Playlist: {playlistPath}");
return 0;

// Locates the tool folder (the one containing recovervideo.csproj) by walking up from the binary location.
static string FindToolDirectory()
{
    DirectoryInfo? dir = new(AppContext.BaseDirectory);
    while (dir != null)
    {
        if (File.Exists(Path.Combine(dir.FullName, "recovervideo.csproj")))
            return dir.FullName;
        dir = dir.Parent;
    }
    return Directory.GetCurrentDirectory();
}
