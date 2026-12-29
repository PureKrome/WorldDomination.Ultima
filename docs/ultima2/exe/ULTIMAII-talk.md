# ULTIMAII.EXE: talk, shops, pubs and clues (U2-D2, #212)

Status: **decoded and ported in `WorldDomination.Ultima.Two.Domain.Talk`**, complete. The "Time Lords" named in the early issue text have no evidence anywhere and were closed by the owner (see [the Time Lords](#the-time-lords)).
Companion to [ULTIMAII-commands.md](ULTIMAII-commands.md) (the `T` row), [ULTIMAII-overworld.md](ULTIMAII-overworld.md) (maps and the `TLK` load) and
[ULTIMAII-state.md](ULTIMAII-state.md) (variables). Code addresses are `1000:xxxx` (`CS`); variables are `DS:xxxx` (`[xx]`). Every rule below was read from the
local Ghidra listing and the EXE bytes; the file contents quoted (never committed) were read only to check the format against the shipped game.

Inline text is printed by `CALL 4fdf` ([the convention](ULTIMAII.EXE.md#inline-strings-call-4fdf)); the text address below is the first character after the call
(the `-ListText` address). `0x0d` and `0x8d` both start a new line (`5003` masks bit 7), written `\n` here. Text tables that are not inline are read with a `CS:` override.

## Which handler is which

`T` (`cmd_T_transact`, `4050`) is the only command that talks. It prints `TRANSACT-` (`4053`), then:

| Step | Address | What it does |
|---|---|---|
| 1 | `2362` | Reads a direction: waits for a key; the four keys `[26e]` north, `[26f]` south, `[270]` east, `[271]` west set `[19]`/`[1a]` to the step (`23b9` `[1a]--`, `23c7` `[1a]++`, `23d4` `[19]++`, `23e1` `[19]--`) and print the direction word. The 16-bit counter `[1f]`/`[20]` runs out after 65,536 empty polls and the command ends through `0a30`. Any other key is ignored. |
| 2 | `23e6` | Target `[23]` = `[0] + [19]`, `[24]` = `[1] + [1a]` (whole bytes). Looks for a monster slot with a non-zero tile (`[DI+0x197]`) and the same x (`[DI+0x137]`) and y (`[DI+0x157]`); slots `0x1f` down to 1 (slot 0 is never tested); `DI` = the slot, 0 when none. |
| 3 | `4065`-`406b` | `[20]` = `DI`; prints a new line. |
| 4 | `406e`-`4073` | `[4a]` = 0 (a world map): prints `FUNNY, NO RESPONSE!` (`40a9`) and ends. |
| 5 | `4075`-`407a` | `DI` = 0 (nobody there): **shop path** (below). `DI` != 0: **person path** (below). |

Every normal end is `JMP 0a33` (new line, clear `[22]` and `[20]`); the not-enough-gold abort and the direction time-out end through `0a30` (the same after `5c95`, a screen refresh
that is the host's).

### Shop path (nobody in the target cell)

1. `50b3` reads the tile at `[23]`,`[24]` (`[472] + [24]*64 + [23]`). Sign set (tile `0x80` or above) or tile `0x7c` (the counter) continues; anything else prints `FUNNY, NO RESPONSE!`.
2. `[23]` += `[19]`, `[24]` += `[1a]` (one more step the same way; whole bytes) and the tile there must be `0x68` (the shopkeeper); otherwise `FUNNY, NO RESPONSE!` (`409f-40a3`).
3. `1590` picks the shop from the **player's** position (`[0]`, `[1]`) and the map `[4a]`: x below `0x20` is west, y below `0x20` is north.

| Quadrant (player) | `[4a]` = 2 (town) | `[4a]` not 2 (village, castle, tower, dungeon) |
|---|---|---|
| north-west (`15ba`) | weapons `1e4f` | hint seller `1ae0` |
| south-west (`15d6`) | pub `15e4` | wizard (spells) `19af` |
| north-east (`15ac`) | armour `1d1d` | food `1799` |
| south-east (`15c8`) | transport `1f75` | cleric (spells) `1841` |

The quadrant test reads `[0]` then `[1]` against `0x20` (`1594`, `1598`, `15a2`).

### Person path (a monster slot `DI` is there)

1. Object byte `[DI+0x1d7]` of `0x80` or above: **TLK talk** `4209`.
2. Otherwise the tile `[DI+0x197]` (`40cc`-`4206`): `0x6c` raises hit points (`4249`); `0x60` guard, `0x64` jester, `0x68` merchant, `0xf0` fighter, `0xf4` cleric, `0xf8` wizard,
   `0xfc` thief each print one fixed text and end; anything else prints `FUNNY, NO RESPONSE!`.

## Common helpers

| Address | Name | What it does |
|---|---|---|
| `2028` | `read_digit` | Waits for a key `0`-`9` (other keys are ignored and polled again), echoes the digit and a new line, returns the digit; the zero flag is set for `0`. |
| `2052` | `pay_gold` | Subtracts the BCD amount `[27]:[28]` from gold `[58]:[59]` with `SBB`/`DAS` per byte (borrow carried up). No borrow out of `[58]`: returns (`AL` = 0). Borrow: adds the amount back (`ADC`/`DAA`), pops its return address, prints `YOU DONT HAVE THAT MUCH!` (`208b`) and **ends the whole command** through `0a30`. A zero amount always succeeds. |
| `20ab` | `shop_price` | Price of item `n` (`AL`) into `[27]:[28]` (BCD, 4 digits). `k = n + 8 - bits`, where `bits` is the bit length (at least 1) of the binary byte sum `[50] + [4e]` (Intelligence + Charisma, **not** decimal-adjusted, carry dropped by the `CLC` at `20d0`). The price starts at 4 with a previous value of 4 (`[28]`, `[2a]`) and `k` times `(cur, prev) = (cur + prev, cur)` with `ADC`/`DAA` (`20eb`-`211f`), so the price is `4 * Fib(k + 2)` mod 10,000. The loop is a do-while: `k` = 0 would run 65,536 times, but every caller passes `n` of 1 or more, so `k` is at least 1. |
| `51a5` | `print_bcd_pair` | Prints `AL` then `DI` as four digits through `53b5` (two digits per byte, no zero suppression), so a price of 12 is `0012`. |
| `508c` | `print_table_string` | Prints entry `AL` of the table at `CS:4c60` ([names](#names-used-by-the-shops)). |
| `155d` | `print_cs_string` | `SI` = n (1-based), `DI` = `[27]` or the `DI` the caller set, `ES` = `CS`: skips to the n-th NUL from `DI` and prints the string after it (`1564`-`1580`). Callers set `DI` = 0 and `[27]` = the table address; the tables start with a NUL sentinel, so `SI` = index + 1 prints entry `index`. |
| `154e` | `print_talk_string` | The same with `ES` = `DS` and `DI` = `[476]` (the `TLK` buffer), `SI` = `AL`. |

## TLK files

- Name: `TLK` + `X` or `G` + `'0'+[49]` + `'0'+[4a]`, the same patching as `MAP`/`MON` (`22d5`-`22f1`; [ULTIMAII-overworld.md](ULTIMAII-overworld.md)). Read once on entering a village, town or castle (`3439`-`343c`); first `0x100` bytes to `[476]`.
- Shape (read from the shipped files; sizes 256 or 384 bytes, only the first `0x100` matter): byte 0 is `0`, then zero-terminated strings, then zero fill. String **n** is the n-th string after
  that leading NUL (`154e`), so it is `[DI+0x1d7] - 0x80` for an NPC; `0x81` is the first string.
- The shipped monster files (`MONX##`, `MONG##`) use objects `0x81`-`0x85` only (`0x85` in `MONX23` and `MONX33`, whose `TLK` files have five strings); every `TLK` file has at least as many strings as its map has objects.
- `0x80` (n = 0) is not valid: `SI` = 0 wraps to `0xffff` at `156e`, so the scan walks the whole data segment. An n past the last string walks off the zero-filled tail the same way, and a string that has no
  terminator inside the `0x100` bytes would run into the bytes after the buffer. The port refuses all three (port decision, [D18](../bugs_and_differences.md#deliberate-port-differences)).
- After the text, `4211`-`421d` spend three rounds of `delay_loop` (host), then `4225`-`4246`: if `[6d]` = 9 and `[4a]` = 3 and the object byte is `0x81`, `[6c]` = 1 (the quest flag; the shipped
  `TLKG93` first string is Father Antos' blessing, and `cmd_O` at `3d17` reads the flag: `EARN THE RING!` / `THE RING IS YOURS!`). **The state doc credited `U` (`4243`); `4243` is inside `T`** (`U` starts at `42f1`).

## Fixed person texts

| Tile | Text (address) |
|---|---|
| `0x60` | `A GUARD SAYS:\nPAY YOUR TAXES!` (`40e3`) |
| `0x64` | `A JESTER SINGS:\nHO HO HO!` (`410b`) |
| `0x68` | `A MERCHANT SAYS:\nWILL YOU BUY MY APPLES?` (`412f`) |
| `0xf0` | `A FIGHTER SAYS:\nUGH, ME TOUGH!` (`4162`) |
| `0xf4` | `A CLERIC SAYS:\nBELIEVE!` (`418b`) |
| `0xf8` | `A WIZARD SAYS:\nHEX-E-POO-HEX-ON-YOU!` (`41ad`) |
| `0xfc` | `A THIEF SAYS:\nPSST, WANNA BUY A WATCH?` (`41dc`) |

### Tile `0x6c`: hit points for 50 gold (`4249`-`42ee`)

Prints `WELCOME MY CHILD ` (`424d`), the player name (`507a`), `\nFIRST MY 50 G.P. TRIBUTE!\n` (`4265`), pays 50 gold (`[27]` = 0, `[28]` = `0x50`; abort when short), prints `AND FOR IT I RAISE THEE ` (`4291`),
then picks `[1f]` from the high hit-point byte `[51]`: below `0x50` is 3, below `0x75` is 2, below `0x99` is 1, otherwise 0 (`42aa`-`42d3`). Prints `[1f]` and `00` as four digits (`0300`) and adds `[1f]` to `[51]` (`ADC`/`DAA`).
At most `0x74 + 2`, `0x4f + 3` or `0x98 + 1`: it cannot overflow.

## Shops

All shops: the menu text, then `read_digit`; `shop_price` fills `[27]:[28]`; the price is printed with `51a5`; the answer key is read with `4f4d` (`AH` = `0xff`; `a`-`z` already upper-cased by `4fd3`-`4fdb`) and anything but `Y` (`0x59`) declines.

### Pub (`15e4`, town south-west)

`WELCOME TO THE PUB!\n1-BUY, 2-TIP --- ` (`15e8`), digit:

- **1 BUY**: price `[27]` = 0, `[28]` = 5 (5 gold, `1624`), paid at `1627`; `HERE, HAVE A STRONG ONE!\n` (`162d`); then `1647`: `random_byte` (`5217`), `AND AL,3`, **`MOV AL,1`** overwrites it, so `[25]` = 1 always (`164c`); prints `THE BARKEEP SAYS:\n` (`168d`) and the gossip entry `[25]` (below). The roll is computed and thrown away, so a purchase always gets gossip 1, `ISN'T THIS A GREAT GAME?`. The intended rule is not in the evidence, so the port keeps it and has no switch ([bugs row 15](../bugs_and_differences.md)).
- **2 TIP**: `TIP HOW MUCH? ` (`1655`), `read_digit` d; `[25]` = d, tip d gold (`[28]` = d, `[27]` = 0; abort when short). `random_byte` then `50d8` turns the byte into -1 / 0 / +1 (zero, positive as signed byte, negative); `[25]` = d + that, and **if the unsigned result is 10 or more it becomes 0** (`1680-1684`; so d = 0 with -1 gives 0xff, d = 9 with +1 gives 10; both become 0). Then the barkeep line.
- Any other digit (0, 3-9): ends.

Gossip table `CS:16bc` (a NUL, then ten strings, `155d` with `SI` = `[25]` + 1): 0 `CAUGH...`, 1 `ISN'T THIS A GREAT GAME?`, 2 `HHMMM...`, 3 `SOME FIGHTERS WEAR MAGIC HELMS!`, 4 `AVIATORS USE SKULL KEYS!`,
5 `SAYLORS WEAR BLUE TASSLES!`, 6 `MAGES CARRY WANDS OR STAFFS!`, 7 `GUARDS CARRY KEYS!`, 8 `ANKHS OPEN SPACE!`, 9 `PLANES NEED BRASS BUTTONS!` (`16bd`-`177e`).

### Hint seller (`1ae0`, north-west outside towns)

`TIME AND TRAVEL MADE ME WISE,\nPRECIOUS GOLD, A CLUE IT BUYS!HOW MUCH WILL YOU PAY *100?` (`1ae4`; there is no new line before `HOW`), `read_digit` d. `[1f]` = d, pays d hundred gold (`[27]` = d, `[28]` = 0; abort when short, d = 0 is free), then `155d` with `SI` = d + 1 and the table `CS:1b6a`.
The clue depends only on the digit, not on what was paid beyond it. Table (a NUL, then ten strings, `1b6b`-`1cee`):

0. `ASK ME NO QUESTIONS,\nI'LL TELL YOU NO LIES.`
1. `THE QUEEN IS THE KING\nAND THE KING IS A SPY.`
2. `THE EVIL MEN DO\nIS A HORRIBLE THING.`
3. `BUT DISPELLING MEANS\nTHAT YOU MUST HAVE THE RING.`
4. `JUST WHERE IT IS,\nI CANNOT SAY.`
5. `BUT I'LL TELL YOU RIGHT NOW,\nTHERE IS NO OTHER WAY.`
6. `I HEAR IN A TOWN\nWHERE THE WATER RUNS FREE.`
7. `THERE IS AN OLD MAN\nLIVING UNDER A TREE.`
8. `HE HAS NOT A NAME\nBUT HE DOES HAVE A CLUE`
9. `MAYHAPS IF YOU FIND HIM,\nHE'LL TELL IT TO YOU!`

### Food (`1799`, north-east outside towns)

`THE FOOD HERE COSTS ` (`179d`), `shop_price(3)`, price, `\nPER 100, WANT ONE? ` (`17c8`), key (not echoed). Not `Y`: `NO` (`17ec`), ends. `Y`: `YES,\nNO ONIONS AND TO GO PLEASE!\n` (`17f5`), pays (abort when short), then food hundreds `[53]` += 1 with
`ADC`/`DAA` (`181a-1821`; **`0x99` + 1 wraps to `0x00`**, the carry is dropped, [bugs row 16](../bugs_and_differences.md)), then `THANK YOU, COME AGAIN!` (`1827`).

### Cleric (`1841`, south-east outside towns)

Class `[47]` is not 1: the name and ` YOU ARE NOT A CLERIC!` (`184f`), ends. Cleric: `WELCOME ` (`186d`), then `SISTER ` (`188f`) when **`[46]` = 1** else `BROTHER ` (`1880`), the name, then
`\n1-LIGHT, 2-L.D., 3-L.U.,\n4-PASS 5-SURFACE, 6-PRAYER.\nYOUR INTEREST? ` (`189d`). `[46]` is the sex byte, which character creation stores as the typed letter `M` or `F` (`5751`), never 1, so the sister text is unreachable
for any record the game makes ([bugs row 17](../bugs_and_differences.md)). `read_digit` d: 0 or 7-9 prints `FOLLOW THE LIGHT, FRIEND!` (`18f2`) and ends. Else `[1f]` = d (spell index; 1 LIGHT, 2 DOWN LADDER, 3 UP LADDER, 4 PASSWALL,
5 SURFACE, 6 PRAYER), then `FIVE ` (`1915`), the spell name (`508c`, entry `d + 0x24`), `S FOR ` (`1927`), `shop_price(d)`, price, `\nYES, FRIEND? ` (`1945`), key. Not `Y`: `NO\nI'M SORRY, GOOD DAY.` (`1963`), ends.
`Y`: `YES,\nI WILL TAKE 5!` (`1981`), pays (abort when short), spell charges `[0xb6 + d]` += 5 (`ADC`/`DAA`, wraps at 100, [bugs row 16](../bugs_and_differences.md)).

### Wizard (`19af`, south-west outside towns)

The name, then class `[47]` not 2: ` YOU ARE NOT A WIZARD!` (`19bd`), ends. Wizard: ` MUSERREF OLDUM!\n1-LIGHT, 2-L.D., 3-L.U.,\n4-M.M., 5-BLINK, 6-KILL,\nBIR IKI UC...? ` (`19db`), `read_digit` d: 0 or 7-9 `\nUGURLA OLSUN!` (`1a3d`), ends.
Else `[1f]` = d, plus 3 when d >= 4 (`1a4f-1a54`: 4 MAGIC MISSILE (7), 5 BLINK (8), 6 KILL (9)); `FIVE ` (`1a5c`), spell name (entry `[1f] + 0x24`), `S FOR ` (`1a6e`), `shop_price([1f])`, price, `\nLUTFEN EVET? ` (`1a8c`), key.
Not `Y`: `NO!` (`1aaa`) then the leave text `\nUGURLA OLSUN!`. `Y`: `YES\n` (`1ab3`), pays (abort when short), `[0xb6 + [1f]]` += 5 (wraps), `GULE GULE!` (`1ad2`).

### Armour (`1d1d`, town north-east)

`     THE ARMOUR SHOPPE:\n1-CLOTH, 2-LEATHER, 3-CHAIN,\n4-PLATE, 5-REFLECT, 6-POWER,\nYOUR INTEREST? ` (`1d21`), `read_digit` d: 0 or 7-9 `THANKS FOR COMING BY...` (`1d92`), ends. Else `AH! YES! ` (`1db3`), the armour name (entry `d + 0x1d`),
`\nFOR YOU ONLY ` (`1dc9`), `shop_price(2 * d)`, price, `\nHOW 'BOUT IT? ` (`1df1`), key, **echoed with a new line** (`1e0c-1e11`). Not `Y`: `OH, WELL.` (`1e1e`). `Y`: pays (abort when short), `SOLD!` (`1e32`), armour count `[0x96 + d]` += 1 (`ADC`/`DAA`, wraps at 100).

### Weapons (`1e4f`, town north-west)

`  THE WEAPONS SHOPPE:\n1-DA, 2-MA, 3-AX, 4-BO,\n5-SW, 6-GR, 7-LI, 8-PH.\nYOUR INTEREST? ` (`1e53`), `read_digit` d: **0 or 9** `THANKS FOR COMING BY...` (`1eb8`), ends (the armour shop rejects 7 and above; here only 9 is rejected, and the menu lists 1-8). Else `AH! YES! A ` (`1ed9`), the weapon name
(entry `d + 0x13`), `\nFOR YOU ONLY ` (`1ef1`), `shop_price(d)`, price, `\nHOW 'BOUT IT? ` (`1f17`), key echoed with a new line. Not `Y`: `OH, WELL.` (`1f44`). `Y`: pays, `SOLD!` (`1f58`), weapon count `[0x76 + d]` += 1.
Digits 1-8 are DAGGER ... PHASER.

### Transport (`1f75`, town south-east)

`WELCOME, TO THE TRANSPORT\nSHOPPE. I SELL YOU HORSE ` (`1f79`), `shop_price(4)`, price, `\nGOLD, DEAL, OK? --- ` (`1fc3`), key echoed with a new line. Not `Y`: `\nO.K. BYE THEN...` (`1ff2`). `Y`: pays (abort when short),
`\nRIDE SWIFTLY!` (`200d`), **`[13]` = `0x22`** (`201c`), the horse avatar (owner decision 2026-12-22, [overworld doc](ULTIMAII-overworld.md#blockers-recorded) blocker 1). It sets the avatar even when the player is aboard something else; the price check does not depend on it.

## Names used by the shops

Entries of the table at `CS:4c60` (1-based; [state doc](ULTIMAII-state.md)): weapons 20 DAGGER, 21 MACE, 22 AXE, 23 BOW, 24 SWORD, 25 GREAT SWORD, 26 LIGHT SWORD, 27 PHASER; armour 30 CLOTH, 31 LEATHER, 32 CHAIN, 33 PLATE,
34 REFLECT, 35 POWER; spells 37 LIGHT, 38 DOWN LADDER, 39 UP LADDER, 40 PASSWALL, 41 SURFACE, 42 PRAYER, 43 MAGIC MISSILE, 44 BLINK, 45 KILL.

## All text tables with addresses

| Table | Address | Entries |
|---|---|---|
| Pub gossip | `CS:16bc` (NUL + 10 strings, `16bd`-`177e`) | 10 |
| Hint seller clues | `CS:1b6a` (NUL + 10 strings, `1b6b`-`1cee`) | 10 |
| Fixed person texts | `40e3`, `410b`, `412f`, `4162`, `418b`, `41ad`, `41dc` | 7 |
| Priest | `424d`, `4265`, `4291` | 3 |
| Pub | `15e8`, `162d`, `1655`, `168d` | 4 |
| Food | `179d`, `17c8`, `17ec`, `17f5`, `1827` | 5 |
| Cleric | `184f`, `186d`, `1880`, `188f`, `189d`, `18f2`, `1915`, `1927`, `1945`, `1963`, `1981` | 11 |
| Wizard | `19bd`, `19db`, `1a3d`, `1a5c`, `1a6e`, `1a8c`, `1aaa`, `1ab3`, `1ad2` | 9 |
| Hint seller | `1ae4` | 1 |
| Armour | `1d21`, `1d92`, `1db3`, `1dc9`, `1df1`, `1e1e`, `1e32` | 7 |
| Weapons | `1e53`, `1eb8`, `1ed9`, `1ef1`, `1f17`, `1f44`, `1f58` | 7 |
| Transport | `1f79`, `1fc3`, `1ff2`, `200d` | 4 |
| Shared | `208b` (`YOU DONT HAVE THAT MUCH!`), `40a9` (`FUNNY, NO RESPONSE!`), `4053` (`TRANSACT-`) | 3 |

## The Time Lords

**Closed: there is nothing to port.** The term first appeared in the agent-written text of issue #193 ("...shops, pubs, clues and the Time Lords") and was copied into #212, the roadmap and these docs. The owner did not introduce it and no original source uses it. The owner closed it as "no evidence" on 2026-12-21; it is no longer a blocker.

What was searched (read-only, on 2026-12-21):

- **The genuine `ULTIMAII.EXE`** (37,344 bytes), with the high bit stripped and unmasked, for `TIME LORD`, `LORD`, `LORDS`, `TIME`, `KEEPER`, `WISE`, `ELDER`, `GUARDIAN`, `ANCIENT`, `MASTER`, `SAGE`, `WHO`, `DOCTOR`, `CHRONO` and `RULER`. The only hits: `LORD BRITISH` (the credits, `01ed` and `02be`), `TIME ITSELF` (the intro story), `TIME AND TRAVEL MADE ME WISE` (the hint seller's first line), `NEGATE TIME` (`3bd1`) and a programming credit containing `MASTER`.
- **All 111 non-PDF files in the install** with the same words. The only data hits were a `MASTER` in `TLKX21` and a `SAGE` in `TLKX31` (the Sightless Sage), both unrelated.
- **All 19 `TLKX##`/`TLKG##` files**, dumped string by string. The people are jokes, cameos and Father Antos hints; none is a ruler, keeper or time-related being. The monster files use object bytes `0x81`-`0x85` only.
- **The shipped manual** (`Ultima_II_Manual.pdf`): `Lord British` only; its time-travel text says the time doors come from Mondain's defeat. The two map PDFs have no text layer.
- **The code**: the talk path has no branch keyed to a ruler or time lord; the only special rule is the `[6c]` quest flag above (object `0x81` in the castle of destination 9), whose first string is Father Antos. The era `[49]` is read for people only in the file name.

If the owner later points to a screen or NPC in the DOS game that this misses, it needs a DOSBox trace or screenshot first.

## Not settled

1. **Direction input** (`2362`) and the direction words it prints are shared with the other commands; the port takes a `Direction` and leaves the keyboard poll and the time-out to the host.
2. **Delays** (`4214-4221`, `TalkSession.PausesBeforeEnd`) and the screen refresh of `0a30` are the host's; `GameSession` does the pause.
3. The `[26e]`-`[271]` direction codes and the keyboard mapping are in the [overworld doc](ULTIMAII-overworld.md); not changed here.
4. The hit-point priest's tile `0x6c` and the guard, jester, merchant, fighter, cleric, wizard and thief tiles `0x60`-`0xfc` are named after their texts; the evidence has no other names for them.
