namespace Dotburg;

// One thing a dot-man can no longer do as well as before ("Walking", "slow"). Level: 1 worse than before, 2 badly.
public record HealthCan(string What, string Word, int Level);

// One thing wrong with a dot-man: where, what, more about it (may hold links), the spots it lights on the figure, how
// bad (1 or 2), and for an infection, poison or illness the race: how far it has got, and how far their body has (0..1).
public record HealthBad(string Where, string What, string More, string[] Spots, int Level, double Against = -1, double Fight = -1);

// Everything the Health tab shows, in words (0.100). Level: 0 healthy, 1 something wrong, 2 in danger.
public class HealthLook
{
    public string State = "Healthy", Worry = "Nothing wrong.", Foot = "";
    public int Level;
    public List<HealthCan> Can = new();
    public List<HealthBad> Bad = new();
}

// The Health tab's facts (0.100, the owner's pick: a list with a figure). Only what is wrong is listed. It reads the town
// and never changes it, and nothing here draws from Rng.
partial class Sim
{
    // The spots on the figure, when they are not simply the part's own key.
    static readonly string[] BothEyes = { "eyel", "eyer" }, BothEars = { "earl", "earr" }, Whole = { "all" };

    public HealthLook LookAt(Walker w)
    {
        var look = new HealthLook();
        var b = BodyOf(w);
        if (b != null) foreach (var row in BadRows(b)) look.Bad.Add(row);
        if (w.Sick && w.Dis >= 0)
            look.Bad.Insert(0, new("Illness", Cap(Diseases[w.Dis].Name), "", Whole, w.Sev > 0.7 && w.Imm < w.Sev ? 2 : 1, Clamp(w.Sev, 0, 1), Clamp(w.Imm, 0, 1)));
        look.Bad = look.Bad.OrderByDescending(r => r.Level).ThenByDescending(r => r.Where == "Heart").ToList();   // the worst first, then a weak heart; the rest keep their order
        CanDo(w, b, look.Can);
        (look.State, look.Level, look.Worry) = Verdict(w, b, look);
        look.Foot = $"{BellyWords(w)} {IllnessWords(w)}".Trim();
        return look;
    }

    // The state in a word or two, how bad it is, and the one thing to worry about most. The deadliest comes first.
    (string, int, string) Verdict(Walker w, Body? b, HealthLook look)
    {
        if (w.Fading != "") return ("Dying", 2, $"They are dying {w.Fading}.");
        if (b != null)
        {
            var wounds = b.Conds.Where(c => HurtOf(c.Kind) != null).ToList();
            if (wounds.Where(c => c.Infect >= 0).MaxBy(c => c.Infect - c.Imm) is { } inf)
                return ("In danger", 2, inf.Infect >= inf.Imm ? "The infection is winning." : "They are beating the infection.");
            if (b.Conds.FirstOrDefault(c => c.Kind == "poison") is { } p)
                return ("In danger", 2, p.Sev >= p.Imm ? "The poison is winning." : "They are beating the poison.");
            if (b.Blood < 0.5) return ("In danger", 2, "They have lost a lot of blood.");
            if (wounds.Any(c => c.TendAt >= 0)) return ("Hurt", 2, "They are bleeding, and nobody has tended them yet.");
            if (b.Conds.FirstOrDefault(c => c.Kind == "growth" && c.Sev >= 0.35) is { } g)
                return ("In danger", 2, $"The biggest worry is a growth in the {PartOf(g.Part).Name}.");
        }
        if (w.Sick && w.Dis >= 0)
            return w.Imm >= w.Sev ? ("Ill", 1, $"They are beating the {Diseases[w.Dis].Name}.")
                : (w.Sev > 0.7 ? "In danger" : "Ill", w.Sev > 0.7 ? 2 : 1, $"The {Diseases[w.Dis].Name} is winning.");
        if (w.Food < WeakAt) return ("Starving", 2, "They need food, and soon.");
        if (b != null)
        {
            bool mending = b.Conds.Any(c => HurtOf(c.Kind) != null);
            string worry = Has(b, "heart") ? "The biggest worry is a weak heart." : Has(b, "frail") ? "They are frail, and heal slowly."
                : Has(b, "stroke") ? "A stroke left one side weak." : "";
            if (mending) return ("On the mend", 1, worry != "" ? worry : "The wounds are tended and closing.");
            if (worry != "") return ("Ailing", 1, worry);
            if (look.Bad.Count > 0) return ("Well enough", 1, "Old complaints, nothing that will kill them.");
        }
        if (look.Can.Count > 0) return ("Healthy", 0, "Nothing wrong but their years.");
        return ("Healthy", 0, "Nothing wrong.");
    }

    // What they do worse than before, in words. Only walking is really slowed in the town; the rest follows from the complaint.
    void CanDo(Walker w, Body? b, List<HealthCan> can)
    {
        if (w.Food < WeakAt) can.Add(new("Walking", "weak from hunger", 2));
        else if (b != null ? Limps(b) : w.Kid == 0 && YearsOfDot(w) >= 70) can.Add(new("Walking", "slow", 1));
        if (b == null) return;
        // A part that is gone, or that has an open wound or a lasting mark on it.
        bool Lost(string part) => b.Conds.Any(c => c.Kind == "lost" && c.Part == part);
        bool Hurt(string part) => b.Conds.Any(c => c.Part == part && (HurtOf(c.Kind) != null || c.Kind == "scar"));
        int eyes = new[] { "eyel", "eyer" }.Count(e => Lost(e) || b.Conds.Any(c => c.Part == e && HurtOf(c.Kind) != null));
        if (eyes == 2) can.Add(new("Sight", "blind", 2));
        else if (eyes == 1) can.Add(new("Sight", "one eye", 1));
        else if (Has(b, "eyes")) can.Add(new("Sight", "cloudy", 1));
        if (Has(b, "ears")) can.Add(new("Hearing", "poor", 1));
        int hands = (Lost("handl") || Lost("arml") ? 1 : 0) + (Lost("handr") || Lost("armr") ? 1 : 0);
        if (hands == 2) can.Add(new("Hands", "none", 2));
        else if (hands == 1) can.Add(new("Hands", "one hand", 1));
        else if (new[] { "handl", "handr", "arml", "armr" }.Any(Hurt)) can.Add(new("Hands", "clumsy", 1));
        if (new[] { "lungl", "lungr" }.Any(p => Lost(p) || Hurt(p))) can.Add(new("Breath", "short", 1));
        if (b.Blood < 0.85) can.Add(new("Blood", b.Blood < 0.5 ? "very low" : "low", b.Blood < 0.5 ? 2 : 1));
    }

    // What is wrong, part by part. Wounds of one kind on one part share a row, and so do marks; a growth not found yet is not told.
    IEnumerable<HealthBad> BadRows(Body b)
    {
        foreach (var g in b.Conds.Where(c => HurtOf(c.Kind) != null).GroupBy(c => (c.Kind, c.Part)))
        {
            var worst = g.OrderByDescending(c => c.Infect).ThenByDescending(c => c.TendAt).ThenByDescending(c => c.Sev).First();
            string noun = Cap(HurtOf(worst.Kind)!.Noun), more = string.Join(" ", g.Select(From).Distinct());
            if (g.Count() > 1 && !noun.EndsWith('s')) noun += "s";
            string state = worst.Infect >= 0 ? "infected" : worst.TendAt >= 0 ? "not tended yet" : worst.Sev < 0.2 ? "nearly healed" : "bandaged";
            yield return new(Cap(PartOf(worst.Part).Name), $"{noun}, {state}", more, new[] { worst.Part }, worst.Infect >= 0 || worst.TendAt >= 0 ? 2 : 1,
                worst.Infect >= 0 ? Clamp(worst.Infect, 0, 1) : -1, worst.Infect >= 0 ? Clamp(worst.Imm, 0, 1) : -1);
        }
        foreach (var c in b.Conds)
        {
            string since = $"For life, since day {DayOf(c.Since)}.";
            switch (c.Kind)
            {
                case "poison": yield return new("Poison", "In the blood", From(c), Whole, 2, Clamp(c.Sev, 0, 1), Clamp(c.Imm, 0, 1)); break;
                case "growth" when c.Sev >= 0.35: yield return new(Cap(PartOf(c.Part).Name), "A growth", "It is spreading.", new[] { c.Part }, 2); break;
                case "heart":
                    yield return new("Heart", "Weak", b.Attacks == 0 ? "For life. It could give out." : $"For life. Has given out {Times(b.Attacks)} already.", new[] { "heart" }, 1);
                    break;
                case "stroke": yield return new("One side", "Weak since a stroke", since, new[] { "side" }, 1); break;
                case "frail": yield return new("Whole body", "Frail", since, Whole, 1); break;
                case "back": yield return new("Back", "Bad back", since, new[] { "back" }, 1); break;
                case "eyes": yield return new("Eyes", "Cataracts", since, BothEyes, 1); break;
                case "ears": yield return new("Ears", "Poor hearing", since, BothEars, 1); break;
            }
        }
        // Marks of one kind on one part share a row too (0.100.1).
        foreach (var g in b.Conds.Where(c => c.Kind is "lost" or "scar").GroupBy(c => (c.Kind, c.Part)))
        {
            var p = PartOf(g.Key.Part);
            string mark = Cap(g.Key.Kind == "lost" ? p.Lost : p.Bad);
            if (mark == "Scar" && g.Count() > 1) mark = "Scars";
            yield return new(Cap(p.Name), mark, string.Join(" ", g.Select(From).Distinct()), new[] { g.Key.Part }, 1);
        }
    }

    static int DayOf(double t) => (int)Math.Floor(t / DayMs) + 1;

    // Where a wound or mark came from: who dealt it, else what happened, and the day it began ("Hilde van Hal, day 66.").
    string From(Cond c)
    {
        string who = c.By != 0 ? LinkOfId(c.By) : c.Why.StartsWith("surgery for ") ? $"Cut open to take out {c.Why["surgery for ".Length..]}" : Cap(c.Why);
        return who == "" ? $"Day {DayOf(c.Since)}." : $"{who}, day {DayOf(c.Since)}.";
    }

    string BellyWords(Walker w)
    {
        string belly = w.Food < WeakAt ? "Starving" : w.Food < HungryAt ? "Hungry, looking for food" : w.Food < 0.7 ? "Fed" : "Full";
        return belly + (w.Starve > 0.05 ? $"; empty for {DaysWords(w.Starve)}." : ".");
    }

    // Illness in a line: none, one they do not know of, or one they cannot catch again yet. One they lie ill with has a row.
    string IllnessWords(Walker w)
    {
        string ill = w.Sick ? "" : w.Dis >= 0 ? $"Carries the {Diseases[w.Dis].Name} without knowing it yet." : "No illness.";
        if (w.ImmDis >= 0 && TickNo < w.ImmUntil) ill += $" Cannot catch the {Diseases[w.ImmDis].Name} again before day {DayNumber + (int)Math.Ceiling((w.ImmUntil - TickNo) * TickMs / DayMs)}.";
        return ill;
    }

    // ---------- tests ----------

    // What must hold for ages: a leader or former leader is as old on their page as in their health (0.100). Null while it does.
    public string? TwoAges()
    {
        foreach (var b in Bodies)
            if (ById(b.Id) is { Kid: 0 } w && YearsOfDot(w) != (int)YearsOf(b)) return $"{DotName(w)}: {YearsOfDot(w)} and {YearsOf(b)}";
        return null;
    }

    // What must hold on every Health page (0.100.1): no line twice, and no red line under a calmer headline. Null while it does.
    public string? OddPage()
    {
        foreach (var b in Bodies)
        {
            if (ById(b.Id) is not { } w) continue;
            var look = LookAt(w);
            if (look.Bad.GroupBy(r => (r.Where, r.What, r.More)).FirstOrDefault(g => g.Count() > 1) is { } g) return $"{DotName(w)}: twice {g.Key.Where}, {g.Key.What}";
            if (look.Bad.FirstOrDefault(r => r.Level > look.Level) is { } red) return $"{DotName(w)}: {look.State}, yet {red.Where} {red.What} is worse";
        }
        return null;
    }

    // Test only: two bad wounds from a known attacker heal, and the scar and the lost hand must keep who dealt them and when.
    // Null when they do.
    public string? TestMarks()
    {
        var two = Walkers.Where(x => !x.Gone && x.Kind == "" && x.Kid == 0).Take(2).ToList();
        if (two.Count < 2) return "too few dot-men to test with";
        var b = EnsureBody(two[0], CitizenFirst(two[0]));
        b.Conds.Clear();
        double dealt = Age;
        foreach (var (part, peak) in new[] { ("legl", 0.8), ("legl", 0.8), ("handr", 1.0) })
            b.Conds.Add(new Cond { Kind = "stab", Part = part, Sev = 0.3, Peak = peak, Since = Age, Why = "an attempt on their life", By = two[1].Id });
        for (int i = 0; i < 2000 && Bodies.Contains(b) && b.Conds.Any(c => c.Kind == "stab"); i++) StepHealthOnly();
        if (!Bodies.Contains(b)) return "the patient died first";
        var marks = b.Conds.Where(c => c.Kind is "scar" or "lost").ToList();
        if (marks.Count != 3) return $"{marks.Count} marks instead of 3";
        if (marks.Any(c => c.By != two[1].Id)) return "the attacker is forgotten";
        if (marks.Any(c => c.Since != dealt)) return "the day moved to when it healed";
        int rows = LookAt(two[0]).Bad.Count(r => r.Where == Cap(PartOf("legl").Name));
        return rows == 1 ? null : $"{rows} rows for two scars on one leg";
    }

    // Test only: ten new leaders in a row, each of whom must be as old in office as the day before. Null when they are.
    public string? TestOwnAge()
    {
        for (int i = 0; i < 10; i++)
        {
            foreach (var w in Walkers) if (double.IsNaN(w.Born)) GiveAge(w);
            var ages = Walkers.Where(w => w.Kid == 0).ToDictionary(w => w.Id, YearsOfDot);
            TestNewLeader();
            if (LeaderWalker is { Kid: 0 } lw && ages.TryGetValue(lw.Id, out int was) && YearsOfDot(lw) != was) return $"{DotName(lw)}: {was} became {YearsOfDot(lw)}";
        }
        return null;
    }

    // Test only: the leader as a patient for a picture of the Health tab (healthy, old or wounded); returns their id.
    public int TestPatient(string kind)
    {
        var w = LeaderWalker ?? Walkers.First(x => !x.Gone && x.Kind == "");
        var b = EnsureBody(w, Leader?.Name ?? CitizenFirst(w));
        var foe = Walkers.First(x => !x.Gone && x.Kind == "" && x != w);
        b.Conds.Clear();
        (b.Blood, b.Attacks, w.Hurt, w.Food) = (1, 0, false, 0.9);
        if (kind == "old")
        {
            SetAge(w, b, 72);
            b.Conds.Add(new Cond { Kind = "heart", Since = Age });
            b.Conds.Add(new Cond { Kind = "stroke", Since = Age });
            b.Conds.Add(new Cond { Kind = "ears", Since = Age });
            b.Conds.Add(new Cond { Kind = "surgery", Part = "kidney", Sev = 0.15, Peak = 0.45, Since = Age, Why = "surgery for a growth in the kidney" });
        }
        if (kind == "wounded")
        {
            const string why = "an attempt on their life";
            b.Blood = 0.7;
            w.Hurt = true;
            b.Conds.Add(new Cond { Kind = "stab", Part = "torso", Sev = 0.6, Infect = 0.82, Imm = 0.58, Since = Age, Why = why, By = foe.Id });
            b.Conds.Add(new Cond { Kind = "stab", Part = "eyel", Sev = 0.5, Since = Age, Why = why, By = foe.Id });
            b.Conds.Add(new Cond { Kind = "stab", Part = "armr", Sev = 0.4, Since = Age, Why = why });
            b.Conds.Add(new Cond { Kind = "stab", Part = "armr", Sev = 0.3, Since = Age, Why = why });
        }
        return w.Id;
    }
}
