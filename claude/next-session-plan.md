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
- Rough split: 40% build, 35% hone, 25% bugs. Builds since the last bug session: 3 (0.95.0, inspect a dot-man; 0.96.0, the page in the Messenger; 0.97.0, the town overview; bug and health session done 2026-12-04, 0.94.2 to 0.94.3; count resets after each bug session). **A bug and health session is due next.**
- **Version match (owner, 2026-12-05; procedure in `../dotburg/claude/version-match.md`):** every 5 app versions, patches included, compare the app with the dotburg mod and port the easy sim and picture features. Add 1 here with every version bump; at 5, say so at session start and list it at wrap-up. App versions since the last version match: 4 (first run 2026-12-05 at app 0.95.0, mod to 0.8.0; then 0.96.0, 0.96.1, 0.96.2, 0.97.0).

**Refocus (owner, 2026-11-29; see `vision.md`, The player).** Finish and hone, no new systems; the depth goes to the picture, inspection and overview panels, not to the Messenger. No more tooling sessions (wiki, updater, bench) until step 5, unless a step needs one.

1. **Inspect a dot-man**: built (0.95.0 the data and the ring, 0.96.0 the page in the Messenger, mock-up D; picks in `decisions.md`, how it works in `systems.md`). Next: the owner uses it in the real app, then a hone session from this list plus what the owner sees:
   - Done in 0.96.1: bonds crowding the story (owner picked separate quotas: newest 5 bond lines, the oldest bond goes before any milestone) and odd bond reasons (told from the holder side, own house is "home", praise clause reworded). Soak check: `bond lines N% (most in one story M, cap 5)`.
   - Check first, may be a bug: four `--shot` runs with the same flags (`--seed 3 --units 200 --ticks 20000 --inspect 12`) outlined a different building in one of them (2026-12-05). Five more runs on 0.96.0 all outlined the same house, so it did not reproduce.
   - The modal dim does not show in `--shot` pictures; now only the narrow-window fallback and the pick list are modal.
   - Done in 0.96.2: parent links (births save `Pa`/`Pb`; older dot-men have none).
   - Done in 0.96.2: **linked pages**, weblegends steps 1 to 3 (names on a page are links, story lines carry ids, the gone are remembered with a short page; `systems.md`). Step 4, shared events, stays parked with the realm. Left: links in `InspectSummary` ("Friends with X") and in council and leader story lines; a save written and read back with `Dead` and parents in it.
   - Not checked in 0.96.0: clicking live (shots use test flags), so the Contacts button, Esc, the tick box, switching dot-men with the page open, and a toast click closing the page are untried by hand.
2. **Overview panels**: built in 0.97.0 (the town overview, a page in the Messenger; `systems.md`, Town overview). Next: the bug and health session (three builds since the last), then a hone once the owner has used it. Not checked in 0.97.0: the chart hover tip and the ledger-title click live (shots use `--overview`). Noticed, for the bug session: a leader who dies in office is remembered as "Went while <title>", and a soldier who marched off as "Left for #war" (0.96.2 `Remember`; the record counts both right).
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
