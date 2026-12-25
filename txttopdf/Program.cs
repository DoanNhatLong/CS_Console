using System.Text;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

QuestPDF.Settings.License = LicenseType.Community;
QuestPDF.Settings.EnableDebugging = false;

string baseDir = Directory.GetCurrentDirectory();
string inputDir = Path.Combine(baseDir, "input");
string outputDir = Path.Combine(baseDir, "output");

if (args.Length >= 1) inputDir = Path.GetFullPath(args[0]);
if (args.Length >= 2) outputDir = Path.GetFullPath(args[1]);

if (!Directory.Exists(inputDir))
{
    Console.Error.WriteLine($"Input folder not found: {inputDir}");
    return 1;
}
Directory.CreateDirectory(outputDir);

var files = Directory.GetFiles(inputDir, "*.txt").OrderBy(f => f).ToArray();
if (files.Length == 0)
{
    Console.Error.WriteLine($"No .txt files in: {inputDir}");
    return 1;
}

string[] fontCandidates = { "Arial", "Segoe UI", "Tahoma", "DejaVu Sans", "Liberation Sans" };
string font = string.Join(", ", fontCandidates);

int ok = 0, failed = 0;
foreach (var file in files)
{
    string pdfPath = Path.Combine(outputDir, Path.GetFileNameWithoutExtension(file) + ".pdf");
    try
    {
        string text = ReadText(file);
        text = text.Replace("\r\n", "\n").Replace('\r', '\n').Replace("\t", "    ");

        Document.Create(doc =>
        {
            doc.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.DefaultTextStyle(t => t.FontFamily(fontCandidates).FontSize(11).LineHeight(1.3f));
                page.Content().Column(col =>
                {
                    foreach (var line in text.Split('\n'))
                        col.Item().Text(line.Length == 0 ? " " : line);
                });
                page.Footer().AlignCenter().Text(t =>
                {
                    t.DefaultTextStyle(s => s.FontSize(9).FontColor(Colors.Grey.Darken1));
                    t.CurrentPageNumber();
                    t.Span(" / ");
                    t.TotalPages();
                });
            });
        }).GeneratePdf(pdfPath);

        Console.WriteLine($"OK   {Path.GetFileName(file)} -> {pdfPath}");
        ok++;
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"FAIL {Path.GetFileName(file)}: {ex.Message}");
        failed++;
    }
}

Console.WriteLine($"Done. Converted: {ok}, failed: {failed}, font: {font}");
return failed == 0 ? 0 : 2;

static string ReadText(string path)
{
    byte[] bytes = File.ReadAllBytes(path);
    if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE) return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
    if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF) return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
    if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF) return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
    try { return new UTF8Encoding(false, true).GetString(bytes); }
    catch (DecoderFallbackException)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        return Encoding.GetEncoding(1258).GetString(bytes); // Vietnamese Windows code page
    }
}
