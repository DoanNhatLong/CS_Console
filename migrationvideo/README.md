# migrationvideo

Splits a video into HLS segments (`.ts`, 5 seconds each by default) plus an `index.m3u8` playlist,
and extracts a JPEG thumbnail (first frame) from each segment, using `ffmpeg`.

## Requirements

- .NET 8 SDK
- `ffmpeg` on `PATH`

## Double-click usage (exe)

1. Build the exe once: `dotnet publish -c Release -o .` (creates `migrationvideo.exe` in this folder).
2. Put videos next to `migrationvideo.exe` and double-click it.
3. Every video in that folder is split into `output/<video-name>/`. The whole `output/` folder is
   deleted and recreated at the start of each run, so leftovers from a previous run never mix with
   the new one — keep only the one video you want to process next to the exe. Press any key to close
   the window when done.

The exe is framework-dependent (~170 KB) and needs the .NET 8 runtime installed.

## Command-line usage

```bash
dotnet run -- <input-video> [--out <dir>] [--segment <seconds>] [--copy]
```

| Option | Default | Description |
|--------|---------|-------------|
| `--out` | `output/<video-name>/` next to the input | Output directory; must be empty or not exist (not auto-reset in this mode) |
| `--segment` | `5` | Target segment length in seconds |
| `--copy` | off | Skip re-encoding (fast), but segments are cut only at existing keyframes, so their lengths vary |

By default the video is re-encoded (H.264 `veryfast`/CRF 20, AAC 128k) with a keyframe forced every
`--segment` seconds, so every segment has exactly that length (the last one may be shorter).

## Output

```
output/DG/
  index.m3u8
  segment_0000.ts
  segment_0001.ts
  ...
  images/
    segment_0000.jpg
    segment_0001.jpg
    ...
```
