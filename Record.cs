using System.Text.RegularExpressions;

namespace Dotburg;

// One line of the town's story (0.98): a true line as it happened, before the chronicler puts it in their voice. Saved.
class TownLine
{
    public double T { get; set; }            // Age when it happened
    public string S { get; set; } = "";      // the line, with names as [[d:id|Name]] links
    public string K { get; set; } = "";      // its kind (Sim.LineKinds), for the chapter titles and the strongest lines
    public string A { get; set; } = "";      // what a title needs from it: the foe, the fallen leader, the illness, the building
}

// A season of the town's story, as the overview's Story tab tells it (0.98).
record Chapter(int Season, string Head, string Title, List<TownLine> Strong, List<TownLine> Rest, bool Now);

// A face of the town (0.98): who stands out now, for the overview's Faces tab. Either a townsman or someone remembered.
record Face(string Label, Walker? W, Memory? M, List<string> Lines);

// The town's story (0.98, plan step 2): every line the town notes (Note, and the burial summary) is kept true, with
// names turned into links, and told back on the town overview one season at a time, under a title drawn from the
// season's strongest kind of line (the owner wrote the first titles of each pattern). Writing it never draws from Rng
// and never changes the town. A charter or a new region starts a fresh story, like the record (History.cs).
partial class Sim
{
    public const int RecordKept = 800;
    public List<TownLine> Record = new();
    public double RecordFrom = -1;     // Age the story began (a new town, or the load of a save from before 0.98)
    public double StorySeen = -1;      // Age when the Story tab was last opened, for "since you last looked"

    // Kinds of line, strongest first: (key, strength). A title comes from the strongest titled kind of the season.
    static readonly Dictionary<string, int> LineKinds = new()
    {
        ["founding"] = 100, ["coup"] = 90, ["hunger"] = 80, ["deadly"] = 70, ["war"] = 60, ["feud"] = 50, ["fire"] = 45,
        ["flood"] = 40, ["failed"] = 35, ["leader"] = 30, ["growth"] = 25, ["death"] = 22, ["sickness"] = 20, ["comet"] = 15,
        ["plenty"] = 10, ["buried"] = 8, ["other"] = 2, ["news"] = 1,
    };
    const int StrongShown = 3;   // lines shown in each chapter before "read on"

    // Called from Note (true lines only, never the chronicler's own picks) and from the burial summary.
    void RecordLine(string text)
    {
        if (Quiet) return;
        if (RecordFrom < 0) RecordFrom = Age;
        if (Content.Seasons.Any(x => text.StartsWith(x.Say))) return;   // "Winter settles on Ashstead.": the chapters mark the seasons
        var (k, a) = KindOfLine(text);
        Record.Add(new TownLine { T = Age, S = LinkNames(text), K = k, A = a });
        if (Record.Count > RecordKept) Record.RemoveAt(0);
    }

    // A new town (charter, new region) starts its own story.
    void ResetRecord()
    {
        Record.Clear();
        RecordFrom = -1;
        StorySeen = -1;
    }

    // After a load: the saved story, or (a save from before 0.98) a story that begins today.
    public void RestoreRecord(List<TownLine>? saved, double from, double seen)
    {
        Record = saved ?? new();
        RecordFrom = saved == null || from < 0 ? Age : from;
        StorySeen = seen < 0 ? Age : seen;
    }

    // Names in a line become links: townsfolk by name, the leader and past leaders by title, the remembered by name.
    // Longest first, in one pass, so a name inside a title is not linked twice.
    string LinkNames(string text)
    {
        var names = new Dictionary<string, int>();
        foreach (var m in Dead.TakeLast(80)) names[m.N] = m.I;
        foreach (var r in Reigns) if (r.Title != "") names[r.Title] = r.Id;
        foreach (var w in Walkers)
        {
            if (w.Kind != "" || w.Id == 0) continue;
            names[CitizenName(w)] = w.Id;
            if (w.Lead && !w.Gone) names[LeaderTitle] = w.Id;
        }
        var found = names.Keys.Where(n => n.Length > 2 && text.Contains(n)).OrderByDescending(n => n.Length).ToList();
        if (found.Count == 0) return text;
        var re = new Regex(@"(?<![\w\[|])(" + string.Join("|", found.Select(Regex.Escape)) + @")(?![\w\]])");
        return re.Replace(text, m => $"[[d:{names[m.Value]}|{m.Value}]]");
    }

    // What kind of line this is, and what its title would need. News of other towns is only news.
    (string kind, string arg) KindOfLine(string t)
    {
        Match m;
        bool R(string p) => (m = Regex.Match(t, p, RegexOptions.IgnoreCase)).Success;
        m = Match.Empty;
        if (t.StartsWith("News")) return ("news", "");
        if (R(@"is founded|new region begins")) return ("founding", Name);
        if (R(@"^(.+?) is assassinated")) return ("coup", m.Groups[1].Value);
        if (R(@"; (.+?) flees") && t.StartsWith("Revolution")) return ("coup", m.Groups[1].Value);
        if (R(@"army deposes|overthr\w*|revolution")) return ("coup", FallenLeader());
        if (R(@"famine (in|spreads to)")) return ("hunger", "");
        if (R(@"buried in"))
        {
            int hungry = Regex.Matches(t, @"(\d+) of hunger").Sum(x => int.Parse(x.Groups[1].Value)) + Regex.Matches(t, @"(?<!\d )of hunger").Count;
            return (hungry >= 2 ? "hunger" : "buried", "");
        }
        var dz = t.StartsWith("Plague!") ? Diseases[^1] : Diseases.FirstOrDefault(d => t.Contains(d.Name, StringComparison.OrdinalIgnoreCase));
        if (dz != null) return (R(@"(a life was|lives were) lost") && !R(@"no lives were lost") ? "deadly" : "sickness", dz.Key);
        if (R(@"^(.+?) declares war on") || R(@"marches to war against (.+?)\.") || R(@"^Defeat: (.+?) wins") || R(@"^Raiders from (.+?) "))
            return ("war", m.Groups[1].Value);
        if (R(@"victory over (.+?)[!.]")) return ("war", m.Groups[1].Value);
        if (R(@"between (the \w+) and (the \w+) .*a feud now")) return ("feud", $"{m.Groups[1].Value}|{m.Groups[2].Value}");
        if (R(@"^The (.+?) burns down")) return ("fire", m.Groups[1].Value);
        if (R(@"great fire|perishes in the fire")) return ("fire", "");
        if (R(@"flood washes away")) return ("flood", "");
        if (R(@"harvest fails")) return ("failed", "");
        if (R(@"bumper harvest|harvest is in")) return ("plenty", "");
        if (R(@"is now an? (village|town|city)")) return ("growth", Cap(m.Groups[1].Value));
        if (R(@"comet")) return ("comet", "");
        if (R(@"takes the throne|is crowned|is elected|takes power|settles on|chooses|steps down|leads\.$")) return ("leader", LeaderTitle);
        if (R(@"\b(dies|died)\b")) return ("death", "");
        return ("other", "");
    }

    // The leader a coup brought down: the reign that just ended, or the one still sitting if it has not ended yet.
    string FallenLeader()
    {
        var ended = Reigns.LastOrDefault(r => r.To >= 0 && Age - r.To < DayMs / 8);
        return ended?.Title ?? LeaderTitle;
    }

    int SeasonOf(double t) => (int)Math.Floor(t / DayMs / DaysPerSeason);

    // The story as chapters, newest first: every season since the story began, quiet ones too.
    public List<Chapter> Chapters()
    {
        var list = new List<Chapter>();
        double from = RecordFrom < 0 ? Age : RecordFrom;
        int first = SeasonOf(from), now = SeasonOf(Age);
        for (int s = now; s >= first; s--)
        {
            var lines = Record.Where(l => SeasonOf(l.T) == s).ToList();
            var strong = lines.OrderByDescending(l => Strength(l)).ThenBy(l => l.T).Take(StrongShown).OrderBy(l => l.T).ToList();
            var rest = lines.Except(strong).ToList();
            string season = Cap(Content.Seasons[s % 4].Name);
            int d0 = s * DaysPerSeason + 1, d1 = d0 + DaysPerSeason - 1;
            string head = s == now ? $"{season} of year {s / 4 + 1}, from day {d0}: so far" : $"{season} of year {s / 4 + 1}, days {d0} to {d1}";
            // A story begun partway through a season (a save from before 0.98) is not a quiet season, only an unwritten one.
            int fromDay = (int)Math.Floor(from / DayMs) + 1;
            bool begun = s == first && fromDay > d0;
            if (begun) head += $"; the town began keeping its story on day {fromDay}";
            string title = begun && lines.Count == 0 ? "The Story Begins" : ChapterTitle(s, lines);
            list.Add(new Chapter(s, head, title, strong, rest, s == now));
        }
        return list;
    }

    static int Strength(TownLine l) => LineKinds.TryGetValue(l.K, out int v) ? v : 0;

    // A season's title, from its strongest titled line (the owner's patterns, and Claude's in that style).
    string ChapterTitle(int s, List<TownLine> lines)
    {
        bool alt = s % 2 == 1;   // the second pattern every other season, so titles vary without drawing from Rng
        string season = Cap(Content.Seasons[s % 4].Name);
        var top = lines.Where(l => l.K is not ("death" or "buried" or "other" or "news")).OrderByDescending(Strength).ThenBy(l => l.T).FirstOrDefault();
        if (top == null) return alt ? $"A Quiet {season}" : $"The Still {season}";
        int day = (int)Math.Floor(lines.Where(l => l.K == top.K).Min(l => l.T) / DayMs) + 1;
        string a = Plain(top.A);
        switch (top.K)
        {
            case "founding": return $"The Founding of {a}";
            case "coup":
                if (a == "") return "The Fall of the Leader";
                return lines.Any(l => l.K == "coup" && l.S.Contains("assassinated")) ? $"The End of {a}" : alt ? $"{a} Deposed" : $"The Fall of {a}";
            case "hunger": return $"The Famishing of Day {day}";
            case "deadly":
            case "sickness":
                var (death, plague) = SicknessWords(a);
                return top.K == "deadly" ? $"The {death} Death" : $"The {plague} Plague";
            case "war": return $"The Intrusion of {(top.S.StartsWith("Raiders") ? "the Raiders" : a)}";
            case "feud":
                var fams = a.Split('|');
                return alt || fams.Length < 2 ? $"Bad Blood in {Name}" : $"The Quarrel of {Cap(fams[0])} and {fams[1]}";
            case "fire": return a != "" && alt ? $"The {TitleCase(a)} Burns" : $"The Burning of Day {day}";
            case "flood": return alt ? "The Waters Rise" : $"The Drowning of Day {day}";
            case "failed": return alt ? "The Empty Fields" : $"The Thin Harvest of Day {day}";
            case "leader": return a == "" ? $"A New Leader for {Name}" : alt ? $"{a} Takes the Chain" : $"The Rise of {a}";
            case "growth": return $"{Name} Made a {a}";
            case "comet": return alt ? "The Comet Season" : $"The Omen of Day {day}";
            case "plenty": return alt ? "The Full Barns" : $"The Plenty of Day {day}";
        }
        return alt ? $"A Quiet {season}" : $"The Still {season}";
    }

    // The owner's words for each illness: its Death (when lives were lost) and its Plague.
    static (string death, string plague) SicknessWords(string key) => key switch
    {
        "marsh" => ("Marsh", "Shivering"),
        "cough" => ("Winter", "Coughing"),
        "sweat" => ("Sweating", "Sweating"),
        "dust" => ("Dust", "Choking"),
        _ => ("Grey", "Grey"),
    };

    static string TitleCase(string s) => string.Join(' ', s.Split(' ').Select(Cap));

    // The lines since the Story tab was last opened, oldest first.
    public List<TownLine> SinceSeen(double seen) => Record.Where(l => l.T > seen).ToList();

    // ---------- faces of the town ----------
    // Who stands out now, picked live from the town; each with one or two of their own life-story lines.
    public List<Face> Faces()
    {
        var folk = Walkers.Where(w => !w.Gone && w.Kind == "").ToList();
        var faces = new List<Face>();
        var shown = new HashSet<int>();
        void Add(string label, Walker? w)
        {
            if (w == null) return;
            faces.Add(new Face(label, w, null, StrongestLines(w)));
            shown.Add(w.Id);
        }
        double season = DaysPerSeason * DayMs;
        Add("Leads the town", LeaderWalker);
        if (Chronicler is { } ch && !shown.Contains(ch.Id)) Add("Keeps the chronicle", ch);
        var aged = folk.Where(w => !double.IsNaN(w.Born)).ToList();
        if (aged.Count > 0)
        {
            var eldest = aged.MinBy(w => w.Born)!;
            if (!shown.Contains(eldest.Id)) Add("The eldest", eldest);
            var youngest = aged.MaxBy(w => w.Born)!;
            if (!shown.Contains(youngest.Id)) Add("The youngest", youngest);
        }
        foreach (var w in folk.Where(w => !shown.Contains(w.Id)))
        {
            var lost = Dead.LastOrDefault(m => Age - m.T < season && !m.H.StartsWith("Left") && !m.H.StartsWith("Went") && !m.H.StartsWith("Led")
                && (m.P == w.Id || m.I == w.Pa || m.I == w.Pb));
            if (lost == null) continue;
            Add(lost.P == w.Id ? "Lately widowed" : "Lately lost a parent", w);
            if (faces.Count(f => f.Label.StartsWith("Lately")) >= 3) break;
        }
        var newest = folk.Where(w => !shown.Contains(w.Id) && w.Story.Count > 0 && !w.Story[0].S.StartsWith("Born") && !w.Story[0].S.StartsWith("Founded"))
            .MaxBy(w => w.Story[0].T);
        if (newest != null) Add("The newest arrival", newest);
        // The council last: up to four seats that would otherwise crowd out the faces above.
        foreach (var seat in Council) if (ById(seat.Id) is { } c && !shown.Contains(c.Id)) Add($"On the council, as {SeatWord(seat.Role)}", c);
        foreach (var m in Dead.Where(m => !m.H.StartsWith("Left") && !m.H.StartsWith("Led")).TakeLast(2).Reverse())
            faces.Add(new Face("Lately gone", null, m, new List<string> { $"{m.H}, {WhenWords(m.T).ToLowerInvariant()}." }));
        return faces;
    }

    // A dot-man's strongest one or two life-story lines: milestones before bonds, then the newest.
    List<string> StrongestLines(Walker w)
    {
        static int Weight(string s) =>
            s.StartsWith("Became") || s.StartsWith("Founded") ? 9 : s.StartsWith("Married") ? 8 : s.StartsWith("A dotlet was born") ? 7
            : s.StartsWith("Arrested") || s.StartsWith("Dismissed") || s.StartsWith("Left office") ? 7 : s.StartsWith("Took a seat") ? 6
            : s.StartsWith("Went a whole day") || s.StartsWith("Fell ill") ? 5 : s.StartsWith("Came to") || s.StartsWith("Born") ? 4
            : IsBondLine(s) ? 2 : 3;
        return w.Story.Select((l, i) => (l, i)).OrderByDescending(x => Weight(x.l.S)).ThenByDescending(x => x.i).Take(2)
            .OrderBy(x => x.i).Select(x => x.l.S).ToList();
    }

    // The footer of the Faces tab: now, the most ever, and the remembered by how they went.
    public string FacesFooter()
    {
        int now = Walkers.Count(w => !w.Gone && w.Kind == "");
        var most = Tallies.Count > 0 ? Tallies.MaxBy(t => t.P + t.K) : null;
        string mostW = most != null && most.P + most.K > now ? $" The most ever: {most.P + most.K}, on day {(int)(most.T / DayMs) + 1}." : " Never more than now.";
        var died = Dead.Where(m => !(m.H.StartsWith("Left") || m.H.StartsWith("Went") || m.H.StartsWith("Led"))).ToList();
        var by = died.GroupBy(m => m.H.StartsWith("Died ") ? m.H[5..] : m.H.ToLowerInvariant()).OrderByDescending(g => g.Count()).Take(4)
            .Select(g => $"{g.Count()} {g.Key}");
        int left = Dead.Count - died.Count;
        string rem = Dead.Count == 0 ? " Nobody is gone yet." : $" Remembered: {Dead.Count}; of those who died, {string.Join(", ", by)}{(left > 0 ? $"; {left} left town" : "")}.";
        return $"{now} {(now == 1 ? "dot-man" : "dot-men")} in {Name} now.{mostW}{rem}";
    }

    // Soak check: how the story adds up.
    public string StoryRecordLine()
    {
        var folk = Walkers.Where(w => !w.Gone && w.Kind == "").ToList();
        int unlinked = Record.Sum(l =>
        {
            string outside = Regex.Replace(l.S, @"\[\[d:\d+\|[^\]]*\]\]", "");
            return folk.Count(w => outside.Contains(CitizenName(w)));
        });
        var ch = Chapters();
        return $"{Record.Count} lines from day {(int)(Math.Max(0, RecordFrom) / DayMs) + 1}; kinds: "
            + string.Join(", ", Record.GroupBy(l => l.K).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()}"))
            + $"; {ch.Count} chapters, lines each {(ch.Count == 0 ? 0 : ch.Average(c => c.Strong.Count + c.Rest.Count)):F1}; living names not linked {unlinked} (should be 0)\n"
            + string.Join("\n", ch.Select(c => $"  {c.Title} ({c.Head}): {c.Strong.Count + c.Rest.Count} lines"));
    }
}
