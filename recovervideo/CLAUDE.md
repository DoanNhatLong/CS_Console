# recovervideo

- Multi-task console tool for recovering video files (simulation of a future web player script).
- Current task: prompt for a folder of `segment_XXXX.jpg` files, strip the first 8 bytes of each,
  write them as `.ts` plus a `playlist.m3u8` (HLS, 5s per segment) into `recovervideo/output/<folder name>/`.
- Output stays as many small segments + playlist (HLS), not merged into one video.
- The path is entered interactively in the console (not via arguments).
- Original files are never modified. `output/` is git-ignored (see `.gitignore`).
