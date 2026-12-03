// recovervideo: strips the first 8 bytes of a file and writes the result as .ts into the output folder.

const int BytesToStrip = 8;

Console.Write("Enter file path: ");
string? input = Console.ReadLine();
string path = (input ?? string.Empty).Trim().Trim('"');

if (string.IsNullOrWhiteSpace(path))
{
    Console.Error.WriteLine("Error: no path provided.");
    return 1;
}

if (!File.Exists(path))
{
    Console.Error.WriteLine($"Error: file not found: {path}");
    return 1;
}

byte[] data = File.ReadAllBytes(path);
if (data.Length < BytesToStrip)
{
    Console.Error.WriteLine($"Error: file is smaller than {BytesToStrip} bytes.");
    return 1;
}

string outputDir = Path.Combine(FindToolDirectory(), "output");
Directory.CreateDirectory(outputDir);

string targetPath = Path.Combine(outputDir, Path.GetFileNameWithoutExtension(path) + ".ts");
if (File.Exists(targetPath))
{
    Console.Error.WriteLine($"Error: target file already exists: {targetPath}");
    return 1;
}

// The original file is left untouched.
File.WriteAllBytes(targetPath, data[BytesToStrip..]);

Console.WriteLine($"Stripped {BytesToStrip} bytes ({data.Length} -> {data.Length - BytesToStrip} bytes).");
Console.WriteLine($"Output: {targetPath}");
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
