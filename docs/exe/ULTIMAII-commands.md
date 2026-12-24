# ULTIMAII.EXE: the command handlers

Status: **names assigned; behavior decoded and ported for B, G (overworld half), H, J, O, P, R, S, U, V (rules), W and Y** ([track B](#domain-commands-without-the-dungeon-track-b)); A, C, E, F, L, M, N and T are ported elsewhere (combat, spells, space, time doors, talk); D, I, K, X and the dungeon half of G are ported in the [dungeon engine](ULTIMAII-dungeon-engine.md#level-changes-i-and-x) (`A`, `C`, `D`, `G`, `I`, `K` and `M` are on their keys in a tower or dungeon); `Q` is ported and on its key ([quit and save](#quit-and-save-3dc7)); Z is ported and on its key ([status screen](#status-screen-4568)). Companion to [ULTIMAII.EXE.md](ULTIMAII.EXE.md#commands); the names are in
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
| L | `38b0` | `cmd_L_launch` | L)aunch/Land | `LAUNCH WHAT?`, `LAUNCH--ROCKET`, `.A METALLIC VOICE SAYS:.SHIP INCAPABLE OF LAUNCH!`, `.PREPARE FOR LAUNCH!`, `(PRESS ANY KEY)`, `LAUNCH--PLANE`, `.FUNNY THIS PLANE IS.MISSING A BRASS BUTTON!`, `\rCMD: `, `NORTH`/`SOUTH`/`EAST`/`WEST`, `LAND PLANE.`, `LAND--NOT HERE!!!!!` | `[13]`, `[6a]`, `[6b]`, `[6d]`, `[26e]`-`[271]`, `[54e]`; calls `0711`, `2290`, `22fd`, `4f4d`, `5ab1`, `6999`. Large (0x2e2 bytes): holds both flights; the rocket flight and landing are ported (`RocketLaunch`, `SpaceFlight`, `LandingWalk`, [space notes](ULTIMAII-space.md)), and so is the plane (`PlaneFlight`), which is not on its key yet |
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
| Y | `4542` | `cmd_Y_yell` | Y)ell | `YELL WHAT?` plus a new line | reads keys with `4f4d` and echoes them with `53f4` until `0x0D` |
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


## Domain commands without the dungeon (track B)

Twelve handlers are decoded and ported in `Two.Domain/Commands` (one file per command, tested without assets). Each returns the text it prints (a new line is `\n`, the command echo included, the closing new line of `0a33` not) and a `CommandEnd`. **Every handler ends in `0a33`** (a new line, the counters cleared, then the monsters' turn), so a turn passes after every command; a refusal goes through `0a30` first, which only adds the beep (`5c95`): `Completed` is `0a33`, `Beeped` is `0a30`. The direction key (`2362`, with its 65,536-poll time-out), the digit key (`2028`), the beep and the drawing are the host's. `GameSession.Commands` puts all twelve on their keys, asks for the direction and digit keys and ends each command as its `CommandEnd` says; the beep is not played yet.

| Key | Port | Rules (addresses are `1000:`) |
|---|---|---|
| P | `PassCommand` | `3dbc`: prints `PASS`, `0a33`. Nothing else. |
| H | `HyperspaceCommand` | `3782`: prints `HYPER WHAT?`, `0a33`. The real hyperwarp is the `H` key inside the flight (`6ec5`). |
| J | `JumpCommand` | `37dc`: prints `JUMP...WHEE...`, `0a33`. |
| Y | `YellSession` | `4542`: `YELL WHAT?` plus a new line (`0x8d`, bytes at `4545`), then `get_key` echoed with `put_char` (bit 7 masked, `0a` is a new line) until the key is `0x0d`, which echoes a new line (`4551-4565`). Nothing is stored. |
| U | `UnlockCommand` | `42f1`: `UNLOCK DIRECTION-` and the direction word. **Only `[19]` (east-west) is tested and added** (`4309-4334`: target is `[0] + [19]`, `[1]`), so north and south always printed `\nNO DOOR THERE!` in the original; the port uses both steps and opens doors in every direction (bugs row 19, owner port decision). The target must be tile `0xa0` (`433a`), else the same text; no key (`[65]` zero, `433e`) prints `\nNO KEYS THAT FIT!`; both refusals beep. Success: `[65]` minus 1 (BCD), the door cell becomes `[14] * 2` (`436a-4379`; `[14]` is the terrain value of the player's own cell). |
| V | `ViewCommand` | `437e`: a helm `[db]` (item 5) and `[4a]` under 4, else `VIEW WHAT?` (`4388`). Then `VIEW\nWITH MAGICAL HELM!`, one helm used (`43b8-43c1`), `29d2` draws the map, a key wait, both screen caches `[272]`, `[372]` reset to `0xff` (`43d7-43ed`). `29d2` draws the map ([below](#the-helms-map-29d2)); the port reports `Viewed` and the host draws it. |
| R | `ReadyWeaponCommand` | `3e50`: menu, digit (echoed with a new line), weapon name (table entry `digit + 0x13`). Weapon 0 needs no count; others need `[76 + n]` above 0 (else ` NOT OWNED!` and the beep, `3ed1`). `digit * 8` (a byte) must be below agility `[4c]` as plain bytes, though agility is BCD (`3ed4-3ee1`); else ` <-THOU ART NOT \nAGILE ENOUGH TO WIELD!` (`0a33`). Success ` READY.` and `[61]` = the digit. |
| W | `WearArmourCommand` | `43f3`: as `R` for armour. A digit of 7 or more becomes 0 = SKIN (`444b-4451`); name entry `digit + 0x1d`; count `[96 + n]` (` NOT OWNED!` ends through **`0a33`, no beep**, `4481`); `digit * 8` below strength `[4b]` (plain bytes) else ` <-THOU ART NOT\nSTRONG ENOUGH TO WEAR!`; success ` READY.` and `[62]`. |
| S | `StealCommand` | `3f25`: `STEAL DIRECT-`, direction word, new line. The cell in front must have bit 7 or be `0x7c` and the cell behind it `0x68` (`3f54-3f79`). A non-thief (`[47]` is not 3) needs a first random byte without bit 7, everyone a second one, and slot 0's array 5 byte must not be 1 (`3f98-3fb0`). Village (`[4a]` 1): y under 32 and x of 32 or more gives `STEAL FOOD!`, `[53]` + 1. Town (2): y under 32; x of 32 or more `STEAL ARMOUR!` (`random and 3` + 1, `[96 + n]` + 1), else `STEAL WEAPONS!` (`random and 7` + 1, `[76 + n]` + 1). Every other case: `NO LUCK!`, then `random and 7 = 0` calls `113a` (hostility, sub-maps only). |
| O | `OfferCommand` | `3c2e`: `OFFER GOLD DIRECT-`, the direction word, new line; `23e6` finds the slot (none: `OFFER TO WHOM?`); `HOW MUCH (*100) ? `, a digit, paid as digit * 100 with `2052` (short of gold: `YOU DONT HAVE THAT MUCH!`, beep, gold unchanged). The slot's array 5 byte `[slot + 1d7]`: bit 7 clear, or not map 2, or not era 3: `THANK YOU VERY MUCH!`. Else `0x81` digit 5+: `ENILNO IS YOURS!`, `[7f]` = 1; `0x82` digit 5+: `EARN THE RING!` until `[6c]` is set, then `THE RING IS YOURS!`, `[d6]` = 1; `0x83` (any digit): weapon `random and 7` + 1 gets one, `HERE TAKE THIS!`; any other: `random and 7` below 6 adds four times the digit to attribute `[4b + roll]` (the original chains four `ADC [27]; DAA` steps and drops the last carry; the port adds 4 x digit as plain decimal math capped at 99: bugs row 21, owner port decision), `ALAKAZAM!`; 6 or 7: `THANK YOU VERY MUCH!`. A digit below 5 for `0x81` and `0x82` also thanks. |
| G | `GetCommand` | `363b`: `GET`; `[4a]` 4 or more is the dungeon half (`36c3`, [chests](ULTIMAII-dungeon-engine.md#get)). On maps 0-3 `[14]` = `0x2a` is armour, `0x2c` a weapon, else ` WHAT?`. The cell under the player becomes tile 8 first (`361c`), then armour `random and 3` (0: ` EMPTY!`, else the count of armour roll + 1) or weapon `random and 7` (0: ` EMPTY!`, else the count of weapon roll + 1); texts ` ARMOUR`, ` WEAPON`. |
| B | `BoardCommand` | `2f6f`: `BOARD`; `[4a]` 4 or more or an avatar `[13]` below `0x78` prints `\nTHINK AGAIN ` and the name (`507a`), beep. `[14]` picks: `0x22` ` HORSE` (tile 8, avatar `0x22`); `0x24` item 12 `[e2]` else ` SHIP\nTHE CREW OF THIS SHIP\nWILL NOT LET YOU BOARD!` (beep), then ` FRIGATE` (tile **0**, avatar `0x24`); `0x26` item 9 `[df]` else ` PLANE\nSTRANGE YOU CAN'T GET IN!`, then ` PLANE` (tile 8, avatar `0x26`); `0x28` ` ROCKET` then the ankh `[dd]` else `\nA METALIC VOICE COMMANDS:\nYOU MUST HAVE AN ANKH!`, then tile 8, avatar `0x28`; anything else ` WHAT?` (beep). The parked-rocket flag `[69]` is not touched. |

### The helm's map (`29d2`)

`29d2` clears the playfield (`4b4e`) and walks all 64 x 64 cells; `[19]` and `[1a]` are the column and row. Each cell is a 4 x 4 pixel block at (16 + 4x, 16 + 4y), plotted pixel by pixel (`2b65`, `4b76`, colour 3). The pixels (column, row in the block) are picked by the map byte (`2a05-2a26`):

| Map byte | Pixels |
|---|---|
| `00` | none |
| `10`, `78`-`ef` | (0,0) (0,1) (2,1) (2,0) (1,1) (3,0) (1,0) (3,1) |
| `08` | (1,0) (3,1) |
| `0c` | (1,1) (3,0) (1,0) (3,1) |
| `04` | (1,0) (3,0) |
| `70` | (0,0) (0,1) (2,0) (2,1) |
| any other | (1,0) (2,0) (2,1) (1,1) |

The player's place is not marked, and `[23]`, `[24]` = `0x20` set at `43c4` are overwritten by the loop. Only map rows 0-35 fit the screen ([difference D32](../bugs_and_differences.md), `HelmMap`). That is the default; the port's optional extra `scrollHelmMap` (off by default, [U2-G4](../decisions.md#ultima-ii-decision-register)) scrolls to the others.

### Status screen (`4568`)

`ZtatusCommand` returns the blocks; the host prints them into a `TextScreen`. `text_mode` (`4a1c`) clears the 40 x 25 screen, then `[54f]` = 1 (left margin), `[2e]` = 1 and `[31]` = `0x26`, so a line runs over columns 1 to 38 and `put_char` wraps to column 1. Every section starts at a `set_cursor_xy` (`51eb`):

| Column, row | Text | Source |
|---|---|---|
| 1, 0 | name | `507a` |
| below | `A LEVEL nn`, `MALE` or `FEMALE`, race, class | `[56]`, `[46]` (`M` or any other), `[48]`, `[47]` |
| 1, 3 | `  WEAPON-` | `[61]` |
| 29, 3 | `TORCHES-nn` | `[64]` |
| 1, 4 and 32, 4 | `  ARMOUR-`, `KEYS-nn` | `[62]`, `[65]` |
| 4, 5 and 31, 5 | `SPELL-`, `TOOLS-nn` | `[63]` (`NONE` for 0), `[66]` |
| 1, 6 / 2, 7 | `STRENGTH-nn`, `AGILITY-nn` | `[4b]`, `[4c]` |
| 16, 6 / 15, 7 | `STAMINA-nn`, `CHARISMA-nn` | `[4d]`, `[4e]` |
| 30, 6 / 29, 7 | `WISDOM-nn`, `INTELL.-nn` | `[4f]`, `[50]` |
| 1, 9 | `WEAPONS: ` then `NAMES-nn ` for weapons 1-9 held | `[76+n]` |
| 1, 12 | `ARMOUR: ` then `NAME-nn ` for armour 1-6 | `[96+n]` |
| 1, 14 | `SPELLS: ` then `NAMES-nn ` for spells 1-9 | `[b6+n]` |
| 1, 18 | `ITEMS: ` then `NAMES-nn ` for items 0-15 (`BOOTS` takes no `S`, `487a`) | `[d6+n]` |

The names are one table at `CS:4c60`, printed by number (`508c`): the record byte plus `0x13` (weapon), `0x1d` (armour), `0x24` (spell), `0x44` (race) or `0x48` (class), as a byte. A number outside `01`-`4b` prints nothing (bugs row 11). `48b8-48c2` waits for a key, then `cga_graphics_mode` (`4a3e`) and `draw_status_panel` (`50f9`) run and the command ends through `0a33`, so the earlier lines of the command window are gone.

### Quit and save (`3dc7`)

`QuitSaveCommand`, on key `Q`. After `QUIT OR SAVE GAME.` it tests, in this order: `[4a]` not 0 (`3ddd`) prints `ONLY OUTDOORS!`; `[6d]` not 0 (`3dfa`) prints `ONLY ON EARTH!`; `[13]` below `0x78` (`3e17`) prints `ONLY ON FOOT!`. Each refusal ends through `0a30`. Otherwise it prints `ONE MOMENT PLEASE!`, calls `22fd` (map, monsters and `PLAYER`, with the position in `[5a]`/`[5b]`) and ends through `0a33`: the game does not quit. The main loop stored the key in `[5d]` (`0936`), so the saved record holds `Q` there. The host stores every command key there and copies the game speed `[74]` into the record (`get_key` changes it in place, `4f8e-4fb0`), so every save keeps both.

The port writes only into the save folder (`SaveOverlayStore`; D19). A file that cannot be written shows the host's fault screen.

### Handling of the original's quirks

- **Reads outside the map** (`50b3` with x or y above 63): refused, `CommandEnd.OutsideMap` (D16). **Tower and dungeon maps** (`[4a]` 4 and 5): `S` and `U` run the same rule there; `G` and `A` have their own code (`DungeonGet`, `DungeonAttack`), so `GetCommand` and `PlayerAttack` throw `ArgumentOutOfRangeException` for those maps. What every letter does there is in the [engine notes](ULTIMAII-dungeon-engine.md#every-letter-on-maps-4-and-5).
- **Counts that wrap**: found, stolen or given weapon, armour and food counts add 1 with `CLC; ADC; DAA`, so 99 wraps to 00 in the original; the port stops at 99 (bugs row 20, owner port decision, no faithful option).
- **`S` hostility slot** (`3f91` calls `113a`): `113a` flags `[20]` as hostile, and in `S` `[20]` is what the direction poll `2362` left in it, the high byte of its empty-poll counter, so the slot depends on how long the key took. The port takes it as a host input (`pollCountHigh`, default 0) and writes the flag only inside the 0x100-byte monster block (array 5 plus the byte, so arrays 5 to 7); a higher value would write other program variables and is refused (D30). `A)ttack` is not affected (it flags the real slot).
- **Weights**: `R` and `W` compare `digit * 8` with agility or strength as plain bytes (the stat is BCD), like the attack's agility test (combat note).

## Unverified (quit and save)

- The saved files were not compared with a save made by the original in DOSBox (state note, blocker 1: the only real save is one early-game snapshot). The `QUIT OR SAVE GAME.` and `ONE MOMENT PLEASE!` lines were seen in the owner's recording.

## Unverified (status screen)

- The layout was read from the listing; the owner's DOSBox recordings show the same lines but crop the bottom rows, and no frame was compared cell by cell.
- The name is cut at its 12-byte field; `507a` prints up to the first NUL.

## Unverified (track B)

- **Avatar `0x22` and the horse.** `B` prints ` HORSE` when the terrain is `0x22` and then sets the avatar to `0x22`, which agrees with the talk code (`HorseAvatar` = `0x22`, `TalkSession.Shops.cs`) and closed overworld blocker 1. The owner confirmed on 2026-12-22 that avatar `0x22` is the horse; `StepRules` calls it `Horse`.
- Which item `B` asks for is by address only: item 12 `[e2]` for the frigate, item 9 `[df]` for the plane, item 7 `[dd]` for the rocket (the state note's item order gives BLUE TASSLE, SKULL KEY, ANKH); the `YOU MUST HAVE AN ANKH!` text confirms only the rocket.
- The meaning of terrain `0x2a` (armour) and `0x2c` (weapon) in `G` rests on the printed words ` ARMOUR` and ` WEAPON`; the tiles were not looked up in the tile set.
- `S`: tile `0x7c` and the shopkeeper tile `0x68` are the counter and shopkeeper of the shop rule in `T` (docs/exe/ULTIMAII-talk.md); the quadrants (x and y at 32) are by code only, not checked against a map.
- `U`: whether the missing north-south test is a bug or the design was not checked against play (DOSBox); the owner decided on 2026-12-22 that doors open in every direction, with no faithful option (row 19). The tile written is `[14] * 2` (`[14]` is stale until the next view refresh, as in the original).
- `V`: the map drawing was read from the listing and not compared with a DOSBox run.
- `O`: the wording and rewards come from the code and have not been seen in play. Which attribute index `random and 7` maps to is by the record layout (strength first).
- The texts' exact bytes were read from the EXE (`0x8d` is the new line); no DOSBox comparison.

## Open blockers

1. **Behavior is decoded for the handlers listed in the status line** (the combat and space notes cover A, C, E, F, L, M, N and T; the dungeon engine covers D, G, I, K and X and the tower and dungeon halves of A and C).
2. **Manual rules**: "View needs a magical item" is confirmed (`437e`, the helm `[db]`, and `[4a]` under 4) and so is "Negate needs a particular item" (`NegateTime`, the strange coin). So is "Quit only on Earth outdoors" (ported; `cmd_Q` also demands that the player is on foot). Not traced: "Cast only in dungeons and towers" (see the combat note).
3. **Spell, weapon and armour tables** (`5ab1`, `6999`, `330c`, `29d2`) are subroutines used by several handlers and are not named; `361c` (clears the picked-up cell), `2028` (digit key), `2052` (pay gold) and `29d2` (the map drawing of `V`) are read and ported (track B, talk, host).
4. **`cmd_Z` layout**: closed (#229), see [status screen](#status-screen-4568).
5. The `Extras` PDFs have no extractable text for the two maps (images only); the manual text alone was used.
