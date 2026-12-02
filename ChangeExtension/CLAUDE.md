# CLAUDE.md — ChangeExtension

Task-specific rules for this tool (in addition to the repository-level `CLAUDE.md`).

- Interactive console tool: prompts for a folder path, then for the new extension.
- Scans the folder recursively and renames every `*.ts` file to the given extension.
- Never overwrites an existing file; it is skipped and counted in the summary.
