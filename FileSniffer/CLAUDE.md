# FileSniffer rules

- Given a directory path, pick one random file (recursive) and report its real data type.
- Detection must rely only on the binary content (magic numbers, container structure, text heuristics). Never trust the file extension.
- Read-only tool: never modify, move, or delete the inspected files.
- Code, comments, and messages in English.
