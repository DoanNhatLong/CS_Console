# txttopdf

Converts `.txt` files to PDF with full Vietnamese (Unicode) support.

## Usage
1. Put `.txt` files into `txttopdf/input/`.
2. Run: `dotnet run --project txttopdf` (from repo root; input/output folders are resolved from the current directory).
   Or: `dotnet run --project txttopdf -- <inputDir> <outputDir>`
3. PDFs appear in `txttopdf/output/` with the same base name.

Encoding is auto-detected (UTF-8, UTF-8 BOM, UTF-16, fallback Windows-1258).
