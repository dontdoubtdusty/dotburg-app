# Dotburg: Plan

**One home per fact.** `vision.md` holds the design, `systems.md` how each system works, `CLAUDE.md` the rules. This doc holds, for open steps only, the build sketch and the checks. When a step is built, cut it down to what later steps need.

---

## 1. Next steps, in order

**No scope creep (owner, 2026-11-14).** The next few sessions build the major features already planned below, in order. A new idea that comes up mid-session goes to the mechanics page as an idea and is mentioned to the owner, not built, unless the owner explicitly says to build it now.

**Session cycle (owner, 2026-11-15).** Work runs in three kinds of session, each with one job:
- **Build:** one planned feature, to "works and is visible". Run the checks (section 3), bump minor, commit. No polish. Anything noticed along the way goes on a "noticed" list in the session log row, not into the code.
- **Hone:** the feature just built, after the owner has watched it run in the real app for a while. Work only from a hone list written at the start of the session (the noticed list plus what the owner saw). Patch bumps. Anything that adds a mechanic goes to the mechanics page.
- **Bug and health:** after every third build. Long soaks with the stress flags, an old save loaded, `crash.txt` and the chronicle read for oddities, frame rate checked, the known stand-ins cleared. Nothing new is added.
- Rule: a bug fix never carries a new mechanic. If a fix needs a design change, that change becomes a planned step here.
- Rough split: 40% build, 35% hone, 25% bugs. Builds since the last bug session: 1 (0.95.0, inspect a dot-man; bug and health session done 2026-12-04, 0.94.2 to 0.94.3; count resets after each bug session).

**Refocus (owner, 2026-11-29; see `vision.md`, The player).** Finish and hone, no new systems; the depth goes to the picture, inspection and overview panels, not to the Messenger. No more tooling sessions (wiki, updater, bench) until step 5, unless a step needs one.

1. **Inspect a dot-man**: built in 0.95.0 (mock-up B, picks in `decisions.md`, how it works in `systems.md`). Next: a hone session after the owner has used it, from the noticed list in the session log row 20.
2. **Overview panels**: the town's people, food, health and relations over time, true numbers.
3. **Rethink the Messenger**: mock up two or three news frames (plain feed plus chronicle; news on the picture; a much smaller MSN) for the owner to choose; then build the choice. The leaders-on-show and council hone items (gold toast, commune speaker toasts, Today length, council accuracy in the tips) are settled by this step, not honed separately. Also settled here: toasts stacking over the picture (six covered a third of the town in a 0.94.3 shot).
4. **Bigger town and the picture pass**: settle the size, scale and window fit with the owner, then build; the picture shows more of the depth. The picture pass (owner asked for graphics that keep the dot look, 2026-12-04; first item, readable dot-men, done in 0.94.4) goes with it, since a bigger map changes the tiles these draw on. In order of value for the cost, all display only (they draw what the sim already knows, no new mechanic):
   - **House signs** (ideas on the mechanics page, to Dot-men): herbs on the door of a house with someone sick, a black ribbon after a death, a washing line for a new dotlet, no chimney smoke from an empty pantry. Today an outbreak is invisible: the sick stay home.
   - **Every house its own**: a fixed variation per lot from `Hash` (door side, window layout, flower box, fence corner) instead of one sprite with a roof colour.
   - **Worn paths** (idea on the mechanics page, Dot-men to Land): roads and grass darken where dot-men walk most, built up over days from real footsteps, cached like the scenery (`baseKey`).
   - **Readable fires**: more flame colours, a smoke column, a glow on neighbouring lots at night; a burning market was hard to find in a 0.94.3 `--fire` shot.
   - Compare each before and after with `--shot --seed N` (same town every run, 0.94.4), by day, at night and in snow, at true size.
5. **First release to friends** (`Release Dotburg.bat`, publish only when the owner says).

Parked: the realm (`vision.md`, A larger world; ideas on the mechanics page).

## 2. Patterns to follow

- **Timed odds** go through `OncePer(days)` or `Odds(perDay)`, never a raw per-check `Chance() < x`. One-off branches stay `Chance()`.
- **Per-dot habits** that must survive a reload come from `Trait01(w.Id, salt)` with a new salt, not from `Rng`.
- **New saved fields** go in `Storage.SaveData` with a default, so older saves still load. Events in progress are not saved; only lasting results.
- **Crier and chronicle:** `Say` for the crier; a line is chronicled if it matches `Major` in `Sim.cs`, or call `Note` directly.
- **Tests never touch the real save:** `--shot` never saves; anything longer uses `DOTBURG_DIR`.

## 3. Checks after a change

1. `dotnet build -c Release`: no errors, no new warnings.
2. `bin\Release\net10.0\Dotburg.exe --soak 60000 --units 400 --ill`: read `soak.txt` (town line, chronicle, illness table, traits table) for anything implausible.
3. A `--shot` of the feature (`--sick`, `--gov`, `--wx`, `--fest`, `--hover` as fits) and look at it.
4. Raise `Version` (minor for a feature, patch for a tweak, see `versioning.md`); run `Build Dotburg.bat` (app closed).
