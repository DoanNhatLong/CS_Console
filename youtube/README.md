# youtube

Downloads a YouTube playlist (or a single video) as MP4 files, up to 1080p, plus English subtitles (`.srt`)
when the uploader provides them.

## Requirements

`yt-dlp` and `ffmpeg` on PATH (`winget install yt-dlp.yt-dlp Gyan.FFmpeg`).

## Run

```bash
dotnet run --project youtube                              # prompts for the link
dotnet run --project youtube -- <link> [output-folder]
```

The default output folder is `D:\0 Tutorial\Database`. Downloaded video ids are recorded in
`downloaded.txt` there; delete a line to download that video again.
