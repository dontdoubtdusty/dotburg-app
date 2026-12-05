namespace Dotburg;

// One line of a dot-man's life story: when (the town clock) and what happened, in the town's words. Saved.
class StoryLine
{
    public double T { get; set; }            // Age when it happened
    public string S { get; set; } = "";      // the line, written without pronouns ("Married Colin Styles.")
}

// Life stories (0.95): the things that happen to each townsman, kept so the Properties window (Inspect.cs) can tell
// them. Milestones (arriving or being born, growing up, weddings, a dotlet born, illness, moving house, a seat or the
// leadership, arrest, going without food) and each new friendship or grudge. Writing a line never draws from Rng and
// never changes the town. The newest StoryKept lines are kept; the first (how they came) is never dropped.
partial class Sim
{
    public const int StoryKept = 16;

    // Add a line to a townsman's story (visitors, guards and the cat have none).
    void Lived(Walker? w, string line)
    {
        if (w == null || w.Kind != "" || w.Gone) return;
        w.Story.Add(new StoryLine { T = Age, S = line });
        if (w.Story.Count > StoryKept) w.Story.RemoveAt(1);
    }

    // "Day 3, morning" for a time on the town clock.
    public static string WhenWords(double t)
    {
        int day = (int)Math.Floor(t / DayMs) + 1;
        double p = (t % DayMs) / DayMs;
        string part = p >= 0.2 && p < 0.3 ? "dawn" : p >= 0.3 && p < 0.45 ? "morning" : p >= 0.45 && p < 0.55 ? "noon"
            : p >= 0.55 && p < 0.7 ? "afternoon" : p >= 0.7 && p < 0.8 ? "dusk" : p >= 0.8 ? "evening" : "night";
        return $"Day {day}, {part}";
    }

    // A home as words: "the house on lot 33".
    string HomeWords(int rank) => rank < 0 || rank >= Built.Count ? "nowhere" : $"the {Content.Label(Built[rank])} on lot {rank + 1}";

    // Soak check: how long the stories run, which kinds of line turn up, and the longest story in full.
    public string StoriesLine()
    {
        var folk = Walkers.Where(w => !w.Gone && w.Kind == "").ToList();
        if (folk.Count == 0) return "nobody";
        var kinds = folk.SelectMany(w => w.Story).GroupBy(l => string.Join(" ", l.S.Split(' ').Take(2))).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()}");
        var longest = folk.OrderByDescending(w => w.Story.Count).First();
        return $"{folk.Count} townsfolk, {folk.Average(w => w.Story.Count):F1} lines each (most {longest.Story.Count}, none {folk.Count(w => w.Story.Count == 0)})\n"
            + $"kinds: {string.Join(", ", kinds.Take(20))}\n"
            + $"{CitizenName(longest)}:\n" + string.Join("\n", longest.Story.Select(l => $"  {WhenWords(l.T)}: {l.S}"));
    }

    // A new bond's first line: friendships and grudges with how they began (a spouse's bond is the wedding's line).
    void StoryOfBond(Walker w, Walker other, Bond b)
    {
        if (w.Spouse == other.Id) return;
        string who = NameOfId(other.Id), why = WhyFor(w, b);
        Lived(w, b.Kind == "friend" ? $"Made friends with {who}: {why}." : $"Fell out with {who}: {why}.");
    }
}
