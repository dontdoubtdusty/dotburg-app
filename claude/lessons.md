# Dotburg lessons

What went wrong and the rule it taught, newest last. Read before work it touches.

2026-12-05 (0.97.0, the town record): "came" is worked out from the headcount, so any townsman who leaves the list without being counted makes the record quietly wrong. Two misses got through the first pass: a leader dead in office ends as "Went while <title>" (it read as leaving), and someone gone mid-tick dropped out of the headcount before the next tick counted them. Both turned up only once the soak printed an `unaccounted` check. Rule: any number worked out from other counts gets a soak line that checks it adds up (should be 0), and it is run on several long soaks before the number is trusted.

2026-12-06 (0.97.1, bug session): the plain and stress soaks gave the same town line for line, which read as "the sim is seeded and replayable". It was luck: the soak's town is seeded from the clock (`Environment.TickCount`) and both runs started in the same millisecond, so the first before-and-after comparison of the food fix compared two different towns. Rule: compare a fix with paired runs, the same `--seed` on the old and the new build, over many seeds (20 here), and report the worst run and how many seeds got better or worse, not one run's numbers.

2026-12-06 (0.97.1): the 0.97.0 `unaccounted` check passed while former leaders who died were counted as having left (they had no ending, so the record took them for leavers). A check that a total adds up cannot see something put in the wrong bucket. Rule: when a count is split by kind, also print the kinds themselves (here `remembered endings`) and read them, and give "no reason given" its own should-be-0 line.
