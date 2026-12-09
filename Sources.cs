using System.Text.RegularExpressions;

namespace Dotburg;

// Sources (0.99; hearsay from 0.87 to 0.98): who told the leader each standing reason for the mood or for a sister's
// regard, and when. Since hearsay went (owner, 2026-12-07) the news is always true and on time: the tips show the
// sim's own reasons and numbers, and this only keeps the source under each one (the leader's own eyes, the steward,
// the physician, the spymaster, a friend, the chronicler, talk in the market, letters or travellers).
// Nothing here draws from Rng or changes the town.

// Where the leader heard one standing reason for the mood or for a sister's regard.
sealed class Report
{
    public string Text = "";     // the reason as first told (the spymaster passes it on in these words)
    public string Teller = "";   // who told it; "" when the leader sees it with their own eyes
    public string Job = "";      // the council job that told it (steward, physician, spymaster), "" for anyone else (0.88)
    public double Heard;         // Age when the leader was told; -1 when it was already known when the session began
    public bool Passed;          // the spymaster has passed it on in the Messenger (0.88)
}

partial class Sim
{
    public readonly Dictionary<string, Report> MoodHeard = new();   // mood reasons by key (numbers stripped)
    public readonly Dictionary<string, Report> SisHeard = new();    // "sister|reason" -> report
    string? hearStamp;                                              // town and leader the sources belong to

    const double HourMs = DayMs / 24;

    // A reason's key: its words without numbers, so "3 sick in bed" and "5 sick in bed" are the same reason.
    public static string KeyOf(string why) => Regex.Replace(why, @"\d+%?", "#");

    // One step: note a source for every standing reason that has none yet, and forget the ones that are over.
    void StepSources()
    {
        string stamp = $"{Name}|{Founded}|{LeaderWalker?.Id ?? 0}";
        bool warm = false;
        if (stamp != hearStamp)
        {
            // After a load the leader already knew (when is unknown); a new leader or town is told everything now.
            warm = hearStamp == null;
            MoodHeard.Clear(); SisHeard.Clear();
            hearStamp = stamp;
        }
        StepMoodSources(warm);
        StepSisSources(warm);
        SpyWord(warm);
    }

    // Each mood reason gets its teller the first time it stands. A council seat keeps reporting what it carries, so
    // when the seat changes hands (or empties, or the rule renames it) the new holder tells it afresh.
    void StepMoodSources(bool warm)
    {
        var seen = new HashSet<string>();
        foreach (var (why, d) in MoodParts())
        {
            if (Math.Abs(d) < 0.005) continue;
            string k = KeyOf(why);
            if (!seen.Add(k)) continue;
            var (teller, job) = MoodTeller(k);
            if (MoodHeard.TryGetValue(k, out var r))
            {
                if ((r.Job != "" || job != "") && (r.Teller, r.Job) != (teller, job))
                    (r.Teller, r.Job, r.Heard) = (teller, job, Age);   // not passed on again in the Messenger
                continue;
            }
            MoodHeard[k] = new Report { Text = why, Teller = teller, Job = job, Heard = warm ? -1 : Age };
        }
        foreach (var k in MoodHeard.Keys.Where(k => !seen.Contains(k)).ToList()) MoodHeard.Remove(k);
    }

    // Who tells a mood reason: the leader's own eyes for what anyone can see, the steward for stores, crowding and
    // coffers, the physician for illness, and gossip for feelings about the leader, feuds and walks. An empty seat
    // tells nothing, so its news comes as gossip (0.89.1).
    (string teller, string job) MoodTeller(string k)
    {
        if (k.Contains("hungry") || k.Contains("starving") || k.StartsWith("Fear of running out") || k.StartsWith("Crowded") || k.StartsWith("The coffers"))
            if (HolderOf("steward") != null) return (NpcTitle("steward"), "steward");
            else return Gossip();
        if (k.Contains("sick in bed") || k.StartsWith("Sick houses"))
            if (HolderOf("physician") != null) return (NpcTitle("physician"), "physician");
            else return Gossip();
        if (k.StartsWith("The leader is") || k.StartsWith("A feud") || k.StartsWith("Walks in the grove")) return Gossip();
        return ("", "");
    }

    // Gossip reaches the leader through the spymaster (0.88), else their closest friend, else the chronicler, else
    // market talk.
    (string teller, string job) Gossip()
    {
        var lw = LeaderWalker;
        if (HolderOf("spymaster") != null) return (NpcTitle("spymaster"), "spymaster");
        var friend = lw?.Bonds.Where(b => b.Kind == "friend" && ById(b.Who) is { Gone: false }).OrderByDescending(b => b.Str).FirstOrDefault();
        if (friend != null) return ($"your friend {CitizenFirst(ById(friend.Who)!)}", "");
        if (Chronicler is { } c && c != lw) return ($"{CitizenFirst(c)}, who keeps the chronicle", "");
        return ("talk in the market", "");
    }

    // The spymaster passes on what they hear in the Messenger as it reaches the leader, at most one a quarter day;
    // anything else they carried shows only in the tips.
    // A reason that drops out and comes back (walks in the grove stop in a storm) is not news again for 5 days (0.90.1).
    double spyTold = -DayMs;
    readonly Dictionary<string, double> spySaid = new();
    void SpyWord(bool warm)
    {
        foreach (var (k, r) in MoodHeard)
        {
            if (r.Job != "spymaster" || r.Passed) continue;
            r.Passed = true;
            if (warm || Age - spyTold < DayMs / 4) continue;
            if (spySaid.TryGetValue(k, out var said) && Age - said < 5 * DayMs) continue;
            spyTold = Age;
            spySaid[k] = Age;
            Npc("spymaster", G.Harsh >= 0.6 ? "inform" : "word", false, SpyTale(r.Text));
        }
    }

    // A mood reason as street talk (0.90.1): the tips' short labels read as gossip, not as a list entry.
    // The grove walk names a real pair seen there (0.90.2), else stays nameless.
    string SpyTale(string why)
    {
        if (why == "Walks in the grove")
            return GrovePair() is { } pair ? $"{pair} were out walking in the grove, and happier for it" : "folk are out walking in the grove, and happier for it";
        if (why.StartsWith("The leader is ")) return $"they call you {why["The leader is ".Length..]}";
        if (why.StartsWith("A feud between ")) return $"there's bad blood between {why["A feud between ".Length..]}";
        return why.Length > 1 ? char.ToLowerInvariant(why[0]) + why[1..] : why;
    }

    // A living grown-up pair of townsfolk bound by marriage or friendship, picked by a hash of the day (no Rng), named
    // as "the Millers" when they share a family name, else by both first names; null when the town has no such pair.
    string? GrovePair()
    {
        bool Ok(Walker? w) => w is { Gone: false, Lead: false, Kid: 0 } && w.Kind == "";
        var pairs = new List<(Walker a, Walker b)>();
        foreach (var a in Walkers)
        {
            if (!Ok(a)) continue;
            foreach (var bd in a.Bonds)
                if (bd.Kind == "friend" && bd.Who > a.Id && (bd.Who == a.Spouse || bd.Str >= 0.3) && ById(bd.Who) is { } b && Ok(b))
                    pairs.Add((a, b));
        }
        if (pairs.Count == 0) return null;
        var married = pairs.Where(p => p.a.Spouse == p.b.Id).ToList();
        var pool = married.Count > 0 ? married : pairs;   // couples first, as the owner asked
        var (x, y) = pool[(int)(Trait01(DayNumber, 4071) * pool.Count) % pool.Count];
        if (x.Last != "" && x.Last == y.Last)
        {
            string l = x.Last;
            return "the " + (l.EndsWith("s") || l.EndsWith("x") || l.EndsWith("z") || l.EndsWith("ch") || l.EndsWith("sh") ? l + "es" : l + "s");
        }
        return $"{CitizenFirst(x)} and {CitizenFirst(y)}";
    }

    // News of the sisters: their ruler's traits come with travellers, the rest in their letters; a shared rule and
    // old neighbourly ties need no telling.
    void StepSisSources(bool warm)
    {
        var seen = new HashSet<string>();
        foreach (var s in Sisters)
            foreach (var (why, d) in RelParts(s))
            {
                if (Math.Abs(d) < 0.005) continue;
                string k = $"{s.Name}|{why}";
                if (!seen.Add(k) || SisHeard.ContainsKey(k)) continue;
                string teller = why.StartsWith("Their ruler is") ? "travellers' talk"
                    : why is "Neighbourly goodwill" or "We live under the same rule" ? "" : "their letters";
                SisHeard[k] = new Report { Text = why, Teller = teller, Heard = warm ? -1 : Age };
            }
        foreach (var k in SisHeard.Keys.Where(k => !seen.Contains(k)).ToList()) SisHeard.Remove(k);
    }

    // Who told a mood reason and when, for the line under it in the tip: "" when the leader saw it themselves.
    public string MoodSource(string why) => SourceWords(MoodHeard.GetValueOrDefault(KeyOf(why)));
    public string SisSource(Sister s, string why) => SourceWords(SisHeard.GetValueOrDefault($"{s.Name}|{why}"));

    string SourceWords(Report? r)
    {
        if (r == null || r.Teller == "") return "";
        string who = char.ToUpperInvariant(r.Teller[0]) + r.Teller[1..];
        return r.Heard < 0 ? who : $"{who}, {HeardWhen(r)}";
    }

    // When a report reached the leader, in words.
    public string HeardWhen(Report r)
    {
        int hours = (int)((Age - r.Heard) / HourMs);
        return hours < 1 ? "just now" : hours < 2 ? "an hour ago" : hours < 24 ? $"{hours} hours ago" : hours < 48 ? "yesterday" : $"{hours / 24} days ago";
    }

    // ---------- people ----------
    // How the leader knows a dot-man, for the tag after their name: "" for a stranger, else why ("you", "your
    // spouse", "your friend", ...). Since 0.99 everyone's traits and feelings show; this only names the tie.
    public string KnownAs(Walker w)
    {
        var lw = LeaderWalker;
        if (lw == null) return "";   // settlers with no leader yet
        if (w == lw) return "you";
        if (lw.Spouse == w.Id) return "your spouse";
        if (BondOf(lw, w.Id, "friend") != null) return "your friend";
        if (BondOf(lw, w.Id, "grudge") != null) return "your foe";
        if (SeatHeldBy(w) is { } seat) return $"your {SeatWord(seat.Role)}";   // the leader knows their council well (0.88)
        if (w.Last != "" && w.Last == lw.Last) return "your kin";
        if (w.Id == ChroniclerId) return "keeps the chronicle";
        return "";
    }

    // Soak summary: how many standing reasons have a source, by teller.
    public string SourcesLine()
    {
        string By(IEnumerable<Report> rs) => string.Join(", ", rs.GroupBy(r => r.Job != "" ? r.Job : r.Teller == "" ? "seen" : r.Teller.StartsWith("your friend") ? "a friend" : r.Teller.Contains("chronicle") ? "the chronicler" : r.Teller)
            .OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()}"));
        var mood = MoodParts().Where(p => Math.Abs(p.D) >= 0.005).Select(p => KeyOf(p.Why)).Distinct().ToList();
        return $"mood reasons {mood.Count}, with a source {mood.Count(MoodHeard.ContainsKey)} ({By(MoodHeard.Values)}); "
            + $"sister reasons {SisHeard.Count} ({By(SisHeard.Values)}); mood {Mood * 100:F0}";
    }
}
