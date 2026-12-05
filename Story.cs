namespace Dotburg;

// One line of a dot-man's life story: when (the town clock) and what happened, in the town's words. Saved.
class StoryLine
{
    public double T { get; set; }            // Age when it happened
    public string S { get; set; } = "";      // the line, written without pronouns ("Married Colin Styles.")
}

// Life stories (0.95): the things that happen to each townsman, kept so their page (Inspect.cs) can tell them.
// Milestones (arriving or being born, growing up, weddings, a dotlet born, illness, moving house, a seat or the
// leadership, arrest, going without food) and each new friendship or grudge. Writing a line never draws from Rng and
// never changes the town. The newest StoryKept lines are kept; the first (how they came) is never dropped.
partial class Sim
{
    public const int StoryKept = 16;
    public const int BondKept = 5;                      // friend and grudge lines kept, at most (0.96.1)
    const string FriendLine = "Made friends with ", FoeLine = "Fell out with ";
    static bool IsBondLine(string s) => s.StartsWith(FriendLine) || s.StartsWith(FoeLine);

    // Add a line to a townsman's story (visitors, guards and the cat have none). Bonds have their own quota so they
    // never push milestones out (0.96.1, the owner's pick): only the newest BondKept bond lines stay, and when the
    // story is full the oldest bond line goes before any milestone.
    void Lived(Walker? w, string line)
    {
        if (w == null || w.Kind != "" || w.Gone) return;
        w.Story.Add(new StoryLine { T = Age, S = line });
        var bonds = w.Story.Where(l => IsBondLine(l.S)).ToList();
        if (bonds.Count > BondKept) w.Story.Remove(bonds[0]);
        if (w.Story.Count > StoryKept)
        {
            int drop = w.Story.FindIndex(l => IsBondLine(l.S));
            w.Story.RemoveAt(drop >= 0 ? drop : 1);
        }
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
        int all = Math.Max(1, folk.Sum(w => w.Story.Count)), bondLines = folk.Sum(w => w.Story.Count(l => IsBondLine(l.S)));
        return $"{folk.Count} townsfolk, {folk.Average(w => w.Story.Count):F1} lines each (most {longest.Story.Count}, none {folk.Count(w => w.Story.Count == 0)})\n"
            + $"bond lines {100 * bondLines / all}% (most in one story {folk.Max(w => w.Story.Count(l => IsBondLine(l.S)))}, cap {BondKept})\n"
            + $"kinds: {string.Join(", ", kinds.Take(20))}\n"
            + $"{CitizenName(longest)}:\n" + string.Join("\n", longest.Story.Select(l => $"  {WhenWords(l.T)}: {l.S}"));
    }

    // A new bond's first line: friendships and grudges with how they began (a spouse's bond is the wedding's line).
    // Told from the holder's side, "Fell out with Odo Bush, who mocked them at home." (0.96.1; before, the clause named
    // both again: "Odo Bush mocked Edda van Dijk at Edda's house").
    void StoryOfBond(Walker w, Walker other, Bond b)
    {
        if (w.Spouse == other.Id) return;
        string who = NameOfId(other.Id), why = WhyOnPage(w, b), doer = CitizenName(other) + " ";
        string told = why.StartsWith(doer) ? $"{who}, who {why[doer.Length..]}" : $"{who}: {why}";
        Lived(w, (b.Kind == "friend" ? FriendLine : FoeLine) + told + ".");
    }
}
