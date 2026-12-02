using System.IO.Compression;
using System.Text;

// FileSniffer: picks a random file under a directory and identifies its real
// content type from the binary data only (file extension is ignored).

static class Program
{
    const int HeaderSize = 64 * 1024;

    record Signature(string Name, string Kind, int Offset, byte[] Magic);

    static byte[] B(params int[] v) => v.Select(x => (byte)x).ToArray();
    static byte[] A(string s) => Encoding.Latin1.GetBytes(s);

    static readonly Signature[] Signatures =
    {
        new("JPEG image", "Image", 0, B(0xFF, 0xD8, 0xFF)),
        new("PNG image", "Image", 0, B(0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A)),
        new("GIF image", "Image", 0, A("GIF8")),
        new("BMP image", "Image", 0, A("BM")),
        new("TIFF image (LE)", "Image", 0, B(0x49, 0x49, 0x2A, 0x00)),
        new("TIFF image (BE)", "Image", 0, B(0x4D, 0x4D, 0x00, 0x2A)),
        new("ICO icon", "Image", 0, B(0x00, 0x00, 0x01, 0x00)),
        new("Photoshop PSD", "Image", 0, A("8BPS")),
        new("PDF document", "Document", 0, A("%PDF-")),
        new("OLE2 compound file (legacy doc/xls/ppt/msi)", "Document", 0, B(0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1)),
        new("RTF document", "Document", 0, A("{\\rtf")),
        new("PostScript", "Document", 0, A("%!PS")),
        new("RAR archive", "Archive", 0, A("Rar!")),
        new("7-Zip archive", "Archive", 0, B(0x37, 0x7A, 0xBC, 0xAF, 0x27, 0x1C)),
        new("GZIP compressed data", "Archive", 0, B(0x1F, 0x8B)),
        new("BZip2 compressed data", "Archive", 0, A("BZh")),
        new("XZ compressed data", "Archive", 0, B(0xFD, 0x37, 0x7A, 0x58, 0x5A, 0x00)),
        new("Zstandard compressed data", "Archive", 0, B(0x28, 0xB5, 0x2F, 0xFD)),
        new("TAR archive", "Archive", 257, A("ustar")),
        new("Windows/DOS executable (PE/MZ)", "Executable", 0, A("MZ")),
        new("ELF executable", "Executable", 0, B(0x7F, 0x45, 0x4C, 0x46)),
        new("Mach-O executable", "Executable", 0, B(0xCF, 0xFA, 0xED, 0xFE)),
        new("Java class file", "Executable", 0, B(0xCA, 0xFE, 0xBA, 0xBE)),
        new("WebAssembly module", "Executable", 0, B(0x00, 0x61, 0x73, 0x6D)),
        new("SQLite database", "Database", 0, A("SQLite format 3\0")),
        new("MP3 audio (ID3 tag)", "Audio", 0, A("ID3")),
        new("FLAC audio", "Audio", 0, A("fLaC")),
        new("OGG container", "Audio/Video", 0, A("OggS")),
        new("MIDI audio", "Audio", 0, A("MThd")),
        new("Matroska/WebM video", "Video", 0, B(0x1A, 0x45, 0xDF, 0xA3)),
        new("FLV video", "Video", 0, B(0x46, 0x4C, 0x56, 0x01)),
        new("MPEG transport stream (.ts)", "Video", 0, B(0x47)),
        new("TrueType font", "Font", 0, B(0x00, 0x01, 0x00, 0x00)),
        new("OpenType font", "Font", 0, A("OTTO")),
        new("WOFF font", "Font", 0, A("wOFF")),
        new("WOFF2 font", "Font", 0, A("wOF2")),
        new("Windows shortcut (.lnk)", "Other", 0, B(0x4C, 0x00, 0x00, 0x00, 0x01, 0x14, 0x02, 0x00)),
    };

    static int Main(string[] args)
    {
        string? input = args.Length >= 1 ? args[0] : null;
        if (string.IsNullOrWhiteSpace(input))
        {
            Console.Write("Enter directory path: ");
            input = Console.ReadLine();
        }

        string dir = (input ?? "").Trim().Trim('"');
        if (dir.Length == 0)
        {
            Console.Error.WriteLine("Error: no directory path provided.");
            return 1;
        }
        if (!Directory.Exists(dir))
        {
            Console.Error.WriteLine($"Error: directory not found: {dir}");
            return 1;
        }

        var files = new List<string>();
        try
        {
            files.AddRange(Directory.EnumerateFiles(dir, "*", new EnumerationOptions
            {
                RecurseSubdirectories = true,
                IgnoreInaccessible = true
            }));
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error: cannot scan directory: {ex.Message}");
            return 1;
        }

        if (files.Count == 0)
        {
            Console.Error.WriteLine("Error: no files found in the directory.");
            return 1;
        }

        string path = files[Random.Shared.Next(files.Count)];
        Console.WriteLine($"Directory   : {dir}");
        Console.WriteLine($"Files found : {files.Count}");
        Console.WriteLine($"Picked file : {path}");

        try
        {
            Analyze(path);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error: cannot read file: {ex.Message}");
            return 1;
        }
        return 0;
    }

    static void Analyze(string path)
    {
        var info = new FileInfo(path);
        string declaredExt = info.Extension;
        Console.WriteLine($"Size        : {info.Length:N0} bytes");
        Console.WriteLine($"Declared ext: {(declaredExt.Length == 0 ? "(none)" : declaredExt)} (ignored for detection)");

        if (info.Length == 0)
        {
            Console.WriteLine("Detected    : Empty file (0 bytes) - no data");
            return;
        }

        byte[] head;
        using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        {
            head = new byte[(int)Math.Min(HeaderSize, fs.Length)];
            int read = 0;
            while (read < head.Length)
            {
                int n = fs.Read(head, read, head.Length - read);
                if (n <= 0) break;
                read += n;
            }
            if (read < head.Length) Array.Resize(ref head, read);
        }

        Console.WriteLine($"Header (hex): {string.Join(" ", head.Take(16).Select(b => b.ToString("X2")))}");
        Console.WriteLine($"Entropy     : {Entropy(head):F2} bits/byte (max 8.00)");

        (string name, string kind, string? detail) = Identify(path, head, info.Length);
        Console.WriteLine($"Detected    : {name}");
        Console.WriteLine($"Category    : {kind}");
        if (detail != null) Console.WriteLine($"Details     : {detail}");
    }

    static (string, string, string?) Identify(string path, byte[] h, long length)
    {
        // ISO base media (MP4/MOV/HEIC/M4A...): "ftyp" at offset 4
        if (Match(h, 4, A("ftyp")) && h.Length >= 12)
        {
            string brand = Encoding.Latin1.GetString(h, 8, 4);
            string kind = brand switch
            {
                "heic" or "heix" or "mif1" or "avif" => "Image",
                "M4A " or "M4B " => "Audio",
                _ => "Video"
            };
            return ($"ISO media container (brand '{brand}')", kind, "MP4/MOV/3GP/HEIC family");
        }

        // RIFF containers
        if (Match(h, 0, A("RIFF")) && h.Length >= 12)
        {
            string form = Encoding.Latin1.GetString(h, 8, 4);
            return form switch
            {
                "WEBP" => ("WebP image", "Image", null),
                "WAVE" => ("WAV audio", "Audio", null),
                "AVI " => ("AVI video", "Video", null),
                _ => ($"RIFF container ('{form}')", "Other", null)
            };
        }

        // ZIP and ZIP-based formats
        if (Match(h, 0, B(0x50, 0x4B, 0x03, 0x04)) || Match(h, 0, B(0x50, 0x4B, 0x05, 0x06)))
            return IdentifyZip(path);

        // MP3 without ID3 (frame sync)
        if (h.Length >= 2 && h[0] == 0xFF && (h[1] & 0xE0) == 0xE0 && (h[1] & 0x06) != 0)
            return ("MP3 audio (raw MPEG frames)", "Audio", null);

        foreach (var s in Signatures)
        {
            if (!Match(h, s.Offset, s.Magic)) continue;
            // Single-byte MPEG-TS sync is weak: require repeating sync every 188 bytes.
            if (s.Name.StartsWith("MPEG transport") && !(h.Length > 376 && h[188] == 0x47 && h[376] == 0x47))
                continue;
            return (s.Name, s.Kind, null);
        }

        return IdentifyText(h, length);
    }

    static (string, string, string?) IdentifyZip(string path)
    {
        try
        {
            using var zip = ZipFile.OpenRead(path);
            var names = zip.Entries.Select(e => e.FullName).ToList();
            bool Has(string p) => names.Any(n => n.Equals(p, StringComparison.OrdinalIgnoreCase));
            bool Pre(string p) => names.Any(n => n.StartsWith(p, StringComparison.OrdinalIgnoreCase));

            string detail = $"{names.Count} entries in archive";
            if (Has("[Content_Types].xml"))
            {
                if (Pre("word/")) return ("Microsoft Word document (OOXML)", "Document", detail);
                if (Pre("xl/")) return ("Microsoft Excel workbook (OOXML)", "Spreadsheet", detail);
                if (Pre("ppt/")) return ("Microsoft PowerPoint presentation (OOXML)", "Presentation", detail);
                return ("Office Open XML package", "Document", detail);
            }
            if (Has("mimetype"))
            {
                var e = zip.GetEntry("mimetype")!;
                using var r = new StreamReader(e.Open(), Encoding.ASCII);
                string mime = r.ReadToEnd().Trim();
                return ($"OpenDocument/EPUB package ({mime})", "Document", detail);
            }
            if (Has("AndroidManifest.xml")) return ("Android APK package", "Executable", detail);
            if (Has("META-INF/MANIFEST.MF")) return ("Java JAR archive", "Executable", detail);
            return ("ZIP archive", "Archive", detail + ": " + string.Join(", ", names.Take(5)));
        }
        catch
        {
            return ("ZIP archive (header only; directory unreadable)", "Archive", null);
        }
    }

    static (string, string, string?) IdentifyText(byte[] h, long length)
    {
        string? bom = null;
        Encoding enc = Encoding.UTF8;
        int skip = 0;
        if (h.Length >= 3 && h[0] == 0xEF && h[1] == 0xBB && h[2] == 0xBF) { bom = "UTF-8 BOM"; skip = 3; }
        else if (h.Length >= 2 && h[0] == 0xFF && h[1] == 0xFE) { bom = "UTF-16 LE BOM"; enc = Encoding.Unicode; skip = 2; }
        else if (h.Length >= 2 && h[0] == 0xFE && h[1] == 0xFF) { bom = "UTF-16 BE BOM"; enc = Encoding.BigEndianUnicode; skip = 2; }

        if (bom == null)
        {
            int ctrl = h.Count(b => b < 0x09 || (b > 0x0D && b < 0x20) || b == 0x7F);
            if (h.Contains((byte)0) || ctrl > h.Length / 50)
                return Entropy(h) > 7.5
                    ? ("Unknown binary data (high entropy: compressed or encrypted)", "Binary", null)
                    : ("Unknown binary data (no known signature)", "Binary", null);

            try { new UTF8Encoding(false, true).GetString(h, 0, h.Length - TrailingPartial(h)); }
            catch { return ("Unknown binary data (no known signature)", "Binary", null); }
        }

        string text = enc.GetString(h, skip, h.Length - skip);
        string t = text.TrimStart();
        string encName = bom ?? "UTF-8/ASCII";
        string suffix = h.Length < length ? " (sampled first 64 KB)" : "";

        if (t.StartsWith("<svg", StringComparison.OrdinalIgnoreCase) ||
            (t.StartsWith("<?xml", StringComparison.OrdinalIgnoreCase) && t.Contains("<svg", StringComparison.OrdinalIgnoreCase)))
            return ("SVG image (XML)", "Image", encName + suffix);
        if (t.StartsWith("<?xml", StringComparison.OrdinalIgnoreCase))
            return ("XML document", "Text", encName + suffix);
        if (t.StartsWith("<!doctype html", StringComparison.OrdinalIgnoreCase) || t.StartsWith("<html", StringComparison.OrdinalIgnoreCase))
            return ("HTML document", "Text", encName + suffix);
        if (t.StartsWith("#!"))
            return ("Script (shebang)", "Text", t.Split('\n')[0].Trim());
        if (t.StartsWith("-----BEGIN "))
            return ("PEM-encoded key/certificate", "Text", t.Split('\n')[0].Trim());
        if (t.StartsWith("#EXTM3U"))
            return ("M3U/HLS playlist", "Text", encName + suffix);
        if ((t.StartsWith("{") || t.StartsWith("[")) && LooksLikeJson(text, h.Length >= length))
            return ("JSON data", "Text", encName + suffix);

        string upper = (t.Length > 4000 ? t[..4000] : t).ToUpperInvariant();
        if (upper.Contains("INSERT INTO") || upper.Contains("CREATE TABLE"))
            return ("SQL script", "Text", encName + suffix);

        var lines = text.Split('\n').Where(l => l.Trim().Length > 0).Take(20).ToList();
        if (lines.Count >= 2)
        {
            foreach (char d in new[] { ',', ';', '\t', '|' })
            {
                int c = lines[0].Count(x => x == d);
                if (c > 0 && lines.All(l => l.Count(x => x == d) == c))
                    return ($"Delimited text (CSV-like, delimiter '{(d == '\t' ? "\\t" : d.ToString())}')", "Text", $"{c + 1} columns; {encName}{suffix}");
            }
        }

        return ("Plain text", "Text", encName + suffix);
    }

    static bool LooksLikeJson(string text, bool complete)
    {
        if (!complete) return true;
        try { System.Text.Json.JsonDocument.Parse(text); return true; }
        catch { return false; }
    }

    // Number of trailing bytes that may be an incomplete UTF-8 sequence.
    static int TrailingPartial(byte[] h)
    {
        for (int i = 1; i <= 3 && i <= h.Length; i++)
        {
            byte b = h[^i];
            if ((b & 0xC0) == 0x80) continue;
            return b >= 0xC0 ? i : 0;
        }
        return 0;
    }

    static bool Match(byte[] data, int offset, byte[] magic)
    {
        if (data.Length < offset + magic.Length) return false;
        for (int i = 0; i < magic.Length; i++)
            if (data[offset + i] != magic[i]) return false;
        return true;
    }

    static double Entropy(byte[] data)
    {
        if (data.Length == 0) return 0;
        var counts = new int[256];
        foreach (var b in data) counts[b]++;
        double e = 0;
        foreach (var c in counts)
        {
            if (c == 0) continue;
            double p = (double)c / data.Length;
            e -= p * Math.Log2(p);
        }
        return e;
    }
}
