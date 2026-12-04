# Dotburg app checkups

How to run one: `../../claude/checkup.md`. Speed numbers come from `Dotburg.exe --bench 1800` (Bench.cs: seed 1, 400
units pre-grown, 1800 frames after 60 warm-up, panels open, 60 fps cap, no save touched), run twice from
`bin\Release\net10.0` with `DOTBURG_DIR` set to a scratch folder; the second run is the one recorded (the first pays
for a cold disk). Measured on the owner's PC (the only target).

## Baseline (2026-11-29, 0.94.1, second run)

| Number | Value |
|---|---|
| Code lines (`*.cs`, 53 files) | 16,612 |
| Biggest files | Panels.cs 1207, Food.cs 1110, Politics.cs 853, MessengerUi.cs 778, Region.cs 677 |
| Resources folder | 6.2 MB (avatar-photos 2.3, avatars.png 1.5, avatar-sheets 1.2, msn-emoticon-sheet.png 0.6, wiki-images 0.4) |
| Installed copy (`..\Dotburg Town`, Release, framework-dependent) | 8.8 MB (raylib 1.9, cimgui 1.4, rlImGui 1.1, Dotburg.dll 0.8) |
| Release zip (self-contained) | 34.6 MB |
| Compiler warnings (full Release build) | 0 |
| Unused members, parameters, usings (dotnet format, IDE0051/52/60/05) | 1 parameter, fixed |
| Methods with no callers (name count) | 0 |
| Start-up errors (bench and 20000-tick soak) | 0 |
| Start-up to first frame | 864 ms |
| Frame work, update + draw | avg 1.09 ms, p99 2.34 ms, worst 28.51 ms |
| Frame interval | avg 16.73 ms, p99 17.99 ms, worst 38.74 ms |
| Sim tick (bench town: 60 dot-men, 45 buildings, tier 2) | avg 0.30 ms, p99 7.86 ms, worst 25.28 ms |
| Memory | working set 140 MB, managed heap 4.7 MB |
| GCs over 1800 frames | gen0 12, gen1 1, gen2 0 |

## Open list (ranked)
1. Sim tick tail: profiled 2026-11-29 (bug session, temporary per-step timers, bench town headless, 20000 ticks).
   Cause: first-call JIT. Each step's worst tick is its first call (paint tick 10, 25 to 31 ms; food 7; hearsay 11;
   council 18; keepers 20; pals 25; events 818), which the 274-tick bench catches as its p99 and worst. Steady state
   after tick 2000: avg 0.07 ms, p99 0.37 ms; rare 4 to 8 ms ticks (a big food or events step), no link to GCs.
   The spikes fall in the first 3 s, under the 2.6 s sign-in screen. A ReadyToRun build halved them (worst in the
   first 300 ticks 25.8 to 14.8 ms, p99 13.9 to 7.2) at the cost of Dotburg.dll 0.8 to 2.2 MB; that is a
   build setting, so not changed. Proposal: leave it (one dropped frame at start-up). The bench will keep showing
   this tail; read its tick p99 and worst as start-up cost, not steady state.
2. Copy-paste: the glossy blue title-bar square is drawn the same way in `CaptionButton` (Panels.cs), `RestartButton`
   (Restart.cs) and `SpeakerButton` (Sounds.cs); one helper would do. Low risk, but it touches drawing code.
3. Copy-paste: the mood "Lately" table is built twice in Panels.cs (`MoodTip` and `MoodTipTrue`), and HelpUi.cs sets
   up the dark full-window backdrop twice (help window and zoom box).
4. `avatars.png` is 768x768 photos at 1.5 MB, loaded at start; check the size it is drawn at before shrinking it
   (a visible change, so the owner looks first).
5. Raykit `Updater` uses one 10-minute timeout for both the small release check and the download; a shorter one for
   the check would keep a stuck network from holding it. Shared code (raykit), affects every app.

## Log
| Date | Version | Parts | Fixed | Worst finding |
|---|---|---|---|---|
| 2026-11-29 | 0.94.1 | bloat, health, speed (first run; added `--bench`) | unused `sk` parameter of `ToolIcon` (MsnSkin.cs) | sim tick worst 26 to 29 ms (p99 8 ms) |
| 2026-11-29 | 0.94.1 | bloat, health, speed (second run, no code change since the first) | nothing to fix | unchanged: sim tick tail (p99 7.9 ms, worst 25 ms); one frame interval spike of 38.7 ms (29.5 before), single run, likely noise |
