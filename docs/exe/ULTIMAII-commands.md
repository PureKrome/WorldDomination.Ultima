# ULTIMAII.EXE: the command handlers

Status: **names assigned, behavior only partly decoded** (U2-A, slice 1). Companion to [ULTIMAII.EXE.md](ULTIMAII.EXE.md#commands); the names are in
[symbols/ULTIMAII.EXE.csv](../symbols/ULTIMAII.EXE.csv) (the `cmd_` block). Addresses are `1000:xxxx` (the code segment); variables are `DS:xxxx`.

## How the names were found

`dispatch_command` (`09fb`) turns an upper-case key `A`-`Z` into an index and jumps through the word table at `CS:0x730` (`09fb` ... `0a29`-`0a2e`),
so handler *N* belongs to the key at position *N*. Two independent sources agree on what each handler is:

1. **The manual** (*Ultima II Manual*, "Key letter commands" and the Quick Reference, in the install's `Extras` folder). It lists 26 letters, `A)ttack`
   ... `Z)tatus` (the Apple/IBM spelling `K)limb` and `Z)tatus` is the manual's own).
2. **The first inline text each handler prints** (`CALL 4fdf`, see [the inline-string convention](ULTIMAII.EXE.md#inline-strings-call-4fdf)). It echoes the
   command word, as the manual says ("Ultima II asks your command, with CMD, and writes out your full command"): `ATTACK--`, `BOARD`, `CAST-`,
   `DESCEND`, `ENTER`, `FIRE`, `GET`, ... `X-IT`, `YELL WHAT?`.

Every handler matches the manual's letter: no mismatches. The text list comes from `./tools/Find-U2InlineStrings.ps1 -ListText <file>`.

Handlers are **jumped to**, not called. Normal exit is `JMP 0a33` (print CR via `53f4`, clear `[22]` and `[20]`) or `JMP 0a30` (the same, after a call to `5c95`; `cmd_Q` uses it on its refusal paths).
What `5c95` does and the main loop itself are a later slice.

## Table

`Text` = the evidence strings (first, command echo; then others). `Refs` are distinct `DS` bytes the handler touches; most are not named yet, so
they are listed as raw addresses (the common `[0]`/`[1]` are the player position, `[4a]` the map within an era, `[23]`/`[24]` the target square
computed for a direction; see [ULTIMAII.EXE.md](ULTIMAII.EXE.md)).

| Key | Handler | Symbol | Manual | Evidence (inline text) | Notable refs / calls |
|---|---|---|---|---|---|
| A | `2b8f` | `cmd_A_attack` | A)ttack | `ATTACK--`, `PARALIZED!`, `--HIT!!!`, `--MISS`, `KILLED--GOLD+`, `--EXP.+`, `.SHE'S GONE!!!` | `[4a]`, `[61]`, `[64]`-`[66]`; calls `2362`, `23e6`, `113a`, `5fa6` (tone), `72a0` |
| B | `2f6f` | `cmd_B_board` | B)oard | `BOARD`, `.THINK AGAIN`, ` WHAT?`, ` HORSE`, ` SHIP`, ` FRIGATE`, ` PLANE`, ` ROCKET`, `.YOU MUST HAVE AN ANKH!` | `[13]`, `[14]`, `[dd]`-`[e2]` |
| C | `310b` | `cmd_C_cast` | C)ast | `CAST-`, `.NEED WAND OR STAFF!`, `.NO SPELL!`, `-FAILED!` | `[56]`, `[63]`, `[d7]`, `[d8]`; calls `330c`, `5e83`, `5fc3` |
| D | `334d` | `cmd_D_descend` | D)escend | `DESCEND`, `-WHAT?` | `[14]`, `[25]`, `[4a]` only; no calls (tiny; the level change itself is not in this handler) |
| E | `3389` | `cmd_E_enter` | E)nter | `ENTER`, ` WHAT?`, `-VILLAGE`, `-TOWN`, `-TOWER`, `-CASTLE`, `-DUNGEON`, `-THE SIGN READS:`, `ANOS: 2112 A.D.`, `ANOS: LEGENDS!`, `ANOS: 9,000,000 B.C.`, `ANOS: 1423 B.C.`, `ANOS: 1990 A.D.`, `-ONLY ON FOOT!` | `[12]`-`[14]`, `[49]`, `[4a]`, `[5a]`, `[5b]`; calls `2290`, `22d5`, `22fd` (loads/saves the map) |
| F | `35c1` | `cmd_F_fire` | F)ire | `FIRE`, ` WHAT?`, ` DIRECT-` | `[13]`, `[1f]`, `[20]`; calls `2362`, `23e6`, `5eac`, `5ed7` |
| G | `363b` | `cmd_G_get` | G)et | `GET`, ` WHAT?`, ` WEAPON`, ` ARMOUR`, `EMPTY!`, ` CHEST!.IT CONTAINS `, `GOLD!`, `A `, `TRI-LITHIUM!` | `[58]`, `[59]`, `[e5]`; calls `1451`, `361c` |
| H | `3782` | `cmd_H_hyperspace` | H)yperspace | `HYPER WHAT?` | none: prints and returns to `0a33`; the real hyperwarp is the `H` key inside the flight (`6ec5`, [space notes](ULTIMAII-space.md)) |
| I | `3794` | `cmd_I_ignite` | I)gnite | `IGNITE TORCH`, `.NONE OWNED!` | `[4a]` (needs >= 4), `[64]` (BCD decrement with `DAS`, probably the torch count), `[26]` set to `0x96` (probably the light timer) |
| J | `37dc` | `cmd_J_jump` | J)ump | `JUMP...WHEE...` | none |
| K | `37f1` | `cmd_K_klimb` | K)limb | `KLIMB`, `-WHAT?`, `.TO LEVEL ` | `[36]`, `[5a]`, `[5b]`, `[6a]`, `[6b]`, `[6d]`; calls `2290`, `52ca` (file open), `53b5` (prints a number) |
| L | `38b0` | `cmd_L_launch` | L)aunch/Land | `LAUNCH WHAT?`, `LAUNCH--ROCKET`, `.A METALLIC VOICE SAYS:.SHIP INCAPABLE OF LAUNCH!`, `.PREPARE FOR LAUNCH!`, `(PRESS ANY KEY)`, `LAUNCH--PLANE`, `.FUNNY THIS PLANE IS.MISSING A BRASS BUTTON!`, `\rCMD: `, `NORTH`/`SOUTH`/`EAST`/`WEST`, `LAND PLANE.`, `LAND--NOT HERE!!!!!` | `[13]`, `[6a]`, `[6b]`, `[6d]`, `[26e]`-`[271]`, `[54e]`; calls `0711`, `2290`, `22fd`, `4f4d`, `5ab1`, `6999`. Large (0x2e2 bytes): holds both flights; the rocket flight and landing are ported (`RocketLaunch`, `SpaceFlight`, `LandingWalk`, [space notes](ULTIMAII-space.md)), the plane is not |
| M | `3b92` | `cmd_M_magic` | M)agic | `MAGIC SPELL READY #`, `SPELL READY => ` | `[63]` (probably the readied spell); calls `2028`, `508c` |
| N | `3bce` | `cmd_N_negate` | N)egate | `NEGATE TIME`, ` HOW?.YOU'RE NOT EINSTEIN`, `.YOU RUB A COIN...` | `[26a]`, `[e3]`; ported as `NegateTime.Run` ([time doors](ULTIMAII-timedoors.md)) |
| O | `3c2e` | `cmd_O_offer` | O)ffer | `OFFER GOLD DIRECT-`, `OFFER TO WHOM?`, `HOW MUCH (*100) ? `, `THANK YOU VERY MUCH!`, `EARN THE RING!`, `THE RING IS YOURS!`, `ENILNO IS YOURS!`, `HERE TAKE THIS!` | `[1f]`, `[27]`, `[28]`, `[49]`, `[4a]`, `[6c]`, `[7f]`, `[d6]`; calls `2028`, `2052`, `2362`, `23e6` |
| P | `3dbc` | `cmd_P_pass` | P)ass | `PASS` | none: prints and returns |
| Q | `3dc7` | `cmd_Q_quit_save` | Q)uit | `QUIT OR SAVE GAME.`, `.ONLY OUTDOORS!`, `.ONLY ON EARTH!`, `.ONLY ON FOOT!`, `.ONE MOMENT PLEASE!` | tests `[4a]`, `[6d]` and `[13]` (against `0x78`); refusal paths `JMP 0a30`; the success path calls `22fd` (`save_map_monsters_player`) |
| R | `3e50` | `cmd_R_ready_weapon` | R)eady | `READY WEAPON:\r1-DA, 2-MA, 3-AX, 4-BO,\r5-SW, 6-GR, 7-LI, 8-PH.\r9-QU, WHICH? `, ` NOT OWNED!`, ` <-THOU ART NOT .AGILE ENOUGH TO WIELD!`, ` READY.` | `[1f]`, `[4c]`, `[61]`; calls `2028`, `508c` |
| S | `3f25` | `cmd_S_steal` | S)teal | `STEAL DIRECT-`, `NO LUCK!`, `STEAL FOOD!`, `STEAL ARMOUR!`, `STEAL WEAPONS!` | `[19]`, `[1a]`, `[47]`, `[53]`, `[1d7]`; calls `113a`, `2362` |
| T | `4050` | `cmd_T_transact` | T)ransact | `TRANSACT-`, `FUNNY, NO RESPONSE!`, `A GUARD SAYS:`, `A JESTER SINGS:`, `A MERCHANT SAYS:`, `A FIGHTER SAYS:`, `A CLERIC SAYS:`, `A WIZARD SAYS:`, `A THIEF SAYS:`, `WELCOME MY CHILD `, `.FIRST MY 50 G.P. TRIBUTE!.`, `AND FOR IT I RAISE THEE ` | `[19]`, `[1a]`, `[1f]`, `[20]`, `[27]`, `[28]`, `[51]`, `[6c]`, `[6d]`; calls `0711`, `154e`, `2052`, `2362`, `23e6`, `507a`, `51a5`. Large (0x2a1 bytes): talk, shops, and the hit-point priest. Decoded in [ULTIMAII-talk.md](ULTIMAII-talk.md) and ported as `TalkSession` |
| U | `42f1` | `cmd_U_unlock` | U)nlock | `UNLOCK DIRECTION-`, `.NO DOOR THERE!`, `.NO KEYS THAT FIT!` | `[65]` (probably the key count), `[14]`, `[19]`; calls `2362` |
| V | `437e` | `cmd_V_view` | V)iew | `VIEW WHAT?`, `VIEW.WITH MAGICAL HELM!` | `[272]`, `[372]`, `[db]`; calls `29d2`, `4f4d` |
| W | `43f3` | `cmd_W_wear_armour` | W)ear | `WEAR ARMOUR:\r1-CLOTH, 2-LEATHER, 3-CHAIN,\r4-PLATE, 5-REFLECT, 6-POWER,\rWHICH? `, ` NOT OWNED!`, ` <-THOU ART NOT\rSTRONG ENOUGH TO WEAR!`, ` READY.` | `[1f]`, `[4b]`, `[62]`; calls `2028`, `508c` |
| X | `44d4` | `cmd_X_xit` | X)it | `X-IT`, ` WHAT?`, `-NOT HERE!` | `[13]`, `[14]`, `[47]`, `[6]`; calls `50b3` |
| Y | `4542` | `cmd_Y_yell` | Y)ell | `YELL WHAT?` | reads keys with `4f4d` and echoes them with `53f4` until `0x0D` |
| Z | `4568` | `cmd_Z_ztatus` | Z)tatus | `.A LEVEL `, `  WEAPON-`, `TORCHES-`, `  ARMOUR-`, `KEYS-`, `SPELL-`, `TOOLS-` | `text_mode` (`4a1c`), sets `[54f]=1`, `[2e]=1`, `[31]=0x26`; prints the name (`507a`) then `[56]`, `[46]`-`[48]`, `[4b]`, `[4c]`, `[61]`-`[66]` |

Notes on the table:

- The space bar is `Pass` in the manual; how the key reader maps it to `P` is not in these handlers.
- `H` (hyperspace) and `J` (jump) print and return; the actual hyperspace jump presumably lives in the space-flight loop reached from `L` (rocket). Not verified.
- `Z` is the only handler that switches to text mode (`4a1c`) and rewrites the margin/width (`[54f]`, `[31]`); the status values are printed with `53b5`
  (a number) and `508c` (a name from a table), so the lists behind those names (race, class, weapons, armour, spells, tools) are the next thing to extract.
- `Q` calls `save_map_monsters_player`, which skips the write when `[6d] != 0` (see its comment in the symbols file), consistent with "must not be aboard anything".

## Handler sizes

| Handler | Bytes | Handler | Bytes | Handler | Bytes |
|---|---|---|---|---|---|
| A | 0x3e0 | J | 0x15 | S | 0x12b |
| B | 0x19c | K | 0xbf | T | 0x2a1 |
| C | 0x242 | L | 0x2e2 | U | 0x8d |
| D | 0x3c | M | 0x3c | V | 0x75 |
| E | 0x238 | N | 0x60 | W | 0xe1 |
| F | 0x7a | O | 0x18e | X | 0x6e |
| G | 0x147 | P | 0x0b | Y | 0x26 |
| H | 0x12 | Q | 0x89 | Z | to `4700` (not delimited here) |
| I | 0x48 | R | 0xd5 | | |

Sizes are the distance to the next table entry (`B` ends where `C` starts, and so on); a handler's data and subroutine bodies can sit inside that span.

## Open blockers

1. **Behavior is not decoded**, only identified. No damage, hit, steal or spell formulas have been read; they need a per-handler pass with the player record
   fields named first (next slice: decode `PLAYER` and the `DS` variables listed above).
2. **Manual rules not yet confirmed in code**: "Cast only in dungeons and towers", "Quit only on Earth outdoors", "Negate needs a particular item", "View needs a magical
   item". The refusal texts exist, but which variable gates each one is only partly traced (`cmd_Q` tests `[4a]`, `[6d]` and `[13]`; the others are not traced).
3. **Spell, weapon and armour tables** (`5ab1`, `6999`, `330c`, `361c`, `29d2`, `2028`, `2052`) are subroutines used by several handlers and are not named.
4. **`cmd_Z` layout**: the labels are listed from the inline-text dump; their on-screen order and which `DS` byte feeds which label are not matched yet.
5. The `Extras` PDFs have no extractable text for the two maps (images only); the manual text alone was used.
