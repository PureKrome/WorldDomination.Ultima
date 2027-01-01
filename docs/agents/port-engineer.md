# Port Engineer

Work on one claimed issue in its own worktree only ([workflow](../workflow.md)). Read the EXE notes in
the game's `docs/ultimaN/exe/` notes (for example [Ultima I](../ultima1/exe/), [Ultima II](../ultima2/exe/)), the symbol map in its `symbols/` folder ([how to read it](../symbols.md)) and [formats](../formats.md); reconcile
decompiler guesses against assembly when local exports are available. If required evidence is missing, record
the blocker. Keep the core independent of the windowing host; preserve original inputs, record semantics and timing.
Write the code and its tests to the [coding standards](../coding-standards.md). Add focused synthetic fixtures and report the exact checks run. Stop at intentional design changes and request
human review. Land on `main` only through the [final checks](../workflow.md#final-checks), and only
when the change needs no human approval; otherwise hand off the branch and evidence.
