# M2 spike: MonoGame DesktopGL on .NET 11 (#150)

Findings from a throwaway project kept outside the solution (never committed). It was built and run on
Windows 11 x64 with SDK 11.0.100 and runtime 11.0.0 (2026-11-26). Decision it informs:
[U1-08](../decisions/epics.md#rules-for-every-epic); background: [enhancements.md section 1](../enhancements.md#1-cross-platform).

## Verdict

**Go for MonoGame DesktopGL.** No blocker was found on win-x64. Raylib-cs stays the documented fallback;
it was not needed and was not built. Linux and macOS binaries were cross-published but **not run** (see
[Left for the owner](#left-for-the-owner-to-test-manually)). Three things need small host code: a native
library preload for single-file, a scancode poll for the key left of `1`, and our own 4:3 scale maths.

## Versions

| Package | Version | Notes |
|---|---|---|
| `MonoGame.Framework.DesktopGL` | **3.8.6.1** (latest stable) | Ships `lib/net8.0` only. Restores and builds under `net11.0` with no warning. |
| `MonoGame.Library.SDL` (transitive) | 2.32.10.2 | SDL2. Natives for win-x64/arm64, linux-x64/arm64 and one universal `osx`. |
| `MonoGame.Library.OpenAL` (transitive) | 1.24.3.4 | OpenAL Soft. Same RID coverage. |

With `TreatWarningsAsErrors=true`, `AnalysisMode=All` and `EnforceCodeStyleInBuild=true` the package itself
produced no diagnostics. The only errors came from the spike's own code (CA1303 literals, CA1031 broad
catch, CA2213 undisposed fields, CA2101 and CA5392 on P/Invokes); production host code should satisfy
them, not suppress them. No content pipeline package is needed.

## Single-file publish

Flags used for every RID in this spike (trimming off; the release publish has since been trimmed and compressed, about 15 MB, see [coding standards](../coding-standards.md)):

```powershell
dotnet publish -c Release -r <rid> --self-contained `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

| RID | Publish from Windows | Size | Runs |
|---|---|---|---|
| `win-x64` | OK | 84 MB | **Yes**, with the preload below |
| `linux-x64` | OK | 83 MB | Not run |
| `osx-arm64` | OK | 92 MB | Not run |
| `osx-x64` | OK | 86 MB | Not run |

The Linux and macOS bundles contain their natives (`libSDL2-2.0.so.0` and `libopenal.so`, or
`libSDL2-2.0.0.dylib` and `libopenal.dylib`; found by string search in the file). Compression
(`EnableCompressionInSingleFile`) was not tried here (added in #309).

### The known pitfall is real

Without a workaround the win-x64 exe dies at start-up with `Failed to load library: SDL2.dll` from
`FuncLoader.LoadLibraryExt`. MonoGame probes `AppContext.BaseDirectory` (`x64/`, `runtimes/<rid>/native/`,
the directory itself) and finally the bare name via `LoadLibraryW`/`dlopen`. In a self-extracting bundle the
natives land in the extraction directory (`%TEMP%\.net\<app>\<hash>\`, or `DOTNET_BUNDLE_EXTRACT_BASE_DIR`),
not beside the exe, so every probe misses. Only .NET's own `DllImport` probing knows that directory.

**Working fix (verified on win-x64):** before touching any MonoGame type, load the natives through .NET's
resolver so they are already in the process; `LoadLibraryW("SDL2.dll")` then returns the loaded module.

```csharp
var asm = typeof(Program).Assembly;
foreach (var name in new[] { "SDL2.dll", "openal.dll" })   // win-x64
    NativeLibrary.TryLoad(name, asm, searchPath: null, out _);
```

Use `libSDL2-2.0.so.0` and `libopenal.so` on Linux, `libSDL2-2.0.0.dylib` and `libopenal.dylib` on macOS (the
names `FuncLoader` asks for). The preload is **unverified on Linux and macOS**. OpenAL is an ordinary
`DllImport("openal")`, so it probably does not need the preload; it was preloaded anyway and not tested
without. SDL2 does need it.

With the preload, the win-x64 single file started from a different working directory, opened a window on
OpenGL (AMD Radeon 780M), created a `DynamicSoundEffectInstance`, and exited cleanly after 2 s. Fallback if the
preload proves fragile: drop `IncludeNativeLibrariesForSelfExtract` and ship the natives beside the exe (no
longer one file).

## Keyboard

Sources: MonoGame v3.8.6.1 `SDLGamePlatform.cs` and `KeyboardUtil.SDL.cs`; behaviour confirmed by injecting
key events (`keybd_event`) into the running exe.

- **Repeat:** `Window.KeyDown` and `Window.TextInput` are raised for every SDL `KEYDOWN`, **including OS
  auto-repeats**; MonoGame never checks `Keysym.repeat`. A held `A` raised one `KeyDown A` and one
  `TextInput 'a'` per repeat. `Keyboard.GetState()` shows the key as held and cannot tell a repeat from a new
  press, so a host that wants first-press only must edge-detect itself.
- **TextInput:** SDL text events carry the layout-translated character; MonoGame also raises `TextInput` for
  control characters from `KeyDown`. The `Key` on its args is derived from the character, not a scancode.
- **Key left of `1` (`SDL_SCANCODE_GRAVE`, 53):** `Keys` is mapped from the **keycode**
  (`KeyboardUtil.ToXna(Sym)`), not the scancode. On a US/AU layout that key gives keycode 96 and
  `Keys.OemTilde` (verified). On DE, FR and similar layouts the same physical key gives another keycode (for
  example `^`), which is not in MonoGame's map and becomes `Keys.None` (from the source, not run on those
  layouts). So `OemTilde` is **not** layout-independent, which matters for [U1-11](../decisions/launcher.md).
- **Reachable anyway:** P/Invoke `SDL_GetKeyboardState` from the bundled SDL2 and read byte 53. Verified: it
  went down and up with the physical key (injected scancode `0x29`). Poll it each `Update`. A press and
  release inside one event pump would be missed, which at a 15 ms tick is not a realistic tap;
  `SDL_AddEventWatch` would catch it if it ever matters. Only a US/AU layout was tested.

## Audio: `DynamicSoundEffectInstance`

The spike played a 44.1 kHz 16-bit mono square wave in 20 ms (882-sample) buffers, two queued at start.

- `BufferNeeded` is raised from the game loop (about once per 15 ms tick) whenever fewer than 3 buffers are
  pending; steady state held 2 pending (about 40 ms queued).
- Latency is therefore the queued audio (buffer length times pending count) plus OpenAL's output buffer. It
  was not measured end to end; only the queue behaviour was observed.
- **Approach for the PC-speaker pulse queue:** keep one instance playing; in `BufferNeeded` render the next
  chunk of the pulse queue (frequency and duration items) into PCM, padding silence when empty. Use short
  chunks (5 to 10 ms) with 3 to 4 queued for roughly 20 to 40 ms latency. Carry the square-wave phase
  across chunks to avoid clicks. Generation is cheap and stays on the game thread.
- The first `BufferNeeded` arrived about 0.9 s after launch (window, GL and OpenAL start-up), so create the
  instance at load, not at the first beep.
- Exit with audio playing was clean.

## `SDL_ShowSimpleMessageBox`

Works through a plain `DllImport("SDL2")` against the bundled library. .NET resolves it from the extraction
directory, so no preload is needed for this call.

```csharp
[DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
static extern int SDL_ShowSimpleMessageBox(
    uint flags,
    [MarshalAs(UnmanagedType.LPUTF8Str)] string title,
    [MarshalAs(UnmanagedType.LPUTF8Str)] string message,
    IntPtr window);
```

Verified on win-x64 (spike used default marshalling): `SDL_MESSAGEBOX_ERROR` (0x10) with a null parent, called
after the game had exited; the dialog appeared and the call returned 0 when closed. SDL documents it as
usable before `SDL_Init`, so it suits a "game files not found" error before any window exists. Use UTF-8
marshalling on all OSes. Not verified on Linux (needs a display; SDL falls back to zenity/kdialog or stderr)
or macOS.

## Integer-scaled 4:3 point-sampled blit

Verified: copy the 320x200 frame (as RGBA) into a `Texture2D`, draw it to a 320x200 render target, then draw
that to the back buffer with `SpriteBatch.Begin(samplerState: SamplerState.PointClamp)` and a destination
rectangle. The result is crisp, with no filtering.

The DOS image is shown 4:3, so the displayed height is 1.2 times the pixel height. The spike used
`scale = min(width / 320, height / 200)` with a destination of `320 * scale` by `320 * scale * 3 / 4` and
overflowed a 700 px window by 20 px; the correct limit is `min(width / 320, height / 240)` with a destination
of `320 * scale` by `240 * scale`, centred. With `240 * scale` rows each map to `1.2 * scale` pixels, which is
an integer only when `scale` is a multiple of 5, so some rows are one pixel taller. Whether to accept that or
keep strict `200 * scale` (5:3, wrong aspect) is a design point for
[#151](https://github.com/PureKrome/WorldDomination.Ultima/issues/151) and the owner, to compare against the
current WinForms host.

## Left for the owner to test manually

Run the published single file for each RID on real hardware with a display and sound, and record pass or fail:

1. **linux-x64:** it starts with no `Failed to load library`; a window opens; a tone plays; the system
   libraries (X11 or Wayland, OpenGL) are present on the target distro.
2. **osx-arm64** (Apple Silicon): the same checks. The binary is unsigned, so Gatekeeper blocks the first
   run; allow it in System Settings or `xattr -d com.apple.quarantine`. The universal
   `libSDL2-2.0.0.dylib` and OpenGL (deprecated but present) must load.
3. **osx-x64:** only if an Intel Mac is available.
4. **Keys on DE and FR layouts:** `Keys.OemTilde` does not fire for the key left of `1`, while the scancode 53
   poll does. Also confirm auto-repeat on `KeyDown` and `TextInput`.
5. **Message box** on Linux (with and without zenity) and macOS.
6. **Audio:** a held tone is clean on all three OSes, with no underruns (try a low-power laptop).
7. **Preload names** for Linux and macOS, and whether OpenAL needs the preload at all.

## Blockers for #151 to #157

None found. Carry these into the work:

- Add the native preload at program entry, before any MonoGame type.
- Use the scancode poll for the overlay key, not `Keys.OemTilde` (U1-11).
- `KeyDown` is not first-press only; edge-detect.
- Decide the 4:3 scale rule above.
- Cross-publish from Windows works for all four RIDs, so one CI leg can build them; running them needs native
  Linux and macOS runners.
- Raylib-cs (latest stable 8.1.0 on NuGet) is the fallback and was not tried.
