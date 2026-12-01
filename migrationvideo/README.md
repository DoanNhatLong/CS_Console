# migrationvideo

Splits a video into HLS segments (`.ts`, 5 seconds each by default) plus an `index.m3u8` playlist,
using `ffmpeg`.

## Requirements

- .NET 8 SDK
- `ffmpeg` on `PATH`

## Usage

```bash
dotnet run -- <input-video> [--out <dir>] [--segment <seconds>] [--copy]
```

| Option | Default | Description |
|--------|---------|-------------|
| `--out` | `output/<video-name>/` next to the input | Output directory; must be empty or not exist |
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
```
