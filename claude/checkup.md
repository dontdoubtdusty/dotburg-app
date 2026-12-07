# Dotburg app checkups

How to run one: `../../claude/checkup.md`. Speed numbers come from `Dotburg.exe --bench 1800` (Bench.cs: seed 1, 400
units pre-grown, 1800 frames after 60 warm-up, panels open, 60 fps cap, no save touched), run twice from
`bin\Release\net10.0` with `DOTBURG_DIR` set to a scratch folder; the second run is the one recorded (the first pays
for a cold disk). Measured on the owner's PC (the only target).

## Baseline (2026-12-07, 0.97.3, second run; the 2026-11-29 run, 0.94.1, in brackets)

| Number | Value |
|---|---|
| Code lines (`*.cs`, 58 files) | 17,968 (16,612 in 53 files: +1,356, +8%) |
| Biggest files | Panels.cs 1222 (1207), Food.cs 1119 (1110), Politics.cs 856 (853), MessengerUi.cs 843 (778, +65), Region.cs 680 (677) |
| Resources folder | 6.4 MB (6.2; wiki-images 0.4 to 0.6) |
| Installed copy (`..\Dotburg Town`, Release, framework-dependent) | 9.4 MB (8.8; Dotburg Wiki.html 1.0, Dotburg.dll 0.86) |
| Release zip (self-contained) | 34.6 MB (0.94.0; none made since) |
| Compiler warnings (full Release build, obj and bin cleared) | 0 (0) |
| Unused members, parameters, usings (dotnet format, IDE0051/52/60/05) | 1 parameter, fixed (1, fixed) |
| Methods with no callers (name count over 872 names) | 0 (0) |
| Start-up errors (bench, two runs) | 0 (0) |
| Start-up to first frame | 841 ms (864) |
| Frame work, update + draw | avg 1.08 ms, p99 1.95 ms, worst 27.89 ms (1.09, 2.34, 28.51) |
| Frame interval | avg 16.68 ms, p99 16.72 ms, worst 33.47 ms (16.73, 17.99, 38.74) |
| Sim tick (bench town: 60 dot-men, 45 buildings, tier 2) | avg 0.30 ms, p99 7.66 ms, worst 24.85 ms (0.30, 7.86, 25.28) |
| Memory | working set 144 MB, managed heap 5.6 MB (140, 4.7) |
| GCs over 1800 frames | gen0 12, gen1 1, gen2 0 (same) |

## Open list (ranked)
1. Sim tick tail: first-call JIT, unchanged since 2026-11-29 (profiled then: each step's worst tick is its first call;
   steady state p99 0.37 ms). ReadyToRun would halve it at +1.4 MB; a build setting, so not changed. Proposal: leave
   it, and read the bench's tick p99 and worst as start-up cost.
2. Copy-paste, grown: the mood and regard "Lately" table is now built four times in Panels.cs (`MoodTip`,
   `MoodTipTrue`, `SisterTip`, `SisterTipTrue`; two last run). The hearsay and true versions should merge when hearsay
   is phased out (owner, 2026-12-06), so do it then rather than now.
3. Copy-paste: the glossy blue title-bar square is drawn the same way in `CaptionButton` (Panels.cs 124), the button at
   Panels.cs 306, `RestartButton` (Restart.cs 24) and `SpeakerButton` (Sounds.cs); one helper would do. HelpUi.cs
   still sets up the dark full-window backdrop twice. Low risk, but drawing code.
4. `avatars.png` is 768x768 photos at 1.5 MB, loaded at start; check the size it is drawn at before shrinking it
   (a visible change, so the owner looks first).
5. Raykit `Updater` uses one 10-minute timeout for both the small release check and the download; a shorter one for
   the check would keep a stuck network from holding it. Shared code (raykit), affects every app.

Checked and fine (2026-12-07): no `async void`, no TODO or FIXME, no debug flags left on, the save is written to a
temp file and renamed. The other empty catches guard small best-effort files (offline pick, mute flag, skipped update,
crash file). `resources/avatar-sheets` (1.2 MB) is used by no code but is the kept source of the six cartoon cells
(file map) and is not shipped. Not done this run: a line-by-line read of the hot paths (frame work is level with
2026-11-29); the bench town is tier 2, so a city's cost is not in these numbers.

## Log
| Date | Version | Parts | Fixed | Worst finding |
|---|---|---|---|---|
| 2026-11-29 | 0.94.1 | bloat, health, speed (first run; added `--bench`) | unused `sk` parameter of `ToolIcon` (MsnSkin.cs) | sim tick worst 26 to 29 ms (p99 8 ms) |
| 2026-11-29 | 0.94.1 | bloat, health, speed (second run, no code change since the first) | nothing to fix | unchanged: sim tick tail (p99 7.9 ms, worst 25 ms); one frame interval spike of 38.7 ms (29.5 before), single run, likely noise |
| 2026-12-07 | 0.97.3 | bloat, health, speed | unused `line` parameter of `Notes`, `BondsPage`, `HealthPage` (InspectUi.cs, OverviewUi.cs) | an unreadable save is overwritten by a fresh region within 30 s (reproduced; fixed the same day in 0.97.4 with the owner's yes: a copy and `load-error.txt` are kept and the chronicle says so; the silent failed save fixed in 0.97.5) |
