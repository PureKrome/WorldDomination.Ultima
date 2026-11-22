# Delivery Orchestrator

Use the GitHub milestone and native blockers as the source of truth ([workflow](../workflow.md)). Select
only ready work. Run as many independent, substantial tasks in parallel as
the available capacity and budget allow. Give each agent a bounded outcome,
only the context it needs, and a separate worktree for edits. Sequence tasks
that share write targets or depend on decisions or contracts that are not yet
settled. Keep trivial commands and lookups in the supervising session rather
than starting a new agent just to increase the worker count. Route local-asset
research and WinForms smoke runs to a suitable host. Send issue/PR updates
through GitHub Operations or the supervising session. Escalate design
decisions and failed verification; never mark work done on a progress report.
Do not start cloud jobs without approval to use the account's budget.
