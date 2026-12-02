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

## Disguise detection

The header claim is validated against the real structure instead of being trusted:

- JPEG/PNG/GIF: marker/chunk structure is walked (e.g. APP0 must carry `JFIF`, JPEG must end with `FF D9`).
- MPEG-TS is detected by sync-byte lock (`0x47` every 188/192/204 bytes) at any offset up to 1024, so a fake
  prefix is found. PAT/PMT/SDT are parsed to list the streams (H.264, AAC...) and the generator service.
- Known signatures hidden at non-zero offsets are reported as embedded payloads.
- Final line is a `VERDICT`: genuine, disguised, suspicious, or corrupt.

## Detection

- Magic-number signatures (images, documents, archives, executables, audio/video, fonts, databases)
- ZIP container inspection (docx/xlsx/pptx, ODF/EPUB, APK, JAR)
- RIFF and ISO-media (`ftyp`) sub-types
- Text detection (BOM/UTF-8 validity), then JSON, XML, HTML, SVG, SQL, CSV-like, plain text
- Otherwise reported as unknown binary (with an entropy hint)
