// recovervideo: strips the first 8 bytes of a file and renames it to .ts.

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

string targetPath = Path.ChangeExtension(path, ".ts");
if (!string.Equals(Path.GetFullPath(targetPath), Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase)
    && File.Exists(targetPath))
{
    Console.Error.WriteLine($"Error: target file already exists: {targetPath}");
    return 1;
}

// Strip the header in place, then rename.
File.WriteAllBytes(path, data[BytesToStrip..]);
if (!string.Equals(Path.GetFullPath(targetPath), Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase))
{
    File.Move(path, targetPath);
}

Console.WriteLine($"Stripped {BytesToStrip} bytes ({data.Length} -> {data.Length - BytesToStrip} bytes).");
Console.WriteLine($"Output: {targetPath}");
return 0;
