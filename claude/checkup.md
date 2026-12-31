# Dotburg app checkups

How to run one: `../../claude/checkup.md`. Speed numbers come from `Dotburg.exe --bench 1800` (Bench.cs: seed 1, 400
units pre-grown, 1800 frames after 60 warm-up, panels open, 60 fps cap, no save touched), run twice from
`bin\Release\net10.0` with `DOTBURG_DIR` set to a scratch folder; the second run is the one recorded (the first pays
for a cold disk). Measured on the owner's PC (the only target).

## Baseline (2026-12-31, 0.100.0, second run; the 2026-12-07 run, 0.97.3, in brackets)

| Number | Value |
|---|---|
| Code lines (`*.cs`, 61 files) | 18,774 (17,968 in 58 files: +806, +4%) |
| Biggest files | Food.cs 1119 (1119), Panels.cs 1086 (1222, -136), Politics.cs 862 (856), MessengerUi.cs 843 (843), Program.cs 734 |
| Resources folder | 6.5 MB (6.4) |
| Installed copy (`..\Dotburg Town`, Release, framework-dependent) | 10.8 MB (9.4; Dotburg Wiki.html 1.15, was 1.0; Dotburg.dll 0.97, was 0.86; the rest of the growth not traced) |
| Release zip (self-contained) | 36.9 MB, 0.99.5 (34.6, 0.94.0) |
| Compiler warnings (full Release build, scratch copy) | 0 (0) |
| Unused members, parameters, usings (dotnet format, IDE0051/52/60/05) | 0 (1, fixed) |
| Methods with no callers (name count over 978 names) | 0 (0) |
| Start-up errors (bench, two runs) | 0 (0) |
| Start-up to first frame | 868 ms (841); first run 1116 |
| Frame work, update + draw | avg 1.06 ms, p99 1.83 ms, worst 27.33 ms (1.08, 1.95, 27.89) |
| Frame interval | avg 16.68 ms, p99 17.04 ms, worst 31.63 ms (16.68, 16.72, 33.47) |
| Sim tick (bench town: 60 dot-men, 45 buildings, tier 2) | avg 0.30 ms, p99 8.80 ms, worst 24.48 ms (0.30, 7.66, 24.85) |
| Memory | working set 136 MB, managed heap 6.2 MB (144, 5.6) |
| GCs over 1800 frames | gen0 12, gen1 1, gen2 0 (same) |

This run's bench used a clean Release build of the same code in a scratch folder, processor load 7 to 9% before and after.

## Open list (ranked)
Empty. The council election crash found while testing the fixes (`Revote` told the winners from an empty list when nobody was
free for a seat) is fixed in 0.100.2, with a smoke check.

The eight items of 2026-12-31 are done in 0.100.1: marks keep who and when; a new leader keeps their age; one set of words
for the band and the page; marks grouped and a weak heart amber like its headline; no ring left between picture scenes; one
`TitleSquare` and one `ModalBack` (ten scenes pixel for pixel the same); ReadyToRun; `avatars.png` 1.51 to 0.92 MB.

ReadyToRun, `--bench 1800` twice each on published copies, second runs, without and with: start-up 859 and 725 ms; frame
work worst 28.45 and 8.40 ms, p99 1.79 and 1.48; sim tick worst 25.48 and 7.16 ms, p99 8.26 and 4.00; longest gap between
frames 32 and 44 ms (33 in both first runs: no gain there). Size 8.9 and 12.1 MB before the wiki page. It works on published
copies only, so a bench from `bin\` still shows the old tail.

Off the list: the four "Lately" tables (gone with hearsay, 0.99) and the update check's 10-minute timeout (Birb Engine now
gives the check 15 s and gives up a download that stalls for 30 s).

Checked and fine (2026-12-31): SMOKE PASS (seed 1), SHOTS PASS (`health-pointed` and `no-panels` looked at), CHAOS PASS
(seed 4242, 1 minute). 251,058 Health pages read over 6 towns: no exception, no raw text; seeds 1 and 2 give the same town
read or unread. One page read costs about 6 microseconds and 8 KB, every frame while the tab is open: small. A copy of the
real save played on 60,000 ticks: one age each, every should-be-0 line 0. No `async void`, no TODO, no secrets.
Not checked: pointing at a line with a real mouse, a city's speed (the bench town is tier 2), frame times with the Health
tab open.

## Log
| Date | Version | Parts | Fixed | Worst finding |
|---|---|---|---|---|
| 2026-11-29 | 0.94.1 | bloat, health, speed (first run; added `--bench`) | unused `sk` parameter of `ToolIcon` (MsnSkin.cs) | sim tick worst 26 to 29 ms (p99 8 ms) |
| 2026-11-29 | 0.94.1 | bloat, health, speed (second run, no code change since the first) | nothing to fix | unchanged: sim tick tail (p99 7.9 ms, worst 25 ms); one frame interval spike of 38.7 ms (29.5 before), single run, likely noise |
| 2026-12-07 | 0.97.3 | bloat, health, speed | unused `line` parameter of `Notes`, `BondsPage`, `HealthPage` (InspectUi.cs, OverviewUi.cs) | an unreadable save is overwritten by a fresh region within 30 s (reproduced; fixed the same day in 0.97.4 with the owner's yes: a copy and `load-error.txt` are kept and the chronicle says so; the silent failed save fixed in 0.97.5) |
| 2026-12-31 | 0.100.0 | bloat, health, speed; close read of HealthPage.cs, Health.cs and InspectUi.cs | nothing to fix at zero risk | the Health page forgets the attacker once a wound heals (119 of 119 marks); reported, not fixed |
| 2026-12-31 | 0.100.1 | the fixes from the list above | all eight | `Revote` crashes when nobody is free for a seat; fixed in 0.100.2 with the owner's yes |
