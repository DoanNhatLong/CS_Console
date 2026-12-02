# CLAUDE.md — ChangeExtension

Task-specific rules for this tool (in addition to the repository-level `CLAUDE.md`).

- Interactive console tool: prompts for a folder path, then for the new extension.
- Scans the folder recursively and renames every `*.ts` file to the given extension.
- Never overwrites an existing file; it is skipped and counted in the summary.
- Build the exe: `dotnet publish -c Release -o .` from this folder (single-file, framework-dependent, git-ignored).
  Re-publish after changing `Program.cs` so the exe stays in sync.
