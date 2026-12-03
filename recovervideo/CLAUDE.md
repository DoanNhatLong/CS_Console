# recovervideo

- Multi-task console tool for recovering video files.
- Current task: prompt for a file path, strip the first 8 bytes, write the result as `.ts` into `recovervideo/output/`.
- The file path is entered interactively in the console (not via arguments).
- The original file is never modified. `output/` is git-ignored (see `.gitignore`).
