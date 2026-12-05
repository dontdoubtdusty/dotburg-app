using System.Numerics;
using ImGuiNET;
using Raylib_cs;

namespace Dotburg;

// Inspecting a dot-man (0.95): click a dot on the picture, or a building and then a name, for an XP Properties
// window with General, Bonds, Health and Life story tabs. It shows the truth (Inspect.cs), not hearsay. Modal like
// View > Leaders; the inspected dot-man is ringed on the picture, and stays ringed after Close if the box is ticked.
public partial class Program
{
    partial class App
    {
        static readonly string[] InspectTabs = { "General", "Bonds", "Health", "Life story" };
        int inspectId;               // the dot-man in the Properties window (0: none)
        string inspectName = "";     // their name when it opened, for after they are gone
        bool inspectOpen;
        int inspectTab;
        bool keepRing = true;        // keep the ring on them after Close
        int ringId;                  // the dot-man ringed on the picture (0: none)
        int pickRank = -1;           // the building whose people are listed to pick from, or -1
        Walker? hoverDot;            // the dot under the mouse this frame
        bool toastHot;               // a toast is under the mouse: clicks are its own

        void OpenInspect(Walker w)
        {
            inspectId = ringId = w.Id;
            inspectName = sim.DotName(w);
            inspectOpen = true;
            inspectTab = 0;
            pickRank = -1;
            listTop = true;
        }

        // --inspect N, --inspect-tab T, --pick R: open the window on the first frame, for screenshots.
        void TestInspect()
        {
            if (testPick >= 0 && testPick < sim.Built.Count) { pickRank = testPick; testPick = -1; }
            if (testInspect < 0) return;
            var cs = sim.Walkers.Where(x => !x.Gone && x.Kind == "").ToList();
            if (cs.Count > 0) { OpenInspect(cs[testInspect % cs.Count]); inspectTab = Math.Clamp(testTab, 0, InspectTabs.Length - 1); inspectOpen = testTab >= 0; }   // tab -1: closed, ring kept
            testInspect = -1;
        }

        // Called from DrawTown once the hovered building is known: a dot under the mouse wins over its building.
        void FindHoverDot(Vector2 m, Vector2 a, int scale, bool inPicture)
        {
            hoverDot = null;
            toastHot = false;
            if (!inPicture || modal) return;
            hoverDot = sim.DotAtPixel((m.X - a.X) / scale, (m.Y - a.Y) / scale);
            if (hoverDot != null) { hoverRank = -1; hoverLand = -1; }
        }

        // Rings on the picture: the dot under the mouse, and the one being inspected (or kept) wherever they are.
        void DrawRings(ImDrawListPtr dl, Vector2 a, int scale)
        {
            void Ring(Walker w, int col, float r)
            {
                var (x, y, inside) = sim.DotSpot(w);
                if (inside && w.At >= 0 && w.At < sim.Built.Count && w.At < sim.Lots.Count)
                {
                    var b = sim.LotBox(w.At);
                    var p0 = new Vector2(a.X + b.x * scale - 2, a.Y + b.y * scale - 2);
                    var p1 = new Vector2(a.X + (b.x + b.w) * scale + 2, a.Y + (b.y + b.h) * scale + 2);
                    dl.AddRect(p0, p1, U(0x000000, 0.6f), 0, ImDrawFlags.None, 4);
                    dl.AddRect(p0, p1, U(col), 0, ImDrawFlags.None, 2);
                    return;
                }
                var c = new Vector2(a.X + (x + 0.5f) * scale, a.Y + (y + 0.5f) * scale);
                dl.AddCircle(c, r, U(0x000000, 0.6f), 0, 4);
                dl.AddCircle(c, r, U(col), 0, 2);
            }
            if (ringId != 0)
            {
                if (sim.DotById(ringId) is { } rw) Ring(rw, 0xffd030, scale * 2.4f);
                else ringId = 0;   // gone: died, left or led away
            }
            if (hoverDot != null && hoverDot.Id != ringId) Ring(hoverDot, 0xffeca0, scale * 2f);
        }

        // A click on the picture (after the toasts have had theirs): a dot opens their Properties; a building with
        // people lists them (one opens at once); a click on nothing clears a kept ring.
        void InspectClick()
        {
            if (modal || toastHot || !ImGui.IsMouseClicked(ImGuiMouseButton.Left)) return;
            var m = Raylib.GetMousePosition();
            if (m.X < townRect.X || m.Y < townRect.Y || m.X >= townRect.X + townRect.Width || m.Y >= townRect.Y + townRect.Height) return;
            if (hoverDot != null) { OpenInspect(hoverDot); return; }
            if (hoverRank >= 0)
            {
                var people = sim.PeopleOfLot(hoverRank);
                if (people.Count == 1) { OpenInspect(people[0]); return; }
                if (people.Count > 1) { pickRank = hoverRank; listTop = true; return; }
            }
            ringId = 0;
        }

        // The hover tip over a dot: who it is, and that a click opens them.
        void DotTip()
        {
            if (hoverDot == null) return;
            ImGui.BeginTooltip();
            BoldItem(sim.DotName(hoverDot));
            ImGui.TextUnformatted("Click to see their properties.");
            ImGui.EndTooltip();
        }

        // A building with several people: pick one.
        void PickBox()
        {
            float sw = Raylib.GetScreenWidth(), sh = Raylib.GetScreenHeight(), line = ImGui.GetTextLineHeight();
            if (pickRank >= sim.Built.Count) { pickRank = -1; return; }
            var people = sim.PeopleOfLot(pickRank);
            var dl = ModalBack("pickBlock", sw, sh);
            float rowH = line * 2 + 10, w = MathF.Min(sw - 24, MathF.Max(380, line * 24));
            float listH = MathF.Min(sh - 24 - (TitleH + line * 4 + 50), MathF.Max(rowH * 2, people.Count * rowH + 20));
            float h = Bd + TitleH + Pad + line + 8 + listH + Pad + line + 12 + Pad + Bd;
            var fa = Px((sw - w) / 2, (sh - h) / 2);
            var fb = fa + new Vector2(w, h);
            XpWindowOn(dl, fa, fb, $"The {Content.Label(sim.Built[pickRank])} on lot {pickRank + 1}");
            float x0 = fa.X + Bd + Pad, x1 = fb.X - Bd - Pad, y = fa.Y + Bd + TitleH + Pad;
            dl.AddText(Px(x0, y), U(Ink), people.Count == 0 ? "Nobody is here now." : "Who is here, or lives here:");
            y += line + 8;
            Walker? chosen = null;
            ScrollField(dl, "pickList", Px(x0, y), Px(x1, y + listH), (cdl, o, W) =>
            {
                float yy = 0;
                foreach (var p in people)
                {
                    var ra = Px(o.X - 4, o.Y + yy - 3);
                    var rb = Px(o.X + W + 4, o.Y + yy + rowH - 7);
                    bool hot = ImGui.IsMouseHoveringRect(ra, rb, false) && ImGui.IsWindowHovered();
                    if (hot) cdl.AddRectFilled(ra, rb, U(0x316ac5));
                    DotSwatch(cdl, Px(o.X, o.Y + yy + 2), line - 2, p);
                    float tx = o.X + line + 6;
                    BoldText(cdl, Px(tx, o.Y + yy), hot ? Paper : Ink, sim.DotName(p));
                    cdl.AddText(Px(tx, o.Y + yy + line + 1), U(hot ? Paper : Shade), sim.DoingWords(p));
                    if (hot && ImGui.IsMouseClicked(ImGuiMouseButton.Left)) chosen = p;
                    yy += rowH;
                }
                return yy;
            });
            float bh = line + 12, cw = ImGui.CalcTextSize("Cancel").X + 40;
            if (XpPush(dl, Px(x1 - cw, fb.Y - Bd - Pad - bh), new Vector2(cw, bh), "Cancel", true) || Raylib.IsKeyPressed(KeyboardKey.Escape)) pickRank = -1;
            ImGui.End();
            if (chosen != null) OpenInspect(chosen);
        }

        // A dot-man's colour as a little swatch with the half-black shadow the picture gives them.
        void DotSwatch(ImDrawListPtr dl, Vector2 at, float s, Walker w)
        {
            int c = Content.DotColors[Math.Clamp(w.C, 0, Content.DotColors.Length - 1)];
            dl.AddRectFilled(at, at + new Vector2(s, s), U(c));
            dl.AddRectFilled(at + new Vector2(0, s), at + new Vector2(s, s + MathF.Max(2, s / 4)), U(0x000000, 0.5f));
            if (w.Lead) dl.AddRect(at - new Vector2(1, 1), at + new Vector2(s + 1, s + 1), U(0xf2d050), 0, ImDrawFlags.None, 2);
        }

        // The Properties window: tabs, the tab's page, then "Keep them ringed" and Close.
        void InspectBox()
        {
            float sw = Raylib.GetScreenWidth(), sh = Raylib.GetScreenHeight(), line = ImGui.GetTextLineHeight();
            var w = sim.DotById(inspectId);
            var dl = ModalBack("inspectBlock", sw, sh);
            float fw = MathF.Min(sw - 24, MathF.Max(540, line * 32)), fh = MathF.Min(sh - 24, MathF.Max(500, line * 30));
            var fa = Px((sw - fw) / 2, (sh - fh) / 2);
            var fb = fa + new Vector2(fw, fh);
            XpWindowOn(dl, fa, fb, $"{(w != null ? sim.DotName(w) : inspectName)} Properties");
            float x0 = fa.X + Bd + Pad + 2, x1 = fb.X - Bd - Pad - 2, y0 = fa.Y + Bd + TitleH + Pad + 2;
            float bh = line + 12, by = fb.Y - Bd - Pad - bh;

            // The tabs: the chosen one sits forward with an orange top edge, as XP drew them.
            float tabH = line + 8, tx = x0;
            for (int i = 0; i < InspectTabs.Length; i++)
            {
                bool on = i == inspectTab;
                float tw = ImGui.CalcTextSize(InspectTabs[i]).X + 20;
                var ta = Px(tx, y0 + (on ? 0 : 2));
                var tb = Px(tx + tw, y0 + tabH + (on ? 1 : 0));
                bool hot = ImGui.IsMouseHoveringRect(ta, tb, false);
                if (on) dl.AddRectFilled(ta, tb, U(0xfcfcfe));
                else Grad(dl, ta, tb, 0xffffff, 0xecebe5);
                dl.AddRect(ta, tb + new Vector2(0, on ? 0 : 1), U(0x919b9c));
                if (on || hot) dl.AddRectFilled(ta, Px(tb.X, ta.Y + 3), U(on ? 0xffc83c : 0xf8b330));
                dl.AddText(Px(tx + 10, y0 + (on ? 4 : 5)), U(Ink), InspectTabs[i]);
                if (hot && ImGui.IsMouseClicked(ImGuiMouseButton.Left) && !on) { inspectTab = i; listTop = true; }
                tx += tw + 1;
            }
            var pa = Px(x0, y0 + tabH);
            var pb = Px(x1, by - Pad - 2);
            if (w == null)
                ScrollField(dl, "inspectPage", pa, pb, (cdl, o, W) => Rich(cdl, o, W, $"{inspectName} is no longer in {sim.Name}.", Ink));
            else
                ScrollField(dl, "inspectPage", pa, pb, (cdl, o, W) => inspectTab switch
                {
                    0 => GeneralPage(cdl, o, W, line, w),
                    1 => BondsPage(cdl, o, W, line, w),
                    2 => HealthPage(cdl, o, W, line, w),
                    _ => StoryPage(cdl, o, W, line, w),
                });

            // Keep them ringed: an XP tick box.
            var ca = Px(x0, by + (bh - 13) / 2);
            string keep = "Keep them ringed on the picture after closing";
            var kb = ca + new Vector2(13 + 8 + ImGui.CalcTextSize(keep).X, 13);
            bool kh = ImGui.IsMouseHoveringRect(ca, kb, false);
            dl.AddRectFilled(ca, ca + new Vector2(13, 13), U(Paper));
            dl.AddRect(ca, ca + new Vector2(13, 13), U(kh ? 0xf8b330 : 0x1c5180));
            if (keepRing)
            {
                var c = U(0x21a121);
                dl.AddLine(ca + new Vector2(3, 6), ca + new Vector2(5.5f, 9), c, 2);
                dl.AddLine(ca + new Vector2(5.5f, 9), ca + new Vector2(10, 3.5f), c, 2);
            }
            dl.AddText(Px(ca.X + 21, by + (bh - line) / 2), U(Ink), keep);
            if (kh && ImGui.IsMouseClicked(ImGuiMouseButton.Left)) keepRing = !keepRing;

            float cw = ImGui.CalcTextSize("Close").X + 40;
            if (XpPush(dl, Px(fb.X - Bd - Pad - cw, by), new Vector2(cw, bh), "Close", true) || Raylib.IsKeyPressed(KeyboardKey.Escape))
            {
                inspectOpen = false;
                if (!keepRing || w == null) ringId = 0;
            }
            ImGui.End();
        }

        // Labelled rows (label in bold, its words wrapped beside it); returns the new y.
        float Rows(ImDrawListPtr dl, Vector2 o, float W, float y, List<(string k, string v)> rows)
        {
            float lw = rows.Count == 0 ? 0 : rows.Max(r => BoldW(r.k + ":")) + 12;
            foreach (var (k, v) in rows)
            {
                BoldText(dl, Px(o.X, o.Y + y), Ink, k + ":");
                y += Rich(dl, new Vector2(o.X + lw, o.Y + y), W - lw, v, Ink) + 4;
            }
            return y;
        }

        // Headed paragraphs: a bold head, the words under it.
        float Notes(ImDrawListPtr dl, Vector2 o, float W, float y, float line, List<(string head, string body)> notes)
        {
            foreach (var (head, body) in notes)
            {
                y += Rich(dl, new Vector2(o.X, o.Y + y), W, head, Navy, true, true) + 1;
                y += Rich(dl, new Vector2(o.X + 12, o.Y + y), W - 12, body, Ink) + 8;
            }
            return y;
        }

        float GeneralPage(ImDrawListPtr dl, Vector2 o, float W, float line, Walker w)
        {
            float s = line * 2;
            DotSwatch(dl, Px(o.X + 2, o.Y + 2), s, w);
            BoldText(dl, Px(o.X + s + 16, o.Y + 1), Ink, sim.DotName(w));
            dl.AddText(Px(o.X + s + 16, o.Y + line + 5), U(Shade), sim.DotSubtitle(w));
            float y = s + 16;
            dl.AddLine(Px(o.X, o.Y + y), Px(o.X + W, o.Y + y), U(Etch));
            y = Rows(dl, o, W, y + 10, sim.GeneralRows(w)) + 6;
            y = Heading(dl, o, W, y, line, "Character");
            foreach (var (name, blurb) in sim.CharacterOf(w))
            {
                BoldText(dl, Px(o.X, o.Y + y), Ink, name);
                float nw = MathF.Max(BoldW(name) + 12, line * 6);
                y += Rich(dl, new Vector2(o.X + nw, o.Y + y), W - nw, blurb, Shade) + 3;
            }
            y += 8;
            dl.AddLine(Px(o.X, o.Y + y), Px(o.X + W, o.Y + y), U(Etch));
            return y + 8 + Rich(dl, new Vector2(o.X, o.Y + y + 8), W, sim.InspectSummary(w), Ink);
        }

        float BondsPage(ImDrawListPtr dl, Vector2 o, float W, float line, Walker w) => Notes(dl, o, W, 0, line, sim.BondRows(w));

        float HealthPage(ImDrawListPtr dl, Vector2 o, float W, float line, Walker w)
        {
            float y = Rows(dl, o, W, 0, sim.HealthRows(w)) + 8;
            dl.AddLine(Px(o.X, o.Y + y), Px(o.X + W, o.Y + y), U(Etch));
            return Notes(dl, o, W, y + 10, line, sim.HealthNotes(w));
        }

        float StoryPage(ImDrawListPtr dl, Vector2 o, float W, float line, Walker w)
        {
            if (w.Story.Count == 0)
                return Rich(dl, o, W, "Nothing written down yet: the town began keeping life stories after they came.", Shade);
            float y = Rich(dl, o, W, "Newest first: what happened to them, in the town's words.", Shade) + 8;
            float ww = ImGui.CalcTextSize("Day 00, afternoon").X + 14;
            for (int i = w.Story.Count - 1; i >= 0; i--)
            {
                var l = w.Story[i];
                dl.AddText(Px(o.X, o.Y + y), U(Navy), Sim.WhenWords(l.T));
                y += Rich(dl, new Vector2(o.X + ww, o.Y + y), W - ww, l.S, Ink) + 6;
            }
            return y;
        }
    }
}
