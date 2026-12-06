# Dotburg lessons

What went wrong and the rule it taught, newest last. Read before work it touches.

2026-12-05 (0.97.0, the town record): "came" is worked out from the headcount, so any townsman who leaves the list without being counted makes the record quietly wrong. Two misses got through the first pass: a leader dead in office ends as "Went while <title>" (it read as leaving), and someone gone mid-tick dropped out of the headcount before the next tick counted them. Both turned up only once the soak printed an `unaccounted` check. Rule: any number worked out from other counts gets a soak line that checks it adds up (should be 0), and it is run on several long soaks before the number is trusted.
