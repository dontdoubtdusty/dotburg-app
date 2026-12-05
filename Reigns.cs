namespace Dotburg;

// The roll of leaders (0.93): one Reign per leader, opened in Appoint with how they came in and closed when the
// next one is appointed. Each keeps the crier line that announced it. Feeds the leader toast, the Dotburg Today
// window after a catch-up, and View > Leaders. Saved with the town; a new town starts an empty roll.
class Reign
{
    public int Id;              // the dot-man's id (their portrait is hashed from it)
    public int C;               // their dot colour
    public string Gov = "";     // the rule they held at the end (or now)
    public string Title = "";   // their title at the end (or now)
    public double From, To = -1; // Age (ms) they came in and left; -1 while they lead
    public string How = "";     // how they came in: a key of Sim.HowWords; "" for a leader already sitting when the roll began
    public string Line = "";    // the crier line that announced them
}

partial class Sim
{
    public List<Reign> Reigns = new();
    public const int ReignsKept = 200;
    string nextHow = "";        // set just before an Appoint by whoever caused it
    bool reignLinePending;      // the newest reign waits for the crier line that names it
    public List<string>? AwayLog;   // while a catch-up plays: every major line, in order (Offline.cs)

    // How a leader came in: (short words for a list, what it says about the one before them).
    public static readonly Dictionary<string, (string came, string before)> HowWords = new()
    {
        ["founding"] = ("chosen when the rule was formed", ""),
        ["charge"] = ("took charge with nobody leading", "left nobody in charge"),
        ["death"] = ("came in after a death", "died in office"),
        ["heir"] = ("inherited the throne", "died on the throne"),
        ["murder"] = ("came in after a murder", "was murdered"),
        ["revolution"] = ("raised by a revolution", "fled a revolution"),
        ["coup"] = ("put in by a coup", "was deposed by a coup"),
        ["election"] = ("won an election", "lost an election"),
        ["strongman"] = ("won the vote as a strongman", "lost the vote to a strongman"),
        ["turn"] = ("took a turn as speaker", "handed on the speaker's turn"),
        ["stepdown"] = ("came in when the last leader stepped down", "stepped down"),
        ["rule"] = ("came in with a new rule", "stepped aside for a new rule"),
        ["collapse"] = ("came in as the old rule collapsed", "fell with the old rule"),
    };

    // A new leader is in office (called from Appoint): close the old reign, open theirs, wait for the line.
    void OpenReign(Walker w)
    {
        string how = nextHow == "" ? "charge" : nextHow;
        nextHow = "";
        // The same dot-man again (a speaker's turn came back to them): their reign goes on.
        if (Reigns.Count > 0 && Reigns[^1].To < 0 && Reigns[^1].Id == w.Id) { RetitleReign(); reignLinePending = false; return; }
        if (Reigns.Count > 0 && Reigns[^1].To < 0 && HowWords.TryGetValue(how, out var hw) && hw.before != "") Lived(ById(Reigns[^1].Id), $"Left office: {hw.before}.");
        CloseReign();
        if (Quiet && Reigns.Count == 0) how = "";
        Lived(w, HowWords.TryGetValue(how, out var cw) && cw.came != "" ? $"Became {LeaderTitle}: {cw.came}." : $"Became {LeaderTitle}.");   // a pre-grown test town: no story behind its first leader
        Reigns.Add(new Reign { Id = w.Id, C = w.C, Gov = GovKey, Title = LeaderTitle, From = Age, How = how });
        if (Reigns.Count > ReignsKept) Reigns.RemoveAt(0);
        reignLinePending = !Quiet;   // a quiet run says nothing, so no line will come
    }

    // The sitting leader has left office.
    void CloseReign()
    {
        if (Reigns.Count > 0 && Reigns[^1].To < 0) Reigns[^1].To = Age;
    }

    // The sitting leader's title changed without a new leader (a village chose its rule, the junta became a Party).
    void RetitleReign()
    {
        if (Reigns.Count > 0 && Reigns[^1].To < 0 && LeaderWalker?.Id == Reigns[^1].Id) { Reigns[^1].Title = LeaderTitle; Reigns[^1].Gov = GovKey; }
    }

    // After a load: a sitting leader with no open reign (an older save) starts the roll, with no story.
    public void EnsureReign()
    {
        reignLinePending = false;   // a leader appointed while loading is not news
        if (LeaderWalker is not { } lw) return;
        if (Reigns.Count > 0 && Reigns[^1].To < 0 && Reigns[^1].Id == lw.Id) return;
        CloseReign();
        Reigns.Add(new Reign { Id = lw.Id, C = lw.C, Gov = GovKey, Title = LeaderTitle, From = Leader?.Since ?? Age, How = "" });
    }

    // Called by Say: the first line after an appointment is the one that announced it; the leader toast goes up.
    void ReignHeard(string text)
    {
        if (!reignLinePending || Reigns.Count == 0) return;
        reignLinePending = false;
        var r = Reigns[^1];
        r.Line = text;
        r.Title = LeaderTitle;
        if (r.How == "") return;
        Pop("New leader", $"{r.Title} now leads {Name}: {HowWords[r.How].came}.", "me", false, leader: true);
    }

    // A reign's dates in words: "day 12 to day 30 (18 days)" or "since day 12 (4 days)".
    public string ReignSpan(Reign r)
    {
        int a = (int)Math.Floor(r.From / DayMs) + 1, b = (int)Math.Floor((r.To < 0 ? Age : r.To) / DayMs) + 1;
        int n = Math.Max(0, (int)Math.Round(((r.To < 0 ? Age : r.To) - r.From) / DayMs));
        string len = n == 0 ? "under a day" : n == 1 ? "1 day" : $"{n} days";
        return r.To < 0 ? $"since day {a} ({len})" : a == b ? $"day {a} ({len})" : $"day {a} to day {b} ({len})";
    }

    // Soak line: how many reigns, how long they lasted, how each began, and the last few.
    public string ReignsLine()
    {
        if (Reigns.Count == 0) return "no reigns";
        var lens = Reigns.Select(r => ((r.To < 0 ? Age : r.To) - r.From) / DayMs).OrderBy(x => x).ToList();
        double days = (Age - Reigns[0].From) / DayMs;
        string hows = string.Join(", ", Reigns.GroupBy(r => r.How == "" ? "(start)" : r.How).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()}"));
        return $"{Reigns.Count} reigns over {days:F0} days (one per {days / Math.Max(1, Reigns.Count - 1):F1} days); length median {lens[lens.Count / 2]:F1}, shortest {lens[0]:F1}, longest {lens[^1]:F1}\n" +
            $"began by: {hows}\n" + string.Join("\n", Reigns.TakeLast(8).Select(r => $"  {r.Title} ({ReignSpan(r)}): {r.Line}"));
    }
}
