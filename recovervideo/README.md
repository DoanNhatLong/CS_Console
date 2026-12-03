# recovervideo

Console tool for recovering video files.

## Task: strip header and rename to .ts

1. Asks for a file path in the console (paste it; surrounding quotes are accepted).
2. Removes the first 8 bytes of the file (in place).
3. Renames the file extension to `.ts`.

Fails if the file does not exist, is smaller than 8 bytes, or a `.ts` file with the target name already exists.

## Run

```bash
dotnet run --project recovervideo
```
