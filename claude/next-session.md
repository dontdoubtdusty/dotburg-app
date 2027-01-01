# Next session: build the rest of "big moments" (rework, step 1)

**Built 2026-12-31 in 0.100.0: points 4, 5 and 6** (attack sentences, Health page, one age). Left: 1, 2 and 3 (pennant, headline,
story page), under version 0.102.0 (0.101.0 became the browser version). Who dealt a wound is now kept (`Cond.By`); where it happened still is not. The paired towns
of seeds 1 and 11 came out the same apart from the new words. A version match is due.

The owner said yes to building this (2026-12-31), in a new session. Why and what was rejected: the 2026-12-31 entry in
`decisions.md`. Look: `../birb-references/mockups/2026-12-31-dotburg-big-moments/index.html` (version B) and
`health.html` (version 2). Open both before starting; they are the spec for the layout.

## What to build
1. **Pennant**: a red pennant beside the building where it happened, with a pulsing outline round the lot, day and night.
   Stays until clicked, also across a save and restart. Several can stand at once.
2. **Headline** under the town picture: title in the owner's season-title patterns ("The End of Mayor Trygve"), then how,
   then who leads now ("Done in by Elinor Hazelthwaite. Alice Fernley is mayor now."). Biggest event first. Stays until clicked.
3. **Story page** in the side window, opened by either: what happened, why, what now (new leader, and the one grudge that
   matters most). Short. A "The full story" button, closed every time, opens the timeline, the family left behind and the
   other grudges. Names are links. No side facts that have nothing to do with the event (the owner on Abel: "TOO much information").
4. **Death and injury sentences**: weapon, how many blows, whether help came, never a list of body parts. "Knifed three
   times. Help came too late." / "Shot with a crossbow. Help came too late." / "Survived the knife, but the wound went bad.
   Dead three days later." The owner was shown these three and changed none.
5. **Health page**: version 2, the list with a figure. A state word and the biggest worry; what they can still do (only
   what is impaired); what is wrong, part by part; one line for belly and illness; the infection race as two bars. Pointing at
   a line lights its spot on the figure. A healthy dot-man gets "Healthy. Nothing wrong."
6. **Bug, same build**: leaders show two ages (Tamsin 62 and 72, Alice 52 and 42): `Walker.Born` against `Body.Born`
   (`StartAge` in `EnsureBody`). Pick one source, and add a check. "Body: Well" above a list of ailments goes with the new page.

Which events get a pennant (Claude's proposal, shown to the owner, no objection): a leader's death or fall, war, plague,
famine, a major fire or flood. Nothing smaller, or it stops being noticed. Events other than murders start with a shorter page.

## Not in this build
Bodies for every dot-man (an idea on the mechanics page), the vigil, the replay, "since you last looked", house signs,
Messenger 3b and 3c, the bigger map. After this build the owner lives with it for a few days first.

## Known before starting
- **Where it happened is not saved.** `Attempt` / `Assassination` / `Murdered` (`Health.cs`, `Politics.cs`) know the walker but
  not the lot: take it at the moment of the attack. The mock-up guessed Trygve's home.
- **The killer's story is lost** once they leave: `Dead` keeps name, date and ending, not the story lines or bonds. Collect
  the story page's facts when the event happens and save them with it.
- Wounds do not keep who dealt them (`Cond.Why` is only "an attempt on their life"); the Health page names the attacker.
- `Record` (`Record.cs`) already keeps true lines with a kind and links; start there.
- New saved fields go in `Storage.SaveData` with a default, so old saves load. An old save starts with no pennants.
- "What they can still do": walking slows for real (`Limps`); sight, hearing and hands change nothing in the sim. Show them as
  words from the conditions; the mock-up's bar lengths were made up, so decide what a bar's length means or drop the bar.
- Only leaders and former leaders have a `Body` (5 of 99 in the owner's save). Everyone else: hunger and illness only.
- The crier's own line can stay short too: the same night, about 30 newcomer lines buried the murder. Noticed, not agreed: folding those.
- Owner writes the first line of each new kind. They approved the story wording; show them drafts for war, plague, famine,
  fire, flood and coup before those go in.
- Version: a minor bump from 0.99.5, so 0.100.0 (1.0 only when the owner says). That makes the version-match counter 5: due.

## Checks
Plan section 3, plus: pictures of the pennant by day, by night, in fog and in snow; the story page closed and open; the Health
page for a healthy, an old and a wounded leader; an old save loads (use a copy: `DOTBURG_DIR`); a pennant survives save and load;
paired `--seed` soaks give the same town as before (nothing new may draw from `Rng`). Clicks by hand or by tool run.
The headline and the pennant click were tested in the mock-up; pointing at a line on the Health page was not.

**Pictures of the owner's real town**: `--shot` never loads a save. What worked: a throwaway copy of the code with
`source/Exporter.cs` and `source/X.csproj` from the mock-up folder, and `(fresh || testing) ? null : Storage.Load(sim)` changed to
`fresh ? null : ...`; copy `raylib.dll` and `cimgui.dll` from `Dotburg Town` beside the exe; `DOTBURG_DIR` set to a copy of the save.
Tamsin is `--inspect 12 --inspect-tab 2`, Alice 10 (in the save of 2026-12-27).
