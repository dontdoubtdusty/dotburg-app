namespace Dotburg;

// One line of a dot-man's life story: when (the town clock) and what happened, in the town's words. Saved.
class StoryLine
{
    public double T { get; set; }            // Age when it happened
    public string S { get; set; } = "";      // the line, written without pronouns ("Married Colin Styles.")
}

// A townsman who is gone, remembered so a link to them still opens a short page (0.96.2). Saved, newest RememberKept.
class Memory
{
    public int I { get; set; }                // their id
    public string N { get; set; } = "";       // their name
    public int C { get; set; }                // their colour
    public bool K { get; set; }               // a dotlet when they went
    public double? B { get; set; }            // born, on the town clock (null: unknown)
    public double T { get; set; }             // when they went
    public string H { get; set; } = "";       // how ("Died of the plague", "Left for Pebbleford")
    public int P { get; set; }                // their spouse's id, 0 if none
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

    // ---------- linked pages (0.96.2) ----------
    // Names on a dot-man's page are links, [[d:<id>|Name]], drawn by the Messenger's Rich text; a click turns the page
    // to that dot-man. The gone are remembered (Memory) so their links still lead somewhere.
    public const int RememberKept = 400;
    public List<Memory> Dead = new();

    public string Link(Walker x) => $"[[d:{x.Id}|{DotName(x)}]]";
    public string LinkFirst(Walker x) => $"[[d:{x.Id}|{CitizenFirst(x)}]]";

    // A link to anyone by id: the living by their name now, the remembered by theirs, else plain words.
    public string LinkOfId(int id)
    {
        if (ById(id) is { } w) return Link(w);
        return MemoryOf(id) is { } m ? $"[[d:{id}|{m.N}]]" : "someone long gone";
    }

    public Memory? MemoryOf(int id) => id == 0 ? null : Dead.FindLast(m => m.I == id);

    // A townsman just gone from the list (Tick): keep a short record of them.
    void Remember(Walker w)
    {
        if (w.Kind != "" || w.Id == 0 || MemoryOf(w.Id) != null) return;
        Dead.Add(new Memory { I = w.Id, N = CitizenName(w), C = w.C, K = w.Kid != 0, B = double.IsNaN(w.Born) ? null : w.Born, T = Age,
            H = w.End != "" ? w.End : $"Left {Name}", P = w.Spouse });
        if (Dead.Count > RememberKept) Dead.RemoveAt(0);
    }

    // How a death reads on the record: "of the plague" becomes "Died of the plague", "drowned in the flood" "Drowned in the flood".
    static string EndOfDeath(string how) => how.StartsWith("of ") || how.StartsWith("in ") ? $"Died {how}" : Cap(how);

    // Their living children, as links.
    public List<string> ChildLinks(Walker w) =>
        Walkers.Where(x => !x.Gone && x.Kind == "" && (x.Pa == w.Id || x.Pb == w.Id)).Select(Link).ToList();

    // The short page of someone gone: labelled rows.
    public List<(string k, string v)> MemoryRows(Memory m)
    {
        string colour = Content.DotNames[Math.Clamp(m.C, 0, Content.DotNames.Length - 1)];
        var rows = new List<(string, string)> { ("Was", m.K ? $"{An(colour)} dotlet of {Name}" : $"{An(colour)} dot-man of {Name}") };
        if (m.B is double b) rows.Add(m.K ? ("Born", WhenWords(b)) : ("Age", $"{Math.Max(0, (int)Math.Floor((m.T - b) / YearMs))} when they went"));
        rows.Add(("Went", $"{m.H}, {WhenWords(m.T).ToLowerInvariant()}"));
        if (m.P != 0) rows.Add(("Married to", LinkOfId(m.P)));
        var kin = Walkers.Where(x => !x.Gone && x.Kind == "" && (x.Pa == m.I || x.Pb == m.I)).Select(Link).ToList();
        if (kin.Count > 0) rows.Add(("Dotlets", Listed(kin)));
        return rows;
    }

    // The text with its links reduced to names (soak output).
    static string Plain(string s) => System.Text.RegularExpressions.Regex.Replace(s, @"\[\[d:\d+\|([^\]]*)\]\]", "$1");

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
        var kinds = folk.SelectMany(w => w.Story).GroupBy(l => string.Join(" ", Plain(l.S).Split(' ').Take(2))).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()}");
        var longest = folk.OrderByDescending(w => w.Story.Count).First();
        int all = Math.Max(1, folk.Sum(w => w.Story.Count)), bondLines = folk.Sum(w => w.Story.Count(l => IsBondLine(l.S)));
        return $"{folk.Count} townsfolk, {folk.Average(w => w.Story.Count):F1} lines each (most {longest.Story.Count}, none {folk.Count(w => w.Story.Count == 0)})\n"
            + $"bond lines {100 * bondLines / all}% (most in one story {folk.Max(w => w.Story.Count(l => IsBondLine(l.S)))}, cap {BondKept})\n"
            + $"kinds: {string.Join(", ", kinds.Take(20))}\n"
            + $"{CitizenName(longest)}:\n" + string.Join("\n", longest.Story.Select(l => $"  {WhenWords(l.T)}: {Plain(l.S)}")) + $"\nremembered {Dead.Count}, parents known {folk.Count(w => w.Pa != 0)}";
    }

    // A new bond's first line: friendships and grudges with how they began (a spouse's bond is the wedding's line).
    // Told from the holder's side, "Fell out with Odo Bush, who mocked them at home." (0.96.1; before, the clause named
    // both again: "Odo Bush mocked Edda van Dijk at Edda's house").
    void StoryOfBond(Walker w, Walker other, Bond b)
    {
        if (w.Spouse == other.Id) return;
        string who = LinkOfId(other.Id), why = WhyOnPage(w, b), doer = CitizenName(other) + " ";
        string told = why.StartsWith(doer) ? $"{who}, who {why[doer.Length..]}" : $"{who}: {why}";
        Lived(w, (b.Kind == "friend" ? FriendLine : FoeLine) + told + ".");
    }
}
