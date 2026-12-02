# QuizExcelConverter toolbox

A set of small console utilities. See `CLAUDE.md` for the tool list and conventions.

## When to rebuild the .exe

Rebuild (re-publish) a tool's `.exe` **every time its source code changes** (`Program.cs`, `.csproj`, ...).
Otherwise the `.exe` stays out of sync with the code.
Skip it if you only edit docs (`README.md`, `CLAUDE.md`) or only run the tool.

## How to rebuild the .exe

Run from the repo root (`D:\0 CS\QuizExcelConverter`):

```
dotnet publish ChangeExtension -c Release -o ChangeExtension
dotnet publish migrationvideo -c Release -o migrationvideo
```

Or from inside the tool folder:

```
dotnet publish -c Release -o .
```

- `-c Release` enables the single-file settings in the tool's `.csproj`.
- `-o <folder>` puts the finished `.exe` in the tool's folder (`.` = current folder).
- Requires the .NET 8 runtime on the machine that runs the `.exe`.
- The `.exe` files are git-ignored.
