---
name: orchestrate
description: Run one epic (u1, u2, u3, u4 or launcher) as the main orchestrator chat: loop over the decision register and issues, dispatch workers, triage public issues, and ask the human only for blocked decisions.
---

Read and follow `docs/agents/epic-orchestrator.md`; repository rules are in `AGENTS.md`. The epic is the
argument given to this skill (`u1`, `u2`, `u3`, `u4` or `launcher`); if none was given, ask which one.
Start by reading that epic's card in `docs/decisions/epics.md` and its game file, `docs/ultimaN/decisions.md` (the launcher's is `docs/decisions/launcher.md`).
