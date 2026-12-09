namespace Dotburg;

// Inspecting a dot-man (0.95): the truth about one townsman, as words for their page (InspectUi.cs); names are links
// (0.96.2, Story.cs).
// Unlike the hover tips this is not hearsay: what the window says is what is so. Reads only; never draws from Rng.
partial class Sim
{
    // The townsman whose dot is nearest a town pixel (fractions allowed), within reach; people indoors have no dot.
    public Walker? DotAtPixel(float px, float py, float reach = 1.6f)
    {
        Walker? best = null;
        float bd = reach * reach;
        foreach (var w in Walkers)
        {
            if (w.Gone || w.Kind != "" || w.Mode == Mode.Inside || w.X < 0) continue;
            float dx = Ox + w.X + 0.5f - px, dy = Oy + w.Y + 0.5f - py, d = dx * dx + dy * dy;
            if (d < bd) { bd = d; best = w; }
        }
        return best;
    }

    // Who a click on a building can reach: those in or at it first, then those who live there.
    public List<Walker> PeopleOfLot(int rank)
    {
        var at = Walkers.Where(w => !w.Gone && w.Kind == "" && w.At == rank && w.Mode != Mode.Walk);
        var live = Walkers.Where(w => !w.Gone && w.Kind == "" && HomeOf(w) == rank);
        return at.Concat(live).Distinct().ToList();
    }

    public Walker? DotById(int id) => ById(id);
    public string DotName(Walker w) => w.Lead ? LeaderTitle : CitizenName(w);

    // The town pixel a dot-man is at (their dot, or their building's door when indoors), and whether they are indoors.
    public (int x, int y, bool inside) DotSpot(Walker w) => (Ox + w.X, Oy + w.Y, w.Mode == Mode.Inside);

    // "39, a yellow dot-man of Coldwell"; a dotlet gives the day they were born. Brief leaves out the town (and the
    // time of day), for a page too narrow for the whole line.
    public string DotSubtitle(Walker w, bool brief = false)
    {
        string colour = Content.DotNames[Math.Clamp(w.C, 0, Content.DotNames.Length - 1)];
        if (w.Kid != 0) return brief ? $"A {colour} dotlet, born day {(int)Math.Floor(w.Born / DayMs) + 1}"
            : $"A {colour} dotlet of {Name}, born {WhenWords(w.Born).ToLowerInvariant()}";
        return brief ? $"{YearsOfDot(w)}, {An(colour)} dot-man" : $"{YearsOfDot(w)}, {An(colour)} dot-man of {Name}";
    }

    // What they are doing this moment.
    public string DoingWords(Walker w)
    {
        string Lot(int r) => r >= 0 && r < Built.Count ? $"the {Content.Label(Built[r])}" : "somewhere";
        bool walking = w.Mode == Mode.Walk;
        if (w.Held || w.Goal == Goal.Taken) return "Under arrest, waiting to be led away";
        if (w.Fading != "") return "Fading; at home to die";
        if (w.Sick) return "Ill in bed";
        if (w.Hurt) return "In bed, being tended";
        if (w.Mode == Mode.Inside && w.Sleep) return w.At == HomeOf(w) ? "Asleep at home" : $"Asleep at {Lot(w.At)}";
        if (w.InLine >= 0) return $"Waiting in line at {Lot(w.InLine)}";
        switch (w.Goal)
        {
            case Goal.Leave: return w.To != "" ? $"Leaving {Name} for {w.To}" : $"Leaving {Name} for good";
            case Goal.Fight: return "Fighting a fire";
            case Goal.Build: return AtWork(w) ? $"Building on lot {w.Dest + 1}" : $"Walking to the building site on lot {w.Dest + 1}";
            case Goal.Fest: return Rally ? "At the rally" : "At the festival";
            case Goal.Haul when w.Good >= 0 && w.Load > 0: return $"Carrying {((Good)w.Good).ToString().ToLowerInvariant()} to {(w.Dst >= 0 ? Lot(w.Dst) : "the barn")}";
            case Goal.Haul: return walking ? $"Walking to {(w.Src >= 0 ? Lot(w.Src) : "the barn at the fields")} to fetch food" : "Loading up";
            case Goal.Eat: return walking ? (w.FedBy != 0 ? $"Walking to {NameOfId(w.FedBy)}'s for a meal" : $"Going to {Lot(w.Dest)} for food") : "Eating";
        }
        if (walking) return w.Goal == Goal.Home ? "Walking home" : w.Goal == Goal.Stroll ? "Out for a stroll" : w.Dest >= 0 ? $"Walking to {Lot(w.Dest)}" : "Walking about";
        if (w.Mode == Mode.Inside) return w.At == HomeOf(w) ? "At home" : $"At {Lot(w.At)}";
        return w.At >= 0 ? $"Standing at {Lot(w.At)}" : "Standing about";
    }

    // The General tab: labelled rows.
    public List<(string k, string v)> GeneralRows(Walker w)
    {
        var rows = new List<(string, string)>();
        int h = HomeOf(w);
        var mates = Walkers.Where(x => x != w && !x.Gone && x.Kind == "" && HomeOf(x) == h).Select(Link).ToList();
        rows.Add(("Home", Cap(HomeWords(h)) + (mates.Count == 0 ? ", alone" : $", with {Listed(mates)}")));
        rows.Add(("Now", DoingWords(w)));
        var jobs = new List<string>();
        if (w.Lead) jobs.Add($"leads {Name}");
        if (SeatHeldBy(w) is { } seat) jobs.Add($"sits on the council as {SeatWord(seat.Role)} ({seat.How}) since {WhenWords(seat.Since).ToLowerInvariant()}");
        foreach (var kv in Keepers) if (kv.Value == w.Id && NotableOf(kv.Key) == w) jobs.Add(kv.Key == "ringleader" ? "stirs the town against the leader" : $"the town's {kv.Key}");
        if (ChroniclerId == w.Id) jobs.Add("keeps the chronicle");
        if (w.Kid != 0) jobs.Add("too young to work");
        rows.Add(("Work", jobs.Count == 0 ? "Carries, builds and fights fires like anyone" : Cap(Listed(jobs))));
        var sp = SpouseOf(w);
        var kin = w.Last == "" ? new List<string>() : Walkers.Where(x => x != w && x != sp && !x.Gone && x.Kind == "" && x.Last == w.Last && x.Id != w.Pa && x.Id != w.Pb && x.Pa != w.Id && x.Pb != w.Id).Select(Link).ToList();
        var parents = new[] { w.Pa, w.Pb }.Where(id => id != 0).Select(LinkOfId).ToList();
        var kids = ChildLinks(w);
        string fam = (sp != null ? $"married to {Link(sp)}" : "unmarried")
            + (parents.Count == 0 ? "" : $"; child of {Listed(parents)}")
            + (kids.Count == 0 ? "" : $"; parent of {Listed(kids)}") + (kin.Count == 0 ? "" : $"; {Fam(w.Last)} in town: {Listed(kin.Take(5).ToList())}{(kin.Count > 5 ? $" and {kin.Count - 5} more" : "")}");
        rows.Add(("Family", Cap(fam)));
        rows.Add(("Came", w.Story.Count > 0 ? $"{w.Story[0].S} ({WhenWords(w.Story[0].T)})" : "Before the town kept life stories"));
        return rows;
    }

    // The General tab: their traits, each with what it means.
    public List<(string name, string blurb)> CharacterOf(Walker w) =>
        TraitsOf(w).Where(Traits.Exists).Select(k => (Traits.Get(k).Name, Traits.Get(k).Blurb)).ToList();

    // One closing line under the General tab: their feelings, health and belly in a sentence.
    public string InspectSummary(Walker w)
    {
        string feel = Feelings(w).TrimStart(';', ' ');
        string body = w.Fading != "" ? "Fading" : w.Sick ? "Ill" : w.Hurt ? "Hurt" : "Well";
        string belly = w.Food < WeakAt ? "starving" : w.Food < HungryAt ? "hungry" : "fed";
        return (feel == "" ? "" : Cap(feel) + ". ") + $"{body} and {belly}.";
    }

    // The Bonds tab: the spouse, then each bond with how it began, then their family's feuds.
    public List<(string head, string body)> BondRows(Walker w)
    {
        var rows = new List<(string, string)>();
        var sp = SpouseOf(w);
        var wed = sp == null ? null : BondOf(w, sp.Id, "friend");
        rows.Add(("Spouse", sp == null ? "None." : $"{Link(sp)}{(wed != null ? $", married on day {wed.Day}" : "")}."));
        foreach (var b in w.Bonds.OrderByDescending(b => b.Str))
        {
            if (sp != null && b.Who == sp.Id && b.Kind == "friend") continue;
            var o = ById(b.Who);
            string strength = b.Kind == "friend" ? (b.Str >= 0.6 ? "close friend" : b.Str >= 0.3 ? "friend" : "fond of") : (b.Str >= GrudgeAt ? "will never forgive" : b.Str >= 0.3 ? "a deep grudge against" : "has words with");
            string extra = o != null && HomeOf(o) == HomeOf(w) ? " They share a home." : o == null ? " They are gone now." : "";
            rows.Add(($"{(b.Kind == "friend" ? "Friend" : "Grudge")}: {LinkOfId(b.Who)} ({strength})", $"{Cap(WhyOnPage(w, b))}, day {b.Day}.{extra}"));
        }
        if (w.Bonds.Count(b => !(sp != null && b.Who == sp.Id && b.Kind == "friend")) == 0) rows.Add(("Friends and grudges", "None just now."));
        var feuds = w.Last == "" ? new List<Feud>() : Feuds.Where(f => f.A == w.Last || f.B == w.Last).ToList();
        rows.Add(("Feuds", feuds.Count == 0 ? $"None. {Cap(Fam(w.Last))} are in no feud."
            : string.Join(" ", feuds.Select(f => $"{Cap(Fam(f.A))} against {Fam(f.B)} since day {f.Day}: {f.Why}{(f.Heat >= 1 ? ", and it runs hot" : ", cooling")}."))));
        return rows;
    }

    // The Health tab: labelled rows, then paragraphs under headings.
    public List<(string k, string v)> HealthRows(Walker w)
    {
        int y = YearsOfDot(w);
        string stage = w.Kid != 0 ? "a dotlet" : y < 30 ? "young" : y < 50 ? "in their prime" : y < 65 ? "getting on" : "old";
        var rows = new List<(string, string)> { ("Age", w.Kid != 0 ? "A dotlet" : $"{y}, {stage}") };
        string body = w.Fading != "" ? $"Fading: {w.Fading}" : w.Sick && w.Dis >= 0 ? $"Ill with the {Diseases[w.Dis].Name}" : w.Hurt ? "Hurt; in bed, being tended" : "Well";
        rows.Add(("Body", body));
        string belly = w.Food < WeakAt ? "Starving: weak and slow" : w.Food < HungryAt ? "Hungry, looking for food" : w.Food < 0.7 ? "Fed" : "Full";
        if (w.Starve > 0.05) belly += $"; empty for {DaysWords(w.Starve)}";
        rows.Add(("Belly", belly));
        int h = HomeOf(w);
        if (h >= 0 && h < Visible && Content.IsHome(Built[h])) rows.Add(("Pantry", PantryWords(h, Stock[h, (int)Good.Meals]).Replace("Pantry: ", "").TrimEnd('.')));
        return rows;
    }

    public List<(string head, string body)> HealthNotes(Walker w)
    {
        var notes = new List<(string, string)>();
        if (BodyOf(w) is { } b) notes.Add(("Chart", string.Join(" ", HealthLines(b))));
        string ill;
        if (w.Dis >= 0)
        {
            var dz = Diseases[w.Dis];
            ill = !w.Sick ? $"Carries the {dz.Name} without knowing it yet." : w.Imm >= w.Sev ? $"The {dz.Name}: getting the better of it." : w.Sev > 0.7 ? $"The {dz.Name}: gravely ill." : $"The {dz.Name}: the illness has the upper hand for now.";
        }
        else ill = "None now.";
        if (w.ImmDis >= 0 && TickNo < w.ImmUntil) ill += $" Beat the {Diseases[w.ImmDis].Name} lately and cannot catch it again before day {DayNumber + (int)Math.Ceiling((w.ImmUntil - TickNo) * TickMs / DayMs)}.";
        notes.Add(("Illness", ill));
        int falls = w.Story.Count(s => s.S.StartsWith("Fell ill"));
        int starved = w.Story.Count(s => s.S.StartsWith("Went a whole day"));
        if (falls + starved > 0) notes.Add(("In their story", $"{(falls == 0 ? "" : falls == 1 ? "Has been ill once. " : $"Has been ill {falls} times. ")}{(starved == 0 ? "" : starved == 1 ? "Has gone a whole day without food once." : $"Has gone a whole day without food {starved} times.")}".Trim()));
        return notes;
    }

    // "half a day", "about 2 days".
    static string DaysWords(double d) => d < 0.4 ? "a few hours" : d < 0.75 ? "half a day" : d < 1.5 ? "about a day" : $"about {Math.Round(d)} days";

    // "a, b and c".
    static string Listed(List<string> xs) => xs.Count switch { 0 => "", 1 => xs[0], _ => string.Join(", ", xs.Take(xs.Count - 1)) + " and " + xs[^1] };
}
