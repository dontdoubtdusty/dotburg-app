using System.Numerics;
using ImGuiNET;
using Raylib_cs;

namespace Dotburg;

// The town overview (0.97, plan step 2): View > Town overview, or a click on the ledger's title, turns the Messenger
// into the town's page, as a dot-man's page does (InspectUi.cs). Since 0.98 it has three tabs: Story (the town's
// true story a season at a time, with what happened since you last looked on top; Record.cs), Faces (who stands out
// now, each a link to their page) and Record (0.97's charts of the town's record, History.cs, with the true numbers
// under them). Nothing covers the town. When the window is too narrow for the Messenger, the same page opens in a
// modal window of its own.
public partial class Program
{
    partial class App
    {
        static readonly string[] OverviewMain = { "Story", "Faces", "Record" };
        static readonly string[] OverviewTabs = { "People", "Food", "Health", "Relations" };
        bool overviewOpen;
        int overviewMain;            // Story, Faces or Record
        int overviewTab;             // the Record tab's chart
        double bandFrom = -1;        // "since you last looked": the mark the Story tab found when it opened
        bool storyMarked;            // the Story tab has moved the mark since the page opened
        readonly HashSet<int> openChapters = new();   // chapters whose "read on" is unfolded

        // One line or bar set on a chart: its name for the key and the tip, how to read it off a sample, its colour.
        record Series(string Name, Func<Tally, double> F, int Col, bool Fill = false, bool Bar = false);

        void OpenOverview()
        {
            if (inspectOpen) CloseInspect();
            overviewOpen = true;
            overviewMain = 0;
            storyMarked = false;
            openChapters.Clear();
            pickRank = -1;
            listTop = true;
        }

        void CloseOverview()
        {
            overviewOpen = false;
            scrollToEnd = true;   // the talk may have moved on while the page was up
        }

        // The fallback when the window is too narrow for the Messenger: the same page in a modal window.
        void OverviewBox()
        {
            float sw = Raylib.GetScreenWidth(), sh = Raylib.GetScreenHeight(), line = ImGui.GetTextLineHeight();
            var dl = ModalBack("overviewBlock", sw, sh);
            float fw = MathF.Min(sw - 24, MathF.Max(460, line * 30)), fh = MathF.Min(sh - 24, MathF.Max(560, line * 42));
            var fa = Px((sw - fw) / 2, (sh - fh) / 2);
            var fb = fa + new Vector2(fw, fh);
            XpWindowOn(dl, fa, fb, $"{sim.Name}: town overview");
            var sk = LeaderScheme();
            SkinBack(dl, new Vector2(fa.X + Bd, fa.Y + Bd + TitleH), fb - new Vector2(Bd, Bd), sk);
            OverviewPage(dl, fa.X + Bd + Pad, fb.X - Bd - Pad, fa.Y + Bd + TitleH + Pad, fb.Y - Bd - Pad, sk, true, true);
            ImGui.End();
        }

        // The town's page between x0 and x1, from y down to bottom (boxed: inside the fallback window). Returns the
        // status line.
        string OverviewPage(ImDrawListPtr dl, float x0, float x1, float y, float bottom, MsnScheme sk, bool live, bool boxed = false)
        {
            float line = ImGui.GetTextLineHeight();
            bool back = live && BirbEngine.Input.IsKeyPressed(KeyboardKey.Escape);
            var ts = sim.Tallies.Append(sim.TallyNow()).ToList();
            var now = ts[^1];

            // The town where the leader sits: a little chart for a picture, its name and size, and how far back the record goes.
            y = PageTop(dl, x0, x1, y, sk, live, ChartIcon, sim.Name, $"({Sim.TierNames[Math.Clamp(sim.Tier - 1, 0, 3)].ToLowerInvariant()})",
                $"{now.P + now.K} dot-men on day {sim.DayNumber}", ref back);

            float boxH = line + 22, bh = line + 10, tabH = line + 8;
            PageTabs(dl, x0, y, OverviewMain, ref overviewMain, sk, live);
            y += tabH;
            string foot = overviewMain switch { 0 => "The town's true story.", 1 => $"Who stands out in {sim.Name} now.", _ => "True numbers, every quarter day." };

            if (overviewMain < 2)
            {
                // Story or Faces: one page of words from the tabs down to the bottom row.
                var sa = Px(x0, y);
                var sb = Px(x1, bottom - Pad - boxH - Gap);
                Pane(dl, sa, sb, sk, Paper, 3);
                if (!boxed) Area("townWords", sa, sb);
                ScrollField(dl, "townWordsC" + overviewMain, sa, sb, (cdl, o, W) => overviewMain == 0 ? StoryPage(cdl, o, W, live) : FacesPage(cdl, o, W), false);
                if (!boxed) ImGui.End();
            }
            else RecordPage(dl, x0, x1, y + 4, bottom - Pad - boxH - Gap, sk, live, ts, boxed);

            // Where the typing box was: what this page is, and the way back.
            var kA = new Vector2(x0, bottom - Pad - boxH);
            var kB = new Vector2(x1, bottom - Pad);
            Pane(dl, kA, kB, sk);
            string bl = "Back to contacts";
            float bbw = ImGui.CalcTextSize(bl).X + 28;
            var bA = Px(kB.X - bbw - 6, kA.Y + (boxH - bh) / 2);
            if (GlossButton(dl, bA, bA + new Vector2(bbw, bh), bl, sk, live)) back = true;
            dl.PushClipRect(kA, new Vector2(bA.X - 8, kB.Y), true);
            dl.AddText(Px(kA.X + 10, kA.Y + (boxH - line) / 2), U(Shade), foot);
            dl.PopClipRect();

            if (linkGo != 0) { int go = linkGo; linkGo = 0; OpenInspectId(go); return $"Looking at {inspectName}."; }   // a name on the page
            if (back) CloseOverview();
            int unread = Contacts().Sum(r => r.Unread);
            return $"Looking at {sim.Name}." + (unread > 0 ? $" {unread} new message{(unread == 1 ? "" : "s")} in Contacts." : "");
        }

        // The Story tab: what happened since you last looked, then the chapters, newest first. Returns the height used.
        float StoryPage(ImDrawListPtr dl, Vector2 o, float W, bool live)
        {
            float line = ImGui.GetTextLineHeight(), y = 0;
            // Opening the tab moves the mark, once per opening, so the band stays while you read.
            if (!storyMarked) { bandFrom = sim.StorySeen; sim.StorySeen = sim.Age; storyMarked = true; }
            string Day(TownLine l) => Sim.WhenWords(l.T) + ":";

            // Since you last looked: a band on top, measured first so its colour can go behind it.
            var since = sim.SinceSeen(bandFrom);
            string head = $"Since you last looked ({Sim.WhenWords(bandFrom).ToLowerInvariant()})";
            var shown = since.TakeLast(6).ToList();
            float BandBody(bool draw)
            {
                float yy = y + 6;
                yy += Rich(dl, new Vector2(o.X + 8, o.Y + yy), W - 16, head, Navy, draw, true) + 2;
                if (since.Count == 0) yy += Rich(dl, new Vector2(o.X + 8, o.Y + yy), W - 16, "Nothing new in the story since then.", Shade, draw);
                if (since.Count > shown.Count) yy += Rich(dl, new Vector2(o.X + 8, o.Y + yy), W - 16, $"{since.Count - shown.Count} earlier, in the chapters below.", Shade, draw);
                foreach (var l in shown)
                {
                    yy += Rich(dl, new Vector2(o.X + 8, o.Y + yy), W - 16, Day(l), Shade, draw);
                    yy += Rich(dl, new Vector2(o.X + 20, o.Y + yy), W - 28, l.S, Ink, draw) + 2;
                }
                return yy + 6;
            }
            if (bandFrom >= 0)   // the first look at a story has nothing to compare with: the chapters are all new
            {
                float bandEnd = BandBody(false);
                dl.AddRectFilled(Px(o.X, o.Y + y), Px(o.X + W, o.Y + bandEnd), U(0xfff6d5));
                dl.AddRect(Px(o.X, o.Y + y), Px(o.X + W, o.Y + bandEnd), U(0xe3c77a));
                y = BandBody(true) + 12;
            }

            // The chapters.
            foreach (var c in sim.Chapters())
            {
                y += Rich(dl, new Vector2(o.X, o.Y + y), W, c.Title, Navy, true, true) + 1;
                y += Rich(dl, new Vector2(o.X, o.Y + y), W, c.Head, Shade) + 2;
                dl.AddLine(Px(o.X, o.Y + y), Px(o.X + W, o.Y + y), U(Etch));
                y += 6;
                bool open = openChapters.Contains(c.Season);
                var lines = open ? c.Strong.Concat(c.Rest).OrderBy(l => l.T).ToList() : c.Strong;
                if (lines.Count == 0) y += Rich(dl, new Vector2(o.X + 12, o.Y + y), W - 12, c.Now ? "Nothing written down yet this season." : "Nothing was written down.", Shade);
                foreach (var l in lines)
                {
                    y += Rich(dl, new Vector2(o.X + 12, o.Y + y), W - 12, Day(l), Shade);
                    y += Rich(dl, new Vector2(o.X + 24, o.Y + y), W - 24, l.S, Ink) + 3;
                }
                if (c.Rest.Count > 0)
                {
                    // Read on: the rest of the season's lines, folded until clicked.
                    string more = open ? "Fold up" : $"Read on: {c.Rest.Count} more line{(c.Rest.Count == 1 ? "" : "s")}";
                    var p = Px(o.X + 12, o.Y + y);
                    var sz = ImGui.CalcTextSize(more);
                    bool hot = live && ImGui.IsMouseHoveringRect(p, p + sz, false) && ImGui.IsWindowHovered();
                    dl.AddText(p, U(hot ? DotLinkHot : DotLink), more);
                    if (hot)
                    {
                        dl.AddLine(p + new Vector2(0, line - 1), p + new Vector2(sz.X, line - 1), U(DotLinkHot));
                        ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
                        if (ImGui.IsMouseClicked(ImGuiMouseButton.Left)) { if (open) openChapters.Remove(c.Season); else openChapters.Add(c.Season); }
                    }
                    y += line + 2;
                }
                y += 14;
            }
            return y;
        }

        // The Faces tab: a card for each face of the town, two across when there is room, and the town in numbers.
        float FacesPage(ImDrawListPtr dl, Vector2 o, float W)
        {
            float line = ImGui.GetTextLineHeight(), y = 0, gap = 8;
            var faces = sim.Faces();
            int cols = W > 520 ? 2 : 1;
            float cw = (W - gap * (cols - 1)) / cols;
            float Card(Vector2 at, Face f, bool draw)
            {
                float sq = line - 2, tx = at.X + 8 + sq + 6, tw = cw - (tx - at.X) - 8, yy = 6;
                string name = f.W != null ? sim.Link(f.W) : $"[[d:{f.M!.I}|{f.M.N}]]";
                string who = f.W == null ? f.Label : $"{f.Label}, {(f.W.Kid != 0 ? "a dotlet" : sim.YearsOfDot(f.W).ToString())}";
                if (draw)
                {
                    if (f.W != null) DotSwatch(dl, Px(at.X + 8, at.Y + yy + 2), sq, f.W);
                    else DotSwatch(dl, Px(at.X + 8, at.Y + yy + 2), sq, f.M!.C, false);
                }
                yy += Rich(dl, new Vector2(tx, at.Y + yy), tw, name, Ink, draw, true);
                yy += Rich(dl, new Vector2(tx, at.Y + yy), tw, who, Shade, draw) + 3;
                foreach (var l in f.Lines) yy += Rich(dl, new Vector2(tx, at.Y + yy), tw, l, Ink, draw) + 2;
                return yy + 6;
            }
            for (int i = 0; i < faces.Count; i += cols)
            {
                float rowH = 0;
                for (int k = 0; k < cols && i + k < faces.Count; k++) rowH = MathF.Max(rowH, Card(new Vector2(o.X, o.Y + y), faces[i + k], false));
                for (int k = 0; k < cols && i + k < faces.Count; k++)
                {
                    var a = Px(o.X + k * (cw + gap), o.Y + y);
                    dl.AddRectFilled(a, a + new Vector2(cw, rowH), U(0xf6f5ef));
                    dl.AddRect(a, a + new Vector2(cw, rowH), U(Etch));
                    Card(a, faces[i + k], true);
                }
                y += rowH + gap;
            }
            y += 6;
            dl.AddLine(Px(o.X, o.Y + y), Px(o.X + W, o.Y + y), U(Etch));
            return y + 8 + Rich(dl, new Vector2(o.X, o.Y + y + 8), W, sim.FacesFooter(), Ink);
        }

        // The Record tab (0.97's page): the charts of the town's record over the true numbers.
        void RecordPage(ImDrawListPtr dl, float x0, float x1, float y, float bottom, MsnScheme sk, bool live, List<Tally> ts, bool boxed)
        {
            float line = ImGui.GetTextLineHeight(), tabH = line + 8;
            float avail = bottom - y;
            float chartH = MathF.Floor(MathF.Max(tabH + line * 8, avail * 0.5f));
            PageTabs(dl, x0, y, OverviewTabs, ref overviewTab, sk, live);
            var ca = Px(x0, y + tabH);
            var cb = Px(x1, y + chartH);
            Pane(dl, ca, cb, sk, Paper, 3);
            var (top, under) = TabCharts(overviewTab);
            float ix0 = ca.X + 10, ix1 = cb.X - 10, iy0 = ca.Y + 8, iy1 = cb.Y - 6;
            if (sim.Tallies.Count == 0)
            {
                Rich(dl, new Vector2(ix0, iy0), ix1 - ix0, "Nothing to chart yet: the town writes down how it stands every quarter day, and the first entry comes in soon.", Shade);
            }
            else if (under == null) Chart(dl, ix0, ix1, iy0, iy1, ts, top.s, top.max, top.fmt, live);
            else
            {
                float mid = MathF.Floor((iy0 + iy1) / 2);
                Chart(dl, ix0, ix1, iy0, mid - 4, ts, top.s, top.max, top.fmt, live);
                Chart(dl, ix0, ix1, mid + 4, iy1, ts, under.Value.s, under.Value.max, under.Value.fmt, live);
            }
            y = cb.Y + Gap;

            // The numbers: the town now, and what the record holds.
            var fa = new Vector2(x0, y);
            var fb = new Vector2(x1, bottom);
            Pane(dl, fa, fb, sk, Paper, 3);
            if (!boxed) Area("townFacts", fa, fb);
            ScrollField(dl, "townFactsC", fa, fb, (cdl, o, W) => Notes(cdl, o, W, 0, OverviewNotes(overviewTab, ts)), false);
            if (!boxed) ImGui.End();
        }

        // The page's picture: three bars and a line, a chart in little.
        void ChartIcon(ImDrawListPtr dl, Vector2 at, float s)
        {
            float bw = MathF.Floor(s / 5);
            int[] cols = { 0x4f86d9, 0x5aa84a, 0xe0952a };
            float[] hs = { 0.45f, 0.8f, 0.6f };
            for (int i = 0; i < 3; i++)
            {
                float x = at.X + bw * 0.5f + i * bw * 1.6f;
                dl.AddRectFilled(Px(x, at.Y + s * (1 - hs[i])), Px(x + bw, at.Y + s), U(cols[i]));
            }
            dl.AddLine(Px(at.X, at.Y + s), Px(at.X + s, at.Y + s), U(Navy), 2);
        }

        // Each tab's chart, or two stacked: the series, a fixed top (or null to fit the data) and the axis words.
        ((Series[] s, double? max, Func<double, string> fmt) top, (Series[] s, double? max, Func<double, string> fmt)? under) TabCharts(int tab)
        {
            static string N(double v) => $"{v:0}";
            return tab switch
            {
                0 => ((new[] { new Series("dot-men", t => t.P + t.K, 0x4f86d9, Fill: true), new Series("dotlets", t => t.K, 0xe0952a) }, null, N), null),
                1 => ((new[] { new Series("days of food", t => t.F, 0x5aa84a, Fill: true) }, null, v => $"{v:0.#}"),
                      (new[] { new Series("hungry", t => t.H, 0xd9531e, Fill: true) }, null, N)),
                2 => ((new[] { new Series("sick in bed", t => t.S, 0x9ab050, Fill: true) }, null, N),
                      (new[] { new Series("died of illness", t => t.Di, 0x8a6bbf, Bar: true), new Series("of hunger", t => t.Dh, 0xd9531e, Bar: true),
                               new Series("other deaths", t => t.D - t.Di - t.Dh, 0x8c8c8c, Bar: true) }, null, N)),
                _ => ((new[] { new Series("mood", t => t.M * 100, 0x4f86d9, Fill: true) }, 100, N),
                      (new[] { new Series("friendships", t => t.Fr, 0x5aa84a), new Series("grudges", t => t.Gr, 0xd9531e), new Series("feuds", t => t.Fe, 0x8a6bbf) }, null, N)),
            };
        }

        // A chart of the record between x0..x1 and y0..y1: a key along the top, the value scale on the left, days
        // along the bottom; lines (filled under if asked) or stacked bars. Hovering shows the sample under the mouse.
        void Chart(ImDrawListPtr dl, float x0, float x1, float y0, float y1, List<Tally> ts, Series[] ss, double? fixedMax, Func<double, string> fmt, bool live)
        {
            float line = ImGui.GetTextLineHeight();
            // The key.
            float kx = x0;
            foreach (var s in ss)
            {
                dl.AddRectFilled(Px(kx, y0 + line / 2 - 4), Px(kx + 10, y0 + line / 2 + 4), U(s.Col));
                dl.AddText(Px(kx + 14, y0), U(Ink), s.Name);
                kx += 14 + ImGui.CalcTextSize(s.Name).X + 14;
            }
            bool bars = ss.Any(s => s.Bar);
            double hi = fixedMax ?? Math.Max(bars ? ts.Max(t => ss.Sum(s => Math.Max(0, s.F(t)))) : ts.Max(t => ss.Max(s => s.F(t))), 1);
            if (fixedMax == null) hi = NiceTop(hi);
            string hiText = fmt(hi);
            float lw = MathF.Max(ImGui.CalcTextSize(hiText).X, ImGui.CalcTextSize("0").X) + 6;
            float px0 = x0 + lw, px1 = x1, py0 = y0 + line + 6, py1 = y1 - line - 2;
            if (py1 - py0 < line) return;

            // Grid: the bottom, the middle and the top, with their values.
            for (int g = 0; g <= 2; g++)
            {
                float gy = MathF.Round(py1 - (py1 - py0) * g / 2f);
                dl.AddLine(new Vector2(px0, gy), new Vector2(px1, gy), U(g == 0 ? Etch : 0xe4e4e4));
                string gt = fmt(hi * g / 2);
                dl.AddText(Px(px0 - 4 - ImGui.CalcTextSize(gt).X, gy - line / 2), U(Shade), gt);
            }

            double t0 = ts[0].T, t1 = Math.Max(ts[^1].T, t0 + 1);
            float X(double t) => (float)(px0 + (px1 - px0) * (t - t0) / (t1 - t0));
            float Y(double v) => (float)(py1 - (py1 - py0) * Math.Clamp(v / hi, 0, 1));

            // Days along the bottom, as many as fit.
            float dayW = ImGui.CalcTextSize("Day 000").X + 12;
            int firstDay = (int)Math.Ceiling(t0 / Sim.DayMs), lastDay = (int)Math.Floor(t1 / Sim.DayMs);
            int step = 1;
            while ((lastDay - firstDay + 1) / step * dayW > px1 - px0 && step < 10000) step *= 2;
            for (int d = firstDay; d <= lastDay; d++)
            {
                if ((d - firstDay) % step != 0) continue;
                float dx = X(d * Sim.DayMs);
                dl.AddLine(new Vector2(dx, py1), new Vector2(dx, py1 + 3), U(Etch));
                string dt = $"Day {d + 1}";
                float tw = ImGui.CalcTextSize(dt).X;
                if (dx + tw / 2 <= x1 && dx - tw / 2 >= px0 - 4) dl.AddText(Px(dx - tw / 2, py1 + 2), U(Shade), dt);
            }

            dl.PushClipRect(new Vector2(px0, py0 - 2), new Vector2(px1 + 1, py1 + 1), true);
            if (bars)
            {
                // Each sample's bar covers its own quarter day (or more where the record was thinned).
                for (int i = 0; i < ts.Count; i++)
                {
                    float bx1 = X(ts[i].T), bx0 = i > 0 ? X(ts[i - 1].T) + 1 : bx1 - 3;
                    double acc = 0;
                    foreach (var s in ss)
                    {
                        double v = Math.Max(0, s.F(ts[i]));
                        if (v <= 0) continue;
                        dl.AddRectFilled(new Vector2(bx0, Y(acc + v)), new Vector2(MathF.Max(bx0 + 1, bx1), Y(acc)), U(s.Col));
                        acc += v;
                    }
                }
            }
            else
                foreach (var s in ss)
                {
                    var pts = ts.Select(t => new Vector2(X(t.T), Y(s.F(t)))).ToArray();
                    if (s.Fill)
                        for (int i = 1; i < pts.Length; i++)
                            dl.AddQuadFilled(pts[i - 1], pts[i], new Vector2(pts[i].X, py1), new Vector2(pts[i - 1].X, py1), U(s.Col, 0.22f));
                    dl.AddPolyline(ref pts[0], pts.Length, U(s.Col), ImDrawFlags.None, 2);
                }
            dl.PopClipRect();

            // Hover: the sample nearest the mouse, marked, with its numbers in a tip.
            var m = ImGui.GetMousePos();
            if (!live || m.X < px0 || m.X > px1 || m.Y < py0 - 2 || m.Y > py1 + 2) return;
            int k = 0;
            for (int i = 1; i < ts.Count; i++) if (MathF.Abs(X(ts[i].T) - m.X) < MathF.Abs(X(ts[k].T) - m.X)) k = i;
            float hx = X(ts[k].T);
            dl.AddLine(new Vector2(hx, py0), new Vector2(hx, py1), U(Navy, 0.5f));
            if (!bars) foreach (var s in ss) dl.AddCircleFilled(new Vector2(hx, Y(s.F(ts[k]))), 3.5f, U(s.Col));
            string when = k == ts.Count - 1 ? "Now" : Sim.WhenWords(ts[k].T);
            string what = string.Join(", ", ss.Select(s => $"{fmt(Math.Max(0, s.F(ts[k])))} {s.Name}"));
            Tip(bars ? $"{when}, in the quarter day before: {what}" : $"{when}: {what}");
        }

        // A round number at or above v for the top of a chart, even so the middle line is a round number too.
        static double NiceTop(double v)
        {
            double p = Math.Pow(10, Math.Floor(Math.Log10(Math.Max(v, 1e-9))));
            foreach (var k in new[] { 2.0, 4, 6, 8, 10 }) if (k * p >= v - 1e-9 && k * p >= 2) return k * p;
            return 10 * p;
        }

        // The words under the chart: headed paragraphs of true numbers for each tab.
        List<(string head, string body)> OverviewNotes(int tab, List<Tally> ts)
        {
            var now = ts[^1];
            var rec = sim.Tallies;
            int since = (int)(ts[0].T / Sim.DayMs) + 1;
            string sinceW = rec.Count == 0 ? "today" : $"since day {since}";
            static string P(int n, string one, string many) => $"{n} {(n == 1 ? one : many)}";
            string Day(Tally t) => $"day {(int)(t.T / Sim.DayMs) + 1}";
            var notes = new List<(string, string)>();
            switch (tab)
            {
                case 0:
                    notes.Add(("Now", now.K == 0 ? $"{P(now.P, "dot-man", "dot-men")}, all grown." : $"{P(now.P + now.K, "dot-man", "dot-men")}: {now.P} grown, {P(now.K, "dotlet", "dotlets")}."));
                    notes.Add(($"Comings and goings, {sinceW}", $"{ts.Sum(t => t.B)} born, {ts.Sum(t => t.D)} died, {ts.Sum(t => t.C)} came to live here, {ts.Sum(t => t.L)} left."));
                    var most = ts.MaxBy(t => t.P + t.K)!; var least = ts.MinBy(t => t.P + t.K)!;
                    notes.Add(("Most and fewest", $"Most: {most.P + most.K} on {Day(most)}. Fewest: {least.P + least.K} on {Day(least)}."));
                    break;
                case 1:
                    var fr = sim.GetFoodReport();
                    notes.Add(("Now", $"{now.F:0.#} days of food in store; " + (fr.Hungry == 0 ? "nobody is hungry." : $"{P(fr.Hungry, "dot-man", "dot-men")} hungry, {fr.Weak} of them weak.")));
                    var lean = ts.MinBy(t => t.F)!; var hung = ts.MaxBy(t => t.H)!;
                    notes.Add(($"Leanest and hungriest, {sinceW}", $"Least in store: {lean.F:0.#} days on {Day(lean)}. Most hungry at once: {hung.H} on {Day(hung)}."));
                    notes.Add(("Starved", ts.Sum(t => t.Dh) == 0 ? $"Nobody has starved {sinceW}." : $"{P(ts.Sum(t => t.Dh), "dot-man has", "dot-men have")} starved {sinceW}."));
                    break;
                case 2:
                    string ill = sim.Ill is { } o ? $" The {Sim.Diseases[o.D].Name} is going round: {P(o.Cases, "case", "cases")}, {P(o.Deaths, "death", "deaths")} so far." : " No illness is going round.";
                    notes.Add(("Now", (now.S == 0 ? "Nobody is sick in bed." : $"{P(now.S, "dot-man", "dot-men")} sick in bed.") + ill));
                    int dAll = ts.Sum(t => t.D), dIll = ts.Sum(t => t.Di), dHun = ts.Sum(t => t.Dh);
                    notes.Add(($"Deaths, {sinceW}", dAll == 0 ? "None." : $"{dAll} in all: {dIll} of illness, {dHun} of hunger, {dAll - dIll - dHun} of age, accidents, fire and violence."));
                    var sick = ts.MaxBy(t => t.S)!;
                    notes.Add(("Worst", sick.S == 0 ? $"Nobody has been sick in bed {sinceW}." : $"Most sick at once: {sick.S} on {Day(sick)}."));
                    break;
                default:
                    notes.Add(("Mood", $"The townsfolk are {MoodWord(sim.Mood)}: {sim.Mood * 100:F0} of 100."));
                    notes.Add(("Bonds", $"The townsfolk hold {P(now.Fr, "friendship", "friendships")} and {P(now.Gr, "grudge", "grudges")} (each side counted); {P(now.Fe, "feud", "feuds")} between families."));
                    notes.Add(("Treasury", $"{sim.Gold:F0} gold."));
                    if (sim.Sisters.Count == 0) notes.Add(("Sister towns", "None yet."));
                    foreach (var s in sim.Sisters) notes.Add(($"{s.Name}, a sister town", $"{Cap(sim.Attitude(s).word)} toward us: {sim.RelOf(s) * 100:+0;-0;0} on a scale from -100 to 100."));
                    break;
            }
            return notes;
        }
    }
}
