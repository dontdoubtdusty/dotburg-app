using System.Numerics;
using ImGuiNET;
using Raylib_cs;

namespace Dotburg;

// Leaders on show (0.93): the Dotburg Today window, opened when a catch-up ends (as MSN 7's Today window opened on
// sign-in), with the leaders while you were away and the chronicle's major lines; and View > Leaders, the whole
// roll of leaders (Reigns.cs). Both are modal XP windows drawn last, like the help window.
public partial class Program
{
    partial class App
    {
        // What a catch-up brought: how long, the town ages it ran between, and the major lines in order.
        class AwaySummary { public TimeSpan Away; public double From, To; public List<string> Lines = new(); }
        AwaySummary? today;          // the last catch-up's summary (none until one has run this session)
        bool todayOpen, leadersOpen;
        bool listTop;                // scroll the open list back to the top

        // Called as a catch-up starts and ends (Offline.cs).
        void TodayStart() { sim.AwayLog = new(); today = new AwaySummary { Away = catchAway, From = sim.Age }; }
        void TodayEnd()
        {
            if (today == null) return;
            today.To = sim.Age;
            today.Lines = sim.AwayLog ?? new();
            sim.AwayLog = null;
            todayOpen = true;
            listTop = true;
        }

        void OpenLeaders() { leadersOpen = true; todayOpen = false; listTop = true; }

        // The leaders' face as their display picture: hashed from their id, their dot colour, the rule's banner,
        // a crown for a monarch and the chain of office for anyone else (as on "me" in the Messenger).
        void LeaderFace(ImDrawListPtr dl, Vector2 at, float px, int id, int c, string gov)
        {
            uint h = PicHash(id * 31 + 7);
            if (IconPic(dl, at, px * 12, h)) return;
            var prop = gov == "crown" ? new[] { "....y.y.y...", "....yyyyy..." } : new[] { "", "", "", "", "", "", "...y....y...", "....yyyy...." };
            int banner = Govs.Exists(gov) ? Govs.Get(gov).Banner & 0xffffff : 0x808080;
            Portrait(dl, at, px, h, Lighten(banner, 0.6f), -1, prop, 0xf2c14e, Content.DotColors[c]);
        }

        // A reign's picture in a sunken frame.
        void ReignPic(ImDrawListPtr dl, Vector2 a, float size, Reign r)
        {
            Sunken(dl, a, a + new Vector2(size, size), Paper, 3);
            float px = MathF.Floor((size - 4) / 12);
            LeaderFace(dl, Px(a.X + (size - px * 12) / 2, a.Y + (size - px * 12) / 2), px, r.Id, r.C, r.Gov);
        }

        // One reign as a row: picture, title, dates and how they came in, then the line that announced them.
        // Returns the height used; with draw false it only measures.
        float ReignRow(ImDrawListPtr dl, Vector2 o, float W, float line, Reign r, bool draw = true)
        {
            float pic = MathF.Floor(line * 2 + 8), tx = pic + 10, tw = W - tx;
            string came = r.How == "" ? "leading when the roll began" : Sim.HowWords[r.How].came;
            string head = r.Title + (r.To < 0 ? "  (leads now)" : "");
            string sub = $"{Cap(sim.ReignSpan(r))}; {came}.";
            float y = 0;
            if (draw) { ReignPic(dl, Px(o.X, o.Y), pic, r); BoldText(dl, Px(o.X + tx, o.Y), Ink, head); }
            y += line + 3;
            y += Rich(dl, new Vector2(o.X + tx, o.Y + y), tw, sub, Navy, draw) + 3;
            if (r.Line.Length > 0) y += Rich(dl, new Vector2(o.X + tx, o.Y + y), tw, r.Line, Shade, draw);
            return MathF.Max(pic, y);
        }

        static string Cap(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];

        // The dark screen and the see-through window that keeps clicks off the town; returns the draw list.
        ImDrawListPtr ModalBack(string id, float sw, float sh, int col = 0x000000, float dark = 0.35f)
        {
            ImGui.SetNextWindowPos(Vector2.Zero);
            ImGui.SetNextWindowSize(new Vector2(sw, sh));
            ImGui.SetNextWindowFocus();
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
            ImGui.Begin(id, ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoMove |
                ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoScrollWithMouse);
            ImGui.PopStyleVar(2);
            var dl = ImGui.GetWindowDrawList();
            dl.AddRectFilled(Vector2.Zero, new Vector2(sw, sh), U(col, dark));
            return dl;
        }

        // A white scrolling field from a to b; body draws into it from its top-left and returns the height used.
        // Sunk false leaves the frame to the caller (the dot-man's page draws an MSN pane).
        void ScrollField(ImDrawListPtr dl, string id, Vector2 a, Vector2 b, Func<ImDrawListPtr, Vector2, float, float> body, bool sunk = true)
        {
            if (sunk) Sunken(dl, a, b, Paper);
            ImGui.SetCursorScreenPos(a + new Vector2(1, 1));
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(12, 10));
            ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, Vector2.Zero);
            ImGui.BeginChild(id, b - a - new Vector2(2, 2), ImGuiChildFlags.AlwaysUseWindowPadding, ImGuiWindowFlags.NoBackground);
            if (listTop) { ImGui.SetScrollY(0); listTop = false; }
            var cdl = ImGui.GetWindowDrawList();
            var o = ImGui.GetCursorScreenPos();
            float W = ImGui.GetContentRegionAvail().X;
            float h = body(cdl, o, W);
            ImGui.Dummy(new Vector2(W, h + 4));
            ImGui.EndChild();
            ImGui.PopStyleVar(2);
        }

        // A section heading in the lists: bold navy with a rule under it.
        float Heading(ImDrawListPtr dl, Vector2 o, float W, float y, float line, string text)
        {
            BoldText(dl, Px(o.X, o.Y + y), Navy, text);
            y += line + 3;
            dl.AddLine(Px(o.X, o.Y + y), Px(o.X + W, o.Y + y), U(Etch));
            return y + 8;
        }

        // The window frame and its button row along the bottom; returns (top-left, bottom-right) of the content.
        (Vector2 a, Vector2 b) ModalFrame(ImDrawListPtr dl, float sw, float sh, float line, string title, out Vector2 frameA, out Vector2 frameB)
        {
            float w = MathF.Min(sw - 24, MathF.Max(560, line * 44)), h = MathF.Min(sh - 24, MathF.Max(440, line * 34));
            frameA = Px((sw - w) / 2, (sh - h) / 2);
            frameB = frameA + new Vector2(w, h);
            XpWindowOn(dl, frameA, frameB, title);
            float bh = line + 12;
            return (Px(frameA.X + Bd + Pad, frameA.Y + Bd + TitleH + Pad), Px(frameB.X - Bd - Pad, frameB.Y - Bd - Pad - bh - Pad));
        }

        // Dotburg Today: how long the town ran, the leaders in that time, then the chronicle's lines.
        void TodayBox()
        {
            float sw = Raylib.GetScreenWidth(), sh = Raylib.GetScreenHeight(), line = ImGui.GetTextLineHeight();
            var dl = ModalBack("todayBlock", sw, sh);
            var (a, b) = ModalFrame(dl, sw, sh, line, $"{sim.Name} Today", out var fa, out var fb);
            // No catch-up this session: say when the window comes.
            var t = today ?? new AwaySummary { From = sim.Age, To = sim.Age };
            if (today == null)
            {
                ScrollField(dl, "todayList", a, b, (cdl, o, W) =>
                    Rich(cdl, o, W, offlineHours == 0
                        ? "Nothing to catch up on. This window opens after Dotburg plays through time you were away; turn that on in File > Work offline."
                        : "Nothing to catch up on yet. This window opens the next time Dotburg plays through time you were away.", Ink));
                float bh0 = line + 12, ok0 = ImGui.CalcTextSize("OK").X + 60;
                if (XpPush(dl, Px(fb.X - Bd - Pad - ok0, fb.Y - Bd - Pad - bh0), new Vector2(ok0, bh0), "OK", true) || BirbEngine.Input.IsKeyPressed(KeyboardKey.Escape) || BirbEngine.Input.IsKeyPressed(KeyboardKey.Enter))
                    todayOpen = false;
                ImGui.End();
                return;
            }
            int days = (int)Math.Round((t.To - t.From) / Sim.DayMs);
            var reigns = sim.Reigns.Where(r => r.To < 0 || r.To > t.From).ToList();
            int newOnes = reigns.Count(r => r.From > t.From);

            ScrollField(dl, "todayList", a, b, (cdl, o, W) =>
            {
                float y = 0;
                BoldText(cdl, Px(o.X, o.Y), Ink, "While you were away");
                y += line + 4;
                string len = days == 0 ? "less than a day" : days == 1 ? "1 town day" : $"{days} town days";
                y += Rich(cdl, new Vector2(o.X, o.Y + y), W, $"{sim.Name} kept going for {AwayWords(t.Away)} ({len}).", Ink) + 12;

                y = Heading(cdl, o, W, y, line, newOnes == 0 ? "The leader" : newOnes == 1 ? "A new leader" : $"{newOnes} new leaders");
                if (reigns.Count == 0) y += Rich(cdl, new Vector2(o.X, o.Y + y), W, "Nobody leads yet.", Shade) + 8;
                foreach (var r in reigns) y += ReignRow(cdl, new Vector2(o.X, o.Y + y), W, line, r) + 10;
                y += 6;

                y = Heading(cdl, o, W, y, line, "What else happened");
                var lines = t.Lines.Where(l => !reigns.Any(r => r.Line == l)).ToList();
                if (lines.Count == 0) y += Rich(cdl, new Vector2(o.X, o.Y + y), W, "Nothing the chronicle thought worth writing down.", Shade) + 4;
                const int Most = 40;
                if (lines.Count > Most) { y += Rich(cdl, new Vector2(o.X, o.Y + y), W, $"({lines.Count - Most} earlier lines are in the chronicle.)", Shade) + 6; lines = lines.TakeLast(Most).ToList(); }
                foreach (var l in lines)
                {
                    cdl.AddCircleFilled(Px(o.X + 4, o.Y + y + line / 2 + 1), 2, U(Shade));
                    y += Rich(cdl, new Vector2(o.X + 14, o.Y + y), W - 14, l, Ink) + 5;
                }
                return y;
            });

            float bh = line + 12, by = fb.Y - Bd - Pad - bh;
            float okW = ImGui.CalcTextSize("OK").X + 60, allW = ImGui.CalcTextSize("All leaders").X + 30;
            if (XpPush(dl, Px(fa.X + Bd + Pad, by), new Vector2(allW, bh), "All leaders")) OpenLeaders();
            else if (XpPush(dl, Px(fb.X - Bd - Pad - okW, by), new Vector2(okW, bh), "OK", true) || BirbEngine.Input.IsKeyPressed(KeyboardKey.Escape) || BirbEngine.Input.IsKeyPressed(KeyboardKey.Enter))
                todayOpen = false;
            ImGui.End();
        }

        // View > Leaders: every reign on the roll, newest first.
        void LeadersBox()
        {
            float sw = Raylib.GetScreenWidth(), sh = Raylib.GetScreenHeight(), line = ImGui.GetTextLineHeight();
            var dl = ModalBack("leadersBlock", sw, sh);
            var (a, b) = ModalFrame(dl, sw, sh, line, $"Leaders of {sim.Name}", out var fa, out var fb);
            ScrollField(dl, "leadersList", a, b, (cdl, o, W) =>
            {
                float y = 0;
                int n = sim.Reigns.Count;
                string count = n == 0 ? "Nobody has led yet." : n == 1 ? "1 leader so far." : $"{n} leaders so far.";
                y += Rich(cdl, new Vector2(o.X, o.Y), W, $"{count} Newest first; older saves begin with the leader sitting when the roll was started.", Shade) + 12;
                for (int i = n - 1; i >= 0; i--)
                {
                    var r = sim.Reigns[i];
                    // The leader after this one says how this reign ended.
                    string? end = i + 1 < n && sim.Reigns[i + 1].How is { Length: > 0 } nh && Sim.HowWords[nh].before.Length > 0 ? Sim.HowWords[nh].before : null;
                    y += ReignRow(cdl, new Vector2(o.X, o.Y + y), W, line, r) + 3;
                    if (end != null) { float pic = MathF.Floor(line * 2 + 8); y += Rich(cdl, new Vector2(o.X + pic + 10, o.Y + y), W - pic - 10, $"Left office: {end}.", Shade); }
                    y += 8;
                    if (i > 0) { cdl.AddLine(Px(o.X, o.Y + y), Px(o.X + W, o.Y + y), U(0xe4e4e4)); y += 9; }
                }
                return y;
            });
            float bh = line + 12, by = fb.Y - Bd - Pad - bh, okW = ImGui.CalcTextSize("Close").X + 40;
            if (XpPush(dl, Px(fb.X - Bd - Pad - okW, by), new Vector2(okW, bh), "Close", true) || BirbEngine.Input.IsKeyPressed(KeyboardKey.Escape))
                leadersOpen = false;
            ImGui.End();
        }
    }
}
