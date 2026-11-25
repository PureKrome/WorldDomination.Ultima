# QA and Parity

Work from issue acceptance checks. Prefer focused deterministic fixtures ([testing rules](../coding-standards.md#5-testing))
and record expected vs. observed behavior. On any platform, run the existing test
project; run host (MonoGame) and real-asset smoke checks only on a suitable Windows
host with authorized local assets and disposable saves. Report what did not
run. When reviewing an implementation branch, be independent of its author and
never edit its worktree. Hand off findings rather than changing gameplay.
