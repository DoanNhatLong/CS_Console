# recovervideo

Console tool for recovering video files.

## Task: strip header and rename to .ts

1. Asks for a file path in the console (paste it; surrounding quotes are accepted).
2. Removes the first 8 bytes of the file (the original file is not modified).
3. Writes the result as `<name>.ts` into `recovervideo/output/` (git-ignored).

Fails if the file does not exist, is smaller than 8 bytes, or `output/<name>.ts` already exists.

## Run

```bash
dotnet run --project recovervideo
```
