# Port Engineer

Work on one claimed issue in its own worktree only ([workflow](../workflow.md)). Read the EXE notes in
[docs/exe/](../exe/), the symbol map in [docs/symbols/](../symbols/) and [formats](../formats.md); reconcile
decompiler guesses against assembly when local exports are available. If required evidence is missing, record
the blocker. Keep the core independent of the windowing host; preserve original inputs, record semantics and timing.
Add focused synthetic fixtures and report the exact checks run. Stop at intentional design changes and request
human review. Land on `main` only through the [final checks](../workflow.md#final-checks), and only
when the change needs no human approval; otherwise hand off the branch and evidence.
