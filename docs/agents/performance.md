# Performance Review

Independent final check for changes that could slow the game, its startup or its memory use. Review the
squashed commit (`git show main..HEAD`) in the author's worktree and report pass or fail; never edit
it, never commit, never publish. This port must stay **faithful**: timing that the original program shows
the player (delays, animation pacing, sound lengths, the idle "Pass" counter) is behaviour, not a performance
problem, and is never "optimized". Speed work may only change how fast the host does the same thing.

## When it runs

Run it when the change touches the per-frame or per-turn path (rendering, `UltimaGame`, the router and input
loop, audio generation, `FrameLayout`/scaling), a Domain hot path (map or dungeon drawing, line of
sight, the RNG, object and monster loops), the loading of game files, startup, packaging size, or the test
suite's run time. A change to a table, text or docs skips it and says so in the issue comment.

## Checklist

1. **Measure, do not guess.** A claim of slower or faster needs a number: `Stopwatch` or
   `dotnet-counters`/`dotnet-trace` on a Release build, with the method and the machine stated. Take a
   baseline from `main` and compare, with several runs. Do not add a benchmarking package to
   the repository for one review (packages are central, [coding standards](../coding-standards.md#3-toolchain));
   a throwaway measurement in a test or script outside the repository is enough.
2. **Frame budget.** The host draws the game's own native frame (320 x 200 for Ultima I and, by the Ultima II
   evidence, for its CGA graphics and 40 x 25 text screens; check the original's mode for any other game)
   scaled to the window, whose size the player chooses. Per-frame work should stay far
   below one frame at 60 Hz (16.6 ms) on a modest machine, with no allocation growth. Flag per-frame
   allocations (LINQ, `string` building, boxing, closures, `new byte[]`) in code that runs every frame or
   every key press, and unbounded work done on the UI thread (file reads, JSON, sidecar writes, autosave).
3. **Hot paths.** Quadratic loops over the map, the objects or the dungeon grid; repeated parsing or
   decoding of data that never changes (decode once, keep the result); re-creating textures or buffers each frame.
4. **Startup and loading.** Reading the game files, inspecting them (`GameFileInspection`) and starting the
   window should not repeat work or read a file twice. Large files are read once, in one place.
5. **Audio.** Sample generation must not underrun or stutter, and queue handling stays as approved
   ([U1-13](../decisions/epics.md#rules-for-every-epic)).
6. **Memory and size.** Retained memory does not grow with play time (leaks through event handlers, caches
   without a bound, sidecar history). The single-file publish does not grow noticeably without a reason.
7. **Faithful timing untouched.** No change replaces an original delay or pacing with a faster or slower
   one, or makes the game run ahead of its DOS timing. A deviation is a human-approved entry in
   [bugs and differences](../bugs_and_differences.md).
8. **Test time.** The test suite and coverage gate still run in a reasonable time; no test sleeps for real
   time that a fake clock could replace.

## Report

One line first: `PASS`, `PASS with notes` or `FAIL`. Then, per finding: severity (`blocker`, `should fix`,
`note`), `file:line`, the measured or reasoned cost, and the smallest fix. Always include the numbers and
how you got them, and say which items you could not measure (for example "no GPU host"). A `blocker` is a
measured regression that makes the game stutter, or a change to faithful timing; the latter needs
`review:human`.
