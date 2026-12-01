# CLAUDE.md — migrationvideo

Task-specific rules for the `migrationvideo` tool. These apply whenever working inside this folder,
in addition to the repository-level `CLAUDE.md` (language, git, and general conventions still apply).

## Status

Step 1 done: split a video into HLS segments (`.ts`, 5s each) + `index.m3u8` playlist, and extract a
JPEG thumbnail (real decoded frame, first frame of each segment) into an `images/` subfolder.
Further migration steps will be defined by the user — do not add them ahead of time.

Note: thumbnail extraction decodes an actual video frame into a real JPEG file via `ffmpeg`
(`-frames:v 1`); it is not file-extension masquerading, and this tool must never be changed to rename
a `.ts` (or other non-image) file to `.jpg`/another image extension without re-encoding its content —
that is a detection-evasion technique and out of scope here.

## How it works

- `Program.cs` is a thin wrapper around `ffmpeg` (must be on `PATH`; invoked via `ProcessStartInfo.ArgumentList`).
- Default mode re-encodes (libx264 + AAC) with `-force_key_frames expr:gte(t,n_forced*N)` so segments are
  exactly N seconds. `--copy` mode skips re-encoding, but segment boundaries then follow source keyframes.
- After splitting, each `.ts` segment is decoded into a real JPEG thumbnail (`ConvertTsToJpg`, `-frames:v 1`)
  written to `output/<video-name>/images/`.
- Output goes to `output/<video-name>/` (git-ignored).
- Two modes:
  - **No arguments (double-click the exe):** first deletes the whole `output/` folder next to the exe
    (`ResetOutputRoot`) so a previous run's files never mix with the new one, then processes every video
    in the exe's folder (`AppContext.BaseDirectory`), then waits for a key at the end. Keep only one video
    next to the exe at a time, since its whole `output/` gets wiped on every run.
  - **With arguments:** `dotnet run -- DG.mp4 [--out ..] [--segment ..] [--copy]` for a single video.
    This mode does NOT auto-reset; it still refuses to write into a non-empty `--out` directory.
- Build the exe: `dotnet publish -c Release -o .` — Release config in the csproj produces a single-file,
  framework-dependent `migrationvideo.exe` (win-x64) in this folder. The exe is git-ignored.
- After changing `Program.cs`, re-publish so the exe stays in sync.

## Contents

- `migrationvideo.csproj`, `Program.cs` — .NET 8 console project (HLS splitter + JPEG thumbnail extractor).
- `output/` — generated HLS output + thumbnails, git-ignored, wiped on every double-click run.
- `README.md` — tool documentation.
- `DG.mp4` — sample video used as input data for this task.

## Video files

- Video files placed directly in this folder (`*.mp4`, `*.mkv`, `*.mov`, ...) are working data and are
  git-ignored by `migrationvideo/.gitignore`. The ignore rules apply to this folder only, not to subfolders.
- Never modify, re-encode, move, or delete the existing video files unless the user explicitly asks.
  Write any generated output to a separate file/folder instead of overwriting the source video.
- When adding a new video extension that should be ignored, add it to `migrationvideo/.gitignore`.
