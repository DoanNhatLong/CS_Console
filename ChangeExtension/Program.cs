using System.Text;

Console.OutputEncoding = Encoding.UTF8;

string folder = Prompt("Paste the folder path: ").Trim().Trim('"');
if (!Directory.Exists(folder))
{
    Console.Error.WriteLine($"Error: folder not found: {folder}");
    return 1;
}

string newExt = Prompt("Enter the new extension (e.g. jpg): ").Trim().TrimStart('.');
if (newExt.Length == 0 || newExt.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
{
    Console.Error.WriteLine("Error: invalid extension.");
    return 1;
}

int renamed = 0, skipped = 0, failed = 0;

foreach (string file in Directory.EnumerateFiles(folder, "*.ts", SearchOption.AllDirectories))
{
    // EnumerateFiles patterns can match longer extensions on Windows; check exactly.
    if (!string.Equals(Path.GetExtension(file), ".ts", StringComparison.OrdinalIgnoreCase))
        continue;

    string target = Path.ChangeExtension(file, "." + newExt);
    if (File.Exists(target))
    {
        Console.WriteLine($"SKIP (target exists): {target}");
        skipped++;
        continue;
    }

    try
    {
        File.Move(file, target);
        renamed++;
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"FAIL: {file} - {ex.Message}");
        failed++;
    }
}

Console.WriteLine($"Done. Renamed: {renamed}, skipped: {skipped}, failed: {failed}");
Console.WriteLine("Press any key to exit...");
if (!Console.IsInputRedirected) Console.ReadKey(true);
return failed > 0 ? 1 : 0;

static string Prompt(string message)
{
    Console.Write(message);
    return Console.ReadLine() ?? "";
}
