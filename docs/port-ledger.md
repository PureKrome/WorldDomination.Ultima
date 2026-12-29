# Port ledger

One CSV per executable, one row per function in the Ghidra export. It records whether each
function has been ported, so nothing in the original EXE is missed.

| Column | Meaning |
|---|---|
| `address` | Function entry, `segment:offset` as in `functions.csv` |
| `size` | Bytes, from the export |
| `name` | Our name from the game's symbols file (`docs/ultimaN/symbols/`, [format](symbols.md)) if any, else Ghidra's `FUN_` name |
| `status` | One of the values below |
| `port` | Where the behaviour lives: `Type.Member` in the Domain, Presentation or Application project |
| `note` | What is missing, why it is not ported, or what blocks it |

| Status | Meaning |
|---|---|
| `unreviewed` | Nobody has compared it with the port yet |
| `ported` | Its game-visible behaviour is reproduced; `port` says where |
| `partial` | Some of it is ported; `note` says what is missing |
| `host` | DOS-specific (video memory, keyboard BIOS, PC speaker driver, exec, disk prompts); the host or .NET replaces it by design |
| `runtime` | Compiler C library or startup code; not ported |
| `unused` | Never called or jumped to (check the command table and function pointers first) |
| `todo` | Game behaviour that is not ported yet |
| `blocked` | Behaviour cannot be confirmed from DOS evidence; `note` says what is missing |

## Refreshing

```powershell
./scripts/Update-PortLedger.ps1 -Exe OUT.EXE
# apply review results (CSV: address,status,port,note)
./scripts/Update-PortLedger.ps1 -Exe OUT.EXE -Review work/port-ledger/OUT.EXE.review-1.csv
```

The script needs the local Ghidra export (`analysis/ghidra-out/`; for `ULTIMAII.EXE`,
`analysis/ultima2/ghidra-out/`; never committed). It adds new
functions as `unreviewed`, keeps the reviewed columns, and warns about rows whose address is no
longer a function. It also writes `work/port-ledger/<EXE>.evidence.csv` (gitignored): the code
and docs lines that cite an address inside each function. Treat these as leads, not proof.
