# ChangeExtension

Renames the extension of every `.ts` file in a folder (including subfolders).

## Usage

```
dotnet run --project ChangeExtension
```

1. Paste the folder path when prompted.
2. Enter the new extension (with or without the leading dot).

Files whose target name already exists are skipped. A summary is printed at the end.

## Build the exe

```
dotnet publish ChangeExtension -c Release -o ChangeExtension
```

Produces `ChangeExtension/ChangeExtension.exe`; double-click it to run.
