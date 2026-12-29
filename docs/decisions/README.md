# How to write a decision

Keep accepted decisions in version control, so they land in the same
commit as the code they affect. Use [GitHub Issues](https://github.com/PureKrome/WorldDomination.Ultima/issues)
for discussion, ownership, dependencies and acceptance checks. Update the register
when an issue changes a decision; split out longer records only when needed.

## Where a decision goes

- Rules that apply to every epic, and the issue workflow: [epics.md](epics.md).
- The shared launcher app, options overlay and character editing: [launcher.md](launcher.md).
- A game's own decisions: `decisions.md` in its folder ([Ultima I](../ultima1/decisions.md), [Ultima II](../ultima2/decisions.md), [Ultima III](../ultima3/decisions.md), [Ultima IV](../ultima4/decisions.md)).

## ID scheme

- Existing `U1-xx` and `U2-xx` IDs are kept unchanged, because code, issues and commits cite them.
- New launcher decisions use `L-xx`.
- Later games use `U3-xx`, `U4-xx`, and so on.
- Do not renumber a decision. A replaced decision keeps its row and its status changes to Superseded.

## Status

- **Open**: not decided yet. Work that depends on it waits.
- **Blocked (human)**: needs an owner answer. Write a blocked-decision packet (below).
- **Accepted**: in force. A qualifier such as "for M2" or the owner's date may follow.
- **Superseded**: replaced by the ID named in the row.
- **Deferred**: agreed for later. No work until it is reopened.

## Row format

Each register table has the columns ID, Status, Decision and Why / follow-up.

## Blocked-decision packet

A decision that needs the owner gets a row with status Blocked (human), and its packet
goes under the table:

```markdown
### <ID>: <short title>

**Problem.** What is undecided, what depends on it, and the evidence (file, address, issue).
**Options.** Two to four example answers, each with its consequence.
**Recommended.** The answer we propose, and why.
**Screenshots.** Only for UI/UX: annotated side-by-side screenshots of the options.
**Answer.** Blank until the owner answers. Then record the answer in the row and set the status.
```

The issue-side form of the same packet is the `## Questions needing a decision` section
in [workflow](../workflow.md#claiming-work). Use that form on an issue and do not copy it here.
