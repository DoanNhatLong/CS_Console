# CLAUDE.md

This repository is a toolbox of **small, single-purpose console utilities** ("plugin-style" tools).
Each tool does one job: read some input (Excel, JSON, CSV, text...), transform it, and write output
(SQL scripts, JSON, files...) that another system consumes — often a WordPress site.

## Languages

- **C# (.NET 8) is the default** for new tools.
- **Python 3** is acceptable when it is clearly simpler (quick scripting, a library only available in Python).
- All code, comments, log/error messages, and docs must be in **English**.

## Current tools

| Tool | Location | Purpose |
|------|----------|---------|
| QuizExcelConverter | repo root (`Program.cs`, `QuizExcelConverter.csproj`) | Reads a quiz Excel file and generates INSERT scripts for the WordPress "Quiz Maker" plugin tables (`snnj_aysquiz_questions`, `snnj_aysquiz_answers`, `snnj_aysquiz_quizes`), grouping questions into packs of 20. Uses `quiz_options.json` as the quiz `options` column. |
| migrationvideo | `migrationvideo/` | Video migration tool (work in progress). Currently splits a video into 5s HLS `.ts` segments + `.m3u8` playlist, and extracts a JPEG thumbnail per segment, via `ffmpeg`. |

### QuizExcelConverter notes
- Excel layout (no header row): `A` index, `B` question, `C–F` answers A–D, `G` explanation, `H` correct letter, `I` category id.
- Run parameters (input path, title prefix, starting question id, author id, category id, pack title) are
  currently hard-coded at the top of `Main` — update them before each run.
- Starting question id must not collide with ids already in the target database.
- Output `questions.sql`, `answers.sql`, `quizes.sql` are written to the current working directory.

## Layout for new tools

When adding a new tool, put it in its own folder instead of the repo root:

```
<ToolName>/
  <ToolName>.csproj     # or main.py + requirements.txt for Python tools
  Program.cs
  README.md             # what it does, input format, how to run
  CLAUDE.md             # task-specific rules for this tool (read it before working in the folder)
  .gitignore            # optional, for tool-specific data files
```

Each tool folder has its own `CLAUDE.md` with the rules for that task. When working inside a tool
folder, follow that file in addition to this one.

(The existing QuizExcelConverter lives at the root for historical reasons; move it into its own folder
only when asked.) Because the root `QuizExcelConverter.csproj` globs every `*.cs` below it, each new
C# tool folder must be added to its `<Compile Remove="..." />` / `<None Remove="..." />` list.

## Conventions

- Keep each tool self-contained: no shared library unless several tools really need the same code.
- Prefer **command-line arguments or a small config file** (JSON) over hard-coded paths/ids.
- Validate inputs up front (file exists, required columns present) and print clear error messages.
- Print a short summary at the end (counts, output file paths).
- Read/write files as UTF-8. For Excel use `ExcelDataReader` (+ `Encoding.RegisterProvider(CodePagesEncodingProvider.Instance)`).
- When generating SQL, always escape string values; never build SQL from unescaped input.
- Generated output files (`*.sql`, exports) are artifacts — don't edit them by hand; regenerate instead.

## Git

- The user always commits manually. Never run `git commit`, `git push`, or other history-changing commands.
- Read-only git commands (`git status`, `git diff`, `git log`) are fine.
- Do not ask whether to commit, and do not offer to commit at the end of a task.

## Commands

```bash
# C# tool
dotnet build
dotnet run --project <ToolName>          # QuizExcelConverter: run `dotnet run` from repo root

# Python tool
python <ToolName>/main.py [args]
```
