# Ultima I MVP decision register

Ultima I (`One`). Rules that apply to every epic are in [epics.md](../decisions/epics.md#rules-for-every-epic);
launcher, options and character-editing decisions are in [launcher.md](../decisions/launcher.md).

| ID | Status | Decision | Why / follow-up |
|---|---|---|---|
| U1-04 | Superseded | A portable JSON sidecar next to the app, with CLI overrides; consider a user-scoped fallback when the app folder is read-only. | Replaced by [U1-09](../decisions/launcher.md): the app folder is treated as read-only, so settings live in the per-user data root. |
| U1-06 | Deferred | Alternate flavors and authoritative multiplayer. | No server or networking abstractions in the MVP slice. Share rules and formats when there is a concrete second consumer. Audio moved to [U1-13](../decisions/epics.md#rules-for-every-epic). |
| U1-07 | Accepted for M1 | Keep saves in one active port directory; bring existing saves over by manual copy only. | [Save storage and recovery policy](#u1-07-m1-save-storage); implementation follows in #2 and #8. In M3, [U1-09](../decisions/launcher.md) planned to move the default directory, and [U1-20](../decisions/epics.md#rules-for-every-epic) then set the Windows default to Saved Games; every other rule stands. |
| U1-15 | Accepted for M3 | **Per-slot sidecar files** hold data the 820-byte record cannot: `PLAYER1.U1.json` beside `PLAYER1.U1`, JSON with a `schemaVersion` and one section per feature (dungeon maps, quest history); unknown sections are kept on rewrite. Identity is the character name plus the record's seed word (`0x32`); on mismatch the sidecar is ignored when read. Written with the record on OUT `Q`, **always overwriting** an existing sidecar whatever its state (foreign, corrupt, unknown or newer schema; owner, 2026-11-26, [#160](auto-decisions.md#160-slot-sidecar-save-rules)), using the [U1-07](#u1-07-m1-save-storage) staging and backup rules; creating a character (new slot or replacement) writes an empty sidecar with the record, overwriting any existing one. Optional: a slot without one loads with empty features. **The dungeon map and quest history are recorded even while their settings are off.** | Keeps the original record byte-compatible. Verified: nothing writes the seed word after creation ([evidence](formats.md#the-seed-word-is-written-only-at-creation-trace)). Manual copy means copying both files. Detail: [enhancements.md](enhancements.md#slot-sidecar-files). |
| U1-19 | Accepted (owner, 2026-11-25; M2-Q2 overruled 2026-11-27) | **Draw ordinary text in the Consolas look, from a fixed bitmap table.** Ordinary game text is drawn per glyph into each 8×8 cell, not from the BIOS bitmaps. The glyphs are `ConsolasGlyphSource`: 1-bit 8×14 masks (3 rows above and below the cell for descenders and accents) rendered once from Consolas at 10 px with GDI grid-fit hinting, the exact pixels the WinForms host drew. The recipe is in the header comment of `ConsolasMasks.Table.cs` in `WorldDomination.Ultima.Shared`. No font file, font library or OS font is used, so every OS draws identical pixels. See [auto-decisions M2-Q2](auto-decisions.md#m2-and-m3-design-questions). | Original owner decision (2026-11-25) on the manual runthrough: the port looks slightly lighter than Steam, and the owner accepts that. Owner, 2026-11-27: the #154 Cascadia Mono look was ugly; of embedded Cascadia, Inconsolata, DejaVu Sans Mono, Hack, Terminus and Spleen candidates, Consolas looked best. The owner accepts shipping bitmaps rendered from Consolas (no font file). No OS-specific packages or code. The IBM PC bitmaps stay limited to the glyphs listed under U1-16 (► and ◄). Revisit only if the owner asks. |

**Stub.** U1-06 is a stub: Ultima I multiplayer is an external dependency in another repo, outside this register.

## U1-07: M1 save storage

[Maintainer approval on #7](https://github.com/PureKrome/WorldDomination.Ultima/issues/7#issuecomment-7064032452)
selects a per-user default, manual copy, and the safety rules below. The Windows
default is the `Saved Games` known folder, `World-Domination\Ultima1` under it
([U1-20](../decisions/epics.md#rules-for-every-epic), which replaced the earlier `%LOCALAPPDATA%\WorldDomination.Ultima\One\Saves`); other hosts use
their OS-appropriate per-user data directory. An explicit `--save-dir` overrides
the default. The game does not show the resolved path (owner, 2026-11-27, #182: the strip under the frame was removed); `--check` still reports it (`saveDirectory`).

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

## Validation checklist

TODO: human to define. No items have been written for U1 validation yet. Existing material to review:
[campaign smoke checklist](campaign-smoke-checklist.md).
