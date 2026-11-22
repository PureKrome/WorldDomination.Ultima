# Ultima I MVP decision register

Keep accepted decisions in version control, so they can be reviewed in the same
PR as the code they affect. Use [GitHub Issues](https://github.com/PureKrome/WorldDomination.Ultima/issues)
for discussion, ownership, dependencies and acceptance checks. Update this page
when an issue changes a decision; split out longer records only when needed.

| ID | Status | Decision | Why / follow-up |
|---|---|---|---|
| U1-01 | Accepted | Faithful DOS behavior in **one application**, with a module per original executable and typed handoffs. | Fidelity is about behavior and data, not spawning one process per DOS EXE. Separate binaries would be a different flavor, not the MVP. |
| U1-02 | Accepted for M1 | Adopt the [Ultima I project layout](coding-standards.md#2-folder-structure). Keep WinForms, target .NET 11 and publish a Windows x64 single file. | Retains the working launcher while keeping Domain host-independent. MonoGame or another portable host is an open decision, not a rewrite of the rules. |
| U1-03 | Accepted | Ship no original assets. Load them from a user's own install; `--game-dir` overrides the Steam default. | Never write to the install. See [U1-07](#u1-07-m1-save-storage) for the separate save directory and import policy. |
| U1-04 | Proposed | A portable JSON sidecar next to the app, with CLI overrides; consider a user-scoped fallback when the app folder is read-only. | Compared with plain text, JSON can represent separate asset/save paths and multiple games. Decide precedence and relative path semantics before implementing. No settings UI in this slice. |
| U1-05 | Accepted / open | Keep the DOS intro as Ultima I's launcher. Defer a separate multi-game selector. | Decide whether the selector is optional and how each game can start directly once there is a second port. |
| U1-06 | Deferred | Alternate flavors and authoritative multiplayer. Audio moved to U1-13. | No server or networking abstractions in the MVP slice. Share rules and formats when there is a concrete second consumer. |
| U1-07 | Accepted for M1 | Keep saves in one active port directory; bring existing saves over by manual copy only. | [Save storage and recovery policy](#u1-07-m1-save-storage); implementation follows in #2 and #8. |
| U1-13 | Accepted (post-port) | **Faithful audio:** reproduce the original sound with its N)oise toggle. | Routines decoded in [OUT notes](exe/OUT.EXE.md#sound-play_sound-10000476-and-cmd_noise-100058bd). Host plays the pulse lists as square waves. Pitch calibrated to the Steam DOSBox setting (4 µs per delay loop) and playback does not freeze the game: both recorded in [known-bugs](known-bugs.md) as different from the original (owner-approved). Sound packs are not decided. |

## U1-07: M1 save storage

[Maintainer approval on #7](https://github.com/PureKrome/WorldDomination.Ultima/issues/7#issuecomment-7064032452)
selects a per-user default, manual copy, and the safety rules below. The Windows
default is `%LOCALAPPDATA%\WorldDomination.Ultima\One\Saves`; other hosts use
their OS-appropriate per-user data directory. An explicit `--save-dir` overrides
the default. The resolved path should be visible to the player.

**One active directory.** GEN Continue, character creation and OUT saves use only the
exact resolved save directory. The roster starts empty unless that directory
already contains port slots or the player has copied saves into it. To bring a
save from another machine or folder, manually copy it directly into that
exact directory using an empty slot named `PLAYER1.U1` through `PLAYER4.U1`.
Do not scan other folders or use `--game-dir` for saves; it is for assets only.
No automatic import, sync, live link, or silent overwrite. Validate copied
records before making them playable; `inuse.u1` is DOS handoff state, never a
roster slot or import candidate; the port has an [in-process transfer seam](program-flow.md#files-used-as-state).
Preserve the 820-byte slot format and opaque bytes on round-trip.

**Safe writes and recovery.** Refuse unsafe or unwritable destinations with a
clear error and no fallback. Never write into the original install, including
through aliases such as symlinks or junctions. Manual copy is into an empty
slot only; prompt before any in-game replacement of an occupied slot. Write the
complete record to a temporary file in the destination directory, then replace
or move it into place within that directory. On failure, preserve the existing
slot and explicitly report failure, not success. On successful replacement,
retain one previous version.

**Saving the current character.** [OUT Q](exe/OUT.EXE.md#saving-cmd_quit-10005b54) is the
explicit request to save to the slot already being played; it does not prompt for character
replacement or exit to GEN. The write uses the same staging and backup policy. It refuses
a missing slot or changed occupant (directory, filename or record bytes) rather than
overwriting it or creating another slot. Do not externally edit or reconfigure the save
directory while playing. Reload by starting the port and selecting the slot through GEN Continue.

**DOS evidence and intentional deviations.** The [GEN roster trace](exe/GEN.EXE.md#main-menu-and-continue-assembly-verified)
shows `1000:13b2` scanning four numbered slots and marking a slot occupied if the
file opens, without record-length or name validation. The port refreshes the
roster on Continue and rejects unreadable, wrong-size, and malformed-name slots
without treating an all-unusable roster as empty. The [GEN creation trace](exe/GEN.EXE.md#creation-and-replacement)
shows first-unused-slot selection at `1000:1423` and a replacement choice when
full at `1000:14bb`, followed by a direct `wb` write of the 820-byte record at
`12d2..131c`. Keep the fixed slot numbers and explicit replacement choice.
Active-directory isolation, manual copy, validation, and the replace/recovery
policy are deliberate deviations from DOS.

**Implementation follow-up.** [#2](https://github.com/PureKrome/WorldDomination.Ultima/issues/2)
and [#8](https://github.com/PureKrome/WorldDomination.Ultima/issues/8) must cover
these cases with synthetic records and disposable directories, without original
assets or live saves:

- Per-user default and `--save-dir`: initially empty roster; Continue ignores
  valid slots outside the active directory and creation ignores their occupancy.
- A valid manual copy appears in its chosen numbered slot without changing the
  source or other slots; malformed records and `inuse.u1` are not selectable.
- An occupied target is not silently overwritten; declining replacement leaves
  it intact. A successful replacement retains one previous version; a failed
  replacement reports failure and leaves the old record intact. Verify 820-byte
  round-trips preserve opaque bytes.
- Refuse writes to the install, including link or junction aliases, and refuse
  unwritable destinations without falling back to another directory.

## Issue workflow

[M1: Playable Ultima I](https://github.com/PureKrome/WorldDomination.Ultima/milestone/1)
tracks the full campaign and the end-to-end Windows release check. Its
[tracker (#1)](https://github.com/PureKrome/WorldDomination.Ultima/issues/1) links
each gameplay slice. The safe-save decision belongs in M1; persistent settings
and onboarding belong to
[M2: Loader and UX](https://github.com/PureKrome/WorldDomination.Ultima/milestone/2).
Use GitHub's `Blocked by` relationships to route ready work. See the
[agent workflow](workflow.md)
and [role docs](agents/README.md) for ownership and review gates.

Domain coverage can be collected with `dotnet test --coverage --coverage-output-format cobertura`
from the repository root. Windows host coverage, the per-project CI coverage gate, and
the repository-wide analyzer rollout are not established by this slice.
