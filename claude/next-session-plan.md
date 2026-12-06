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
- Rough split: 40% build, 35% hone, 25% bugs. Builds since the last bug session: 0 (bug and health session done 2026-12-06, 0.97.0 to 0.97.1; count resets after each bug session). Each bug session also measures CPU focused, unfocused and minimised (2026-12-06: 12.5%, 8.4% and 0.2% of one core; the sim keeps full pace minimised) and compares fixes with paired `--seed` soaks (the main soak is seeded from the clock without it).
- **Not readable by a click** (design interview requirement "readable by inspect", list made 2026-12-06, nothing built): dryness (`dryDays`, hidden and unsaved; the Dryness idea in `vision.md`); curfew and youth brigade (no panel names them); council accuracy (a councillor's row shows only traits; skill and the tells factor stay inside); how deep a food panic is (only the ledger words "Rationing" and "Bread queues"). Readable: war, plague, famine and hunger on the ledger's Troubles line, illness on the overview, feuds and bonds on the dot-man page. Settle with the owner which of these the overview or a page should show (a picture-pass or overview hone item, not a new system).
- **Noticed in the 0.97.1 bug session, for the owner (a design question, not built):** growth held back by food piles up in `Pool` and is spent all at once when food recovers (`Grow` loops while the pool lasts), so newcomers arrive in a wave (8 in one quarter day in the real save). 0.97.1 makes growth wait longer, so the pool gets bigger (seed 11, `--units 400`: 35 before, 124 after). Options: spend at most one step per tick, or cap the pool.
- **Version match (owner, 2026-12-05; procedure in `../dotburg/claude/version-match.md`):** every 5 app versions, patches included, compare the app with the dotburg mod and port the easy sim and picture features. Add 1 here with every version bump; at 5, say so at session start and list it at wrap-up. App versions since the last version match: 0 (runs: 2026-12-05 at app 0.95.0, mod to 0.8.0; 2026-12-06 at app 0.97.3, mod to 0.8.1).

**Refocus (owner, 2026-11-29; see `vision.md`, The player).** Finish and hone, no new systems; the depth goes to the picture, inspection and overview panels, not to the Messenger. No more tooling sessions (wiki, updater, bench) until step 5, unless a step needs one.

1. **Inspect a dot-man**: built (0.95.0 the data and the ring, 0.96.0 the page in the Messenger, mock-up D; picks in `decisions.md`, how it works in `systems.md`). Next: the owner uses it in the real app, then a hone session from this list plus what the owner sees:
   - Done in 0.96.1: bonds crowding the story (owner picked separate quotas: newest 5 bond lines, the oldest bond goes before any milestone) and odd bond reasons (told from the holder side, own house is "home", praise clause reworded). Soak check: `bond lines N% (most in one story M, cap 5)`.
   - Check first, may be a bug: four `--shot` runs with the same flags (`--seed 3 --units 200 --ticks 20000 --inspect 12`) outlined a different building in one of them (2026-12-05). Five more runs on 0.96.0 all outlined the same house, so it did not reproduce.
   - The modal dim does not show in `--shot` pictures; now only the narrow-window fallback and the pick list are modal.
   - Done in 0.96.2: parent links (births save `Pa`/`Pb`; older dot-men have none).
   - Done in 0.96.2: **linked pages**, weblegends steps 1 to 3 (names on a page are links, story lines carry ids, the gone are remembered with a short page; `systems.md`). Step 4, shared events, stays parked with the realm. Left: links in `InspectSummary` ("Friends with X") and in council and leader story lines; a save written and read back with `Dead` and parents in it.
   - **Keep the tab when switching dot-men** (owner, 2026-12-06): with a page open on Health (or any tab), clicking another dot-man shows the same tab for the new one, not General. Cause: `OpenInspect` and `OpenInspectId` in `InspectUi.cs` set `inspectTab = 0`; keep it when the page is already open, start on General only when it opens fresh. Check what a link to someone gone (short page) should show.
   - Not checked in 0.96.0: clicking live (shots use test flags), so the Contacts button, Esc, the tick box, switching dot-men with the page open, and a toast click closing the page are untried by hand.
2. **Overview panels**: built in 0.97.0 (the town overview, a page in the Messenger; `systems.md`, Town overview). Bug session done (0.97.1). Next: a hone once the owner has used it. Not checked in 0.97.0: the chart hover tip and the ledger-title click live (shots use `--overview`). Remembered endings, fixed in 0.97.1 with existing wording: a leader or former leader who dies of a cause reads "Died of a stroke" (former leaders used to read "Left <town>" and counted as leaving), a soldier "Went to the war". Done in 0.97.2 (owner's words): a leader killed outright by an assassin reads "Taken out / Taken down / Done in / Annihilated by <name or an assassin>" (`KillWord` in `Health.cs`; `--health` table `remembered as`).
3. **Rethink the Messenger**: each mock-up must pass the design interview's C8 (2026-12-06): a check-in shows what happened since I last looked within a minute, with no Messenger scrolling, also when the app simply ran in the background (today the Today window only opens after a Work offline catch-up); toasts and sounds only for major news. Mock up two or three news frames (plain feed plus chronicle; news on the picture; a much smaller MSN) for the owner to choose; then build the choice. The leaders-on-show and council hone items (gold toast, commune speaker toasts, Today length, council accuracy in the tips) are settled by this step, not honed separately. Also settled here: toasts stacking over the picture (six covered a third of the town in a 0.94.3 shot).
4. **Bigger town and the picture pass**: first settle the clash with the pitch (C4: the town lives in a corner of the screen), since a bigger map in a small window either shrinks the dot-men or crops the town; then settle the size, scale and window fit with the owner, then build; the picture shows more of the depth. The picture pass (owner asked for graphics that keep the dot look, 2026-12-04; first item, readable dot-men, done in 0.94.4) goes with it, since a bigger map changes the tiles these draw on. In order of value for the cost, all display only (they draw what the sim already knows, no new mechanic):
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
