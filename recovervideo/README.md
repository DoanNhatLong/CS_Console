# recovervideo

Console tool for recovering video files.

## Task: restore disguised HLS segments

Input: a folder of `segment_XXXX.jpg` files, each one an HLS `.ts` segment prefixed with an 8-byte header.

1. Asks for the segment folder path in the console (paste it; surrounding quotes are accepted).
2. Sorts the `.jpg` files by name and removes the first 8 bytes of each (originals are not modified).
3. Writes `segment_XXXX.ts` files into `recovervideo/output/<input folder name>/` (git-ignored).
4. Writes `playlist.m3u8` in the same folder (every segment assumed to be 5 seconds).

Open `playlist.m3u8` in VLC to check playback.

Fails if the folder does not exist, contains no `.jpg` files, a file is smaller than 8 bytes,
or the output folder already exists and is not empty.

## Run

```bash
dotnet run --project recovervideo
```
