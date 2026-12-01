# CLAUDE.md — migrationvideo

Task-specific rules for the `migrationvideo` tool. These apply whenever working inside this folder,
in addition to the repository-level `CLAUDE.md` (language, git, and general conventions still apply).

## Status

Work in progress — the tool's purpose and requirements are not defined yet. Do not implement
migration logic until the user describes the task.

## Contents

- `migrationvideo.csproj`, `Program.cs` — .NET 8 console project (currently a placeholder).
- `README.md` — tool documentation.
- `DG.mp4` — sample video used as input data for this task.

## Video files

- Video files placed directly in this folder (`*.mp4`, `*.mkv`, `*.mov`, ...) are working data and are
  git-ignored by `migrationvideo/.gitignore`. The ignore rules apply to this folder only, not to subfolders.
- Never modify, re-encode, move, or delete the existing video files unless the user explicitly asks.
  Write any generated output to a separate file/folder instead of overwriting the source video.
- When adding a new video extension that should be ignored, add it to `migrationvideo/.gitignore`.
