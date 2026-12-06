namespace Dotburg;

// One quarter-day of the town's record (0.97): the true numbers the town overview charts. Saved. Counts of what
// happened (born, died, came, left) are since the sample before; the rest is the town as it stood.
class Tally
{
    public double T { get; set; }    // town clock (Age) at the sample
    public int P { get; set; }       // grown dot-men
    public int K { get; set; }       // dotlets
    public int B { get; set; }       // born since the last sample
    public int D { get; set; }       // died (all causes)
    public int Di { get; set; }      // ...of illness
    public int Dh { get; set; }      // ...of hunger
    public int L { get; set; }       // left: moved away, led away, went to the war
    public int C { get; set; }       // came: newcomers, settlers, refugees, soldiers home
    public double F { get; set; }    // days of food in store
    public int H { get; set; }       // hungry
    public int S { get; set; }       // sick in bed
    public double M { get; set; }    // mood, 0..1
    public double R { get; set; }    // the sisters' regard for us, average, -1..1 (0 with no sisters)
    public int Ns { get; set; }      // sisters
    public int Fr { get; set; }      // friendships (each counted once per holder)
    public int Gr { get; set; }      // grudges
    public int Fe { get; set; }      // feuds between families
    public double G { get; set; }    // gold in the treasury
}

// The town's record (0.97): a sample every quarter day while the town runs, kept for the town overview page
// (OverviewUi.cs). Reading the town never draws from Rng and never changes it. When the record is full the older
// half is merged in pairs, so the whole life of the town stays at a coarser grain. A charter or a new region starts
// a fresh record (the old town keeps its own).
partial class Sim
{
    public const double TallyMs = DayMs / 4;
    public const int TallyKept = 480;            // 120 days at full grain
    public List<Tally> Tallies = new();
    double nextTally = -1;                       // Age of the next sample
    int tBorn, tDied, tIll, tHunger, tLeft;      // since the last sample; not saved
    int lastFolk = -1;                           // townsfolk at the last sample, to work out who came
    int tallyLost;                               // soak check: dot-men the counts could not account for (should stay 0)

    // Called from Birth.
    void CountBirth() => tBorn++;

    // Called from Tick for each townsman just gone: died or left, by how they went.
    void CountGone(Walker w)
    {
        if (w.Kind != "") return;
        string e = w.End;
        // "Went while Mayor" (Unseat) no longer happens for a death: every death sets its own ending first; it would count as one.
        if (e == "" || e.StartsWith("Left") || e == "Went to the war" || e.StartsWith("Led away")) { tLeft++; return; }
        tDied++;
        if (e.Contains("hunger")) tHunger++;
        else if (Diseases.Any(d => e.Contains(d.Name))) tIll++;
    }

    // Called every tick: take a sample when the quarter day turns.
    void StepTally()
    {
        if (nextTally < 0) { nextTally = (Math.Floor(Age / TallyMs) + 1) * TallyMs; lastFolk = Folk(); return; }
        if (Age < nextTally) return;
        nextTally = (Math.Floor(Age / TallyMs) + 1) * TallyMs;
        Tallies.Add(TallyNow());
        tallyLost += Math.Max(0, lastFolk + tBorn + Tallies[^1].C - tDied - tLeft - Folk());
        lastFolk = Folk();
        tBorn = tDied = tIll = tHunger = tLeft = 0;
        if (Tallies.Count > TallyKept) ThinTallies();
    }

    // Townsfolk still on the list: one gone this tick is counted as died or left at the start of the next tick, so
    // until then they still count here, or the sample would lose them for a quarter day.
    int Folk() => Walkers.Count(w => w.Kind == "");

    // The town as it stands, with what happened since the last sample; changes nothing (the page draws it as "now").
    public Tally TallyNow()
    {
        var folk = Walkers.Where(w => w.Kind == "").ToList();
        int came = lastFolk < 0 ? 0 : Math.Max(0, folk.Count - lastFolk - tBorn + tDied + tLeft);
        return new Tally
        {
            T = Age, P = folk.Count(w => w.Kid == 0), K = folk.Count(w => w.Kid != 0),
            B = tBorn, D = tDied, Di = tIll, Dh = tHunger, L = tLeft, C = came,
            F = Math.Round(Math.Max(0, FoodDays), 2), H = HungryCount, S = folk.Count(w => w.Sick),
            M = Math.Round(Mood, 3), Ns = Sisters.Count, R = Sisters.Count == 0 ? 0 : Math.Round(Sisters.Average(RelOf), 3),
            Fr = folk.Sum(w => w.Bonds.Count(b => b.Kind == "friend")), Gr = folk.Sum(w => w.Bonds.Count(b => b.Kind == "grudge")),
            Fe = Feuds.Count, G = Math.Round(Gold, 1),
        };
    }

    // The record is full: merge the older half in pairs (counts add up, the later state stands).
    void ThinTallies()
    {
        int half = Tallies.Count / 2 & ~1;
        var merged = new List<Tally>();
        for (int i = 0; i < half; i += 2)
        {
            var a = Tallies[i]; var b = Tallies[i + 1];
            b.B += a.B; b.D += a.D; b.Di += a.Di; b.Dh += a.Dh; b.L += a.L; b.C += a.C;
            merged.Add(b);
        }
        Tallies = merged.Concat(Tallies.Skip(half)).ToList();
    }

    // A new town (charter, new region) starts its own record.
    void ResetTallies()
    {
        Tallies.Clear();
        nextTally = -1;
        tBorn = tDied = tIll = tHunger = tLeft = 0;
        lastFolk = -1;
    }

    // After a load: the saved record, from the next quarter day on.
    public void RestoreTallies(List<Tally>? saved)
    {
        Tallies = saved ?? new();
        nextTally = -1;
    }

    // Soak check: how many samples, and the town at the first and the last.
    public string TalliesLine()
    {
        if (Tallies.Count == 0) return "no samples";
        var a = Tallies[0]; var z = Tallies[^1];
        return $"{Tallies.Count} samples, day {(int)(a.T / DayMs) + 1} to {(int)(z.T / DayMs) + 1}; dot-men {a.P + a.K} to {z.P + z.K}; "
            + $"born {Tallies.Sum(t => t.B)}, died {Tallies.Sum(t => t.D)} (illness {Tallies.Sum(t => t.Di)}, hunger {Tallies.Sum(t => t.Dh)}), "
            + $"came {Tallies.Sum(t => t.C)}, left {Tallies.Sum(t => t.L)}; most sick {Tallies.Max(t => t.S)}, least food {Tallies.Min(t => t.F):F1} days; unaccounted {tallyLost} (should be 0)";
    }
}
