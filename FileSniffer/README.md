# FileSniffer

Picks one random file under a directory (recursively) and identifies what its data really is by
analysing the binary content (magic numbers, container structure, text heuristics, entropy).
The file extension is ignored.

## Usage

```
dotnet run --project FileSniffer
```

The tool prompts `Enter directory path:` — paste the path there. Passing the path as a
command-line argument still works and skips the prompt.

Output: picked file, size, declared extension, first header bytes, entropy, detected type and category.

## Detection

- Magic-number signatures (images, documents, archives, executables, audio/video, fonts, databases)
- ZIP container inspection (docx/xlsx/pptx, ODF/EPUB, APK, JAR)
- RIFF and ISO-media (`ftyp`) sub-types
- Text detection (BOM/UTF-8 validity), then JSON, XML, HTML, SVG, SQL, CSV-like, plain text
- Otherwise reported as unknown binary (with an entropy hint)
