using System.Numerics;
using ImGuiNET;
using Raylib_cs;

namespace Dotburg;

// Inspecting a dot-man: click a dot on the picture, or a building and then a name, and the Messenger becomes their
// page (mock-up D, 0.96): who they are where the leader sits, General, Bonds and Health where the contacts were, their
// life story as a chat, and the ring and the way back where the typing box was. Nothing covers the town, so you can
// read about them and watch them walk at once. It shows the truth (Inspect.cs), not hearsay. When the window is too
// narrow for the Messenger, the same page opens in a modal window of its own.
public partial class Program
{
    partial class App
    {
        static readonly string[] InspectTabs = { "General", "Bonds", "Health" };
        int inspectId;               // the dot-man whose page is open (0: none)
        string inspectName = "";     // their name when it opened, for after they are gone
        bool inspectOpen;            // their page is showing (in the Messenger, or in its own window)
        int inspectTab;
        bool storyToEnd;             // scroll the life story to its newest line
        bool keepRing = true;        // keep the ring on them after going back
        int ringId;                  // the dot-man ringed on the picture (0: none)
        int pickRank = -1;           // the building whose people are listed to pick from, or -1
        Walker? hoverDot;            // the dot under the mouse this frame
        bool toastHot;               // a toast is under the mouse: clicks are its own
        bool msnShown = true;        // the Messenger is on screen this frame (DrawUi)

        void OpenInspect(Walker w)
        {
            inspectId = ringId = w.Id;
            inspectName = sim.DotName(w);
            inspectOpen = true;
            overviewOpen = false;
            inspectTab = 0;
            pickRank = -1;
            listTop = storyToEnd = true;
        }

        // A link on a page (0.96.2): turn the page to that dot-man, or to the short page of someone gone.
        void OpenInspectId(int id)
        {
            if (sim.DotById(id) is { } w) { OpenInspect(w); return; }
            if (sim.MemoryOf(id) is not { } m) return;
            inspectId = id;
            inspectName = m.N;
            inspectOpen = true;
            overviewOpen = false;
            inspectTab = 0;
            listTop = storyToEnd = true;
        }

        // Back to the contacts: the ring stays if "Keep them ringed" is ticked and they are still here.
        void CloseInspect()
        {
            inspectOpen = false;
            if (!keepRing || sim.DotById(inspectId) == null) ringId = 0;
            scrollToEnd = true;   // the talk may have moved on while the page was up
        }

        // --inspect N, --inspect-tab T, --pick R: open the page on the first frame, for screenshots.
        void TestInspect()
        {
            if (testOverview >= 0) { OpenOverview(); overviewMain = Math.Min(testOverview, 2); overviewTab = Math.Clamp(testOverview - 2, 0, OverviewTabs.Length - 1); testOverview = -1; }
            if (testPick >= 0 && testPick < sim.Built.Count) { pickRank = testPick; testPick = -1; }
            if (testGone && sim.Dead.Count > 0) { OpenInspectId(sim.Dead[^1].I); testGone = false; return; }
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

        // Rings on the picture: the dot under the mouse, and the one whose page is open (or kept) wherever they are.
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

        // A click on the picture (after the toasts have had theirs): a dot opens their page; a building with people
        // lists them (one opens at once); a click on nothing clears a kept ring, unless a page is open.
        void InspectClick()
        {
            if (modal || toastHot || !ImGui.IsMouseClicked(ImGuiMouseButton.Left)) return;
            var m = BirbEngine.Input.GetMousePosition();
            if (m.X < townRect.X || m.Y < townRect.Y || m.X >= townRect.X + townRect.Width || m.Y >= townRect.Y + townRect.Height) return;
            if (hoverDot != null) { OpenInspect(hoverDot); return; }
            if (hoverRank >= 0)
            {
                var people = sim.PeopleOfLot(hoverRank);
                if (people.Count == 1) { OpenInspect(people[0]); return; }
                if (people.Count > 1) { pickRank = hoverRank; listTop = true; return; }
            }
            if (!inspectOpen) ringId = 0;
        }

        // The hover tip over a dot: who it is, and that a click opens their page.
        void DotTip()
        {
            if (hoverDot == null) return;
            ImGui.BeginTooltip();
            BoldItem(sim.DotName(hoverDot));
            if (!TownAlone) ImGui.TextUnformatted(panelsOn ? "Click to see their page in the Messenger." : "Click to ring them; their page shows with the panels (H).");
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
            if (XpPush(dl, Px(x1 - cw, fb.Y - Bd - Pad - bh), new Vector2(cw, bh), "Cancel", true) || BirbEngine.Input.IsKeyPressed(KeyboardKey.Escape)) pickRank = -1;
            ImGui.End();
            if (chosen != null) OpenInspect(chosen);
        }

        // A dot-man's colour as a little swatch with the half-black shadow the picture gives them.
        void DotSwatch(ImDrawListPtr dl, Vector2 at, float s, Walker w) => DotSwatch(dl, at, s, w.C, w.Lead);
        void DotSwatch(ImDrawListPtr dl, Vector2 at, float s, int colour, bool lead)
        {
            int c = Content.DotColors[Math.Clamp(colour, 0, Content.DotColors.Length - 1)];
            dl.AddRectFilled(at, at + new Vector2(s, s), U(c));
            dl.AddRectFilled(at + new Vector2(0, s), at + new Vector2(s, s + MathF.Max(2, s / 4)), U(0x000000, 0.5f));
            if (lead) dl.AddRect(at - new Vector2(1, 1), at + new Vector2(s + 1, s + 1), U(0xf2d050), 0, ImDrawFlags.None, 2);
        }

        // The fallback when the window is too narrow for the Messenger: the same page in a modal window.
        void InspectBox()
        {
            float sw = Raylib.GetScreenWidth(), sh = Raylib.GetScreenHeight(), line = ImGui.GetTextLineHeight();
            var dl = ModalBack("inspectBlock", sw, sh);
            float fw = MathF.Min(sw - 24, MathF.Max(460, line * 30)), fh = MathF.Min(sh - 24, MathF.Max(560, line * 42));
            var fa = Px((sw - fw) / 2, (sh - fh) / 2);
            var fb = fa + new Vector2(fw, fh);
            XpWindowOn(dl, fa, fb, sim.DotById(inspectId) is { } w ? sim.DotName(w) : inspectName);
            var sk = LeaderScheme();
            SkinBack(dl, new Vector2(fa.X + Bd, fa.Y + Bd + TitleH), fb - new Vector2(Bd, Bd), sk);
            DotPage(dl, fa.X + Bd + Pad, fb.X - Bd - Pad, fa.Y + Bd + TitleH + Pad, fb.Y - Bd - Pad, sk, true, true);
            ImGui.End();
        }

        // The dot-man's page between x0 and x1, from y down to bottom: in the Messenger (boxed false: each part is an
        // Area of its own) or in the fallback window (boxed: children of the current window). Live: the buttons take
        // the mouse. Returns the status line.
        string DotPage(ImDrawListPtr dl, float x0, float x1, float y, float bottom, MsnScheme sk, bool live, bool boxed = false)
        {
            float line = ImGui.GetTextLineHeight();
            var w = sim.DotById(inspectId);
            var mem = w == null ? sim.MemoryOf(inspectId) : null;   // someone gone, remembered (0.96.2)
            string name = w != null ? sim.DotName(w) : inspectName;
            int unread = Contacts().Sum(r => r.Unread);
            bool back = live && BirbEngine.Input.IsKeyPressed(KeyboardKey.Escape);

            // Who they are, where the leader sits: their colour, name and doing, age and colour; Contacts on the right.
            y = PageTop(dl, x0, x1, y, sk, live, (pdl, at, sq) =>
            {
                if (w != null) DotSwatch(pdl, at, sq, w);
                else if (mem != null) DotSwatch(pdl, at, sq, mem.C, false);
            }, name, w != null ? $"({sim.DoingWords(w)})" : "", w != null ? sim.DotSubtitle(w) : mem != null ? mem.H : $"No longer in {sim.Name}", ref back,
                w != null ? sim.DotSubtitle(w, true) : "");

            // The split: the tabbed facts take a little under half, the life story the rest, the bottom row its line.
            float boxH = line + 22, bh = line + 10;
            float avail = bottom - Pad - boxH - Gap - y;
            float tabH = line + 8;
            float factsH = MathF.Floor(MathF.Max(tabH + line * 6, avail * 0.46f));

            // General, Bonds and Health, as XP drew tabs.
            PageTabs(dl, x0, y, InspectTabs, ref inspectTab, sk, live);
            var pa = Px(x0, y + tabH);
            var pb = Px(x1, y + factsH);
            Pane(dl, pa, pb, sk, Paper, 3);
            if (!boxed) Area("dotFacts", pa, pb);
            if (w == null && mem != null)
                ScrollField(dl, "dotFactsC", pa, pb, (cdl, o, W) => Rows(cdl, o, W, 0, sim.MemoryRows(mem)), false);
            else if (w == null)
                ScrollField(dl, "dotFactsC", pa, pb, (cdl, o, W) => Rich(cdl, o, W, $"{inspectName} is no longer in {sim.Name}.", Ink), false);
            else
                ScrollField(dl, "dotFactsC", pa, pb, (cdl, o, W) => inspectTab switch
                {
                    0 => GeneralPage(cdl, o, W, line, w),
                    1 => BondsPage(cdl, o, W, w),
                    _ => HealthPage(cdl, o, W, w),
                }, false);
            if (!boxed) ImGui.End();
            y = pb.Y + Gap;

            // The life story as a chat, newest at the bottom, under a header like the talk's "To:" line.
            var cA = new Vector2(x0, y);
            var cB = new Vector2(x1, bottom - Pad - boxH - Gap);
            Pane(dl, cA, cB, sk);
            float hx = cA.X + 8, hy = cA.Y + 4;
            dl.PushClipRect(new Vector2(hx, hy), new Vector2(cB.X - 6, hy + line * 2 + 6), true);
            string ls = "Life story: ";
            dl.AddText(Px(hx, hy + 1), U(Shade), ls);
            float lw = ImGui.CalcTextSize(ls).X;
            BoldText(dl, Px(hx + lw, hy + 1), Ink, name);
            dl.AddText(Px(hx + lw + BoldW(name) + 8, hy + 1), U(Shade), $"<{Sim.Slug(name)}@{Sim.Slug(sim.Name)}.town>");
            dl.AddText(Px(hx, hy + line + 4), U(Shade), "What happened to them, newest at the bottom.");
            dl.PopClipRect();
            float hist = hy + line * 2 + 8;
            dl.AddLine(new Vector2(cA.X + 1, hist), new Vector2(cB.X - 1, hist), U(sk.Edge));
            var sA = new Vector2(cA.X + 2, hist + 1);
            var sB = cB - new Vector2(2, 4);
            if (boxed) ImGui.SetCursorScreenPos(sA); else Area("dotStory", sA, sB);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(8, 6));
            ImGui.BeginChild("dotStoryC" + inspectId, sB - sA, ImGuiChildFlags.AlwaysUseWindowPadding, ImGuiWindowFlags.NoBackground);
            if (w == null) ImGui.TextColored(V(Shade), "Their story went with them.");
            else if (w.Story.Count == 0) RichItem("Nothing written down yet: the town began keeping life stories after they came.", Shade);
            else
                foreach (var l in w.Story)
                {
                    RichItem(Sim.WhenWords(l.T) + ":", Shade);
                    RichItem(l.S, Ink, 12);
                    ImGui.Dummy(new Vector2(1, 4));
                }
            if (storyToEnd || ImGui.GetScrollY() >= ImGui.GetScrollMaxY() - 4) ImGui.SetScrollHereY(1f);
            storyToEnd = false;
            ImGui.EndChild();
            ImGui.PopStyleVar();
            if (!boxed) ImGui.End();

            // Where the typing box was: keep them ringed, and the way back.
            var kA = new Vector2(x0, bottom - Pad - boxH);
            var kB = new Vector2(x1, bottom - Pad);
            Pane(dl, kA, kB, sk);
            string bl = "Back to contacts";
            float bbw = ImGui.CalcTextSize(bl).X + 28;
            var bA = Px(kB.X - bbw - 6, kA.Y + (boxH - bh) / 2);
            if (GlossButton(dl, bA, bA + new Vector2(bbw, bh), bl, sk, live)) back = true;
            if (TickBox(dl, Px(kA.X + 10, kA.Y + (boxH - 13) / 2), "Keep them ringed on the picture", keepRing, live, bA.X - 8)) keepRing = !keepRing;

            if (linkGo != 0) { int go = linkGo; linkGo = 0; OpenInspectId(go); return $"Looking at {inspectName}."; }
            if (back) CloseInspect();
            if (w == null) return $"{inspectName} is no longer in {sim.Name}.";
            return $"Looking at {name}." + (unread > 0 ? $" {unread} new message{(unread == 1 ? "" : "s")} in Contacts." : "");
        }

        // The top strip of a page in the Messenger, where the leader sits: a framed picture (drawn by pic at its
        // spot and size), a bold name with dim words after it, a line under it, and the Contacts button with the
        // unread count on the right. A brief line stands in for sub when sub will not fit. Sets back when Contacts is
        // clicked; returns the y below the strip.
        float PageTop(ImDrawListPtr dl, float x0, float x1, float y, MsnScheme sk, bool live, Action<ImDrawListPtr, Vector2, float> pic,
            string name, string after, string sub, ref bool back, string brief = "")
        {
            float line = ImGui.GetTextLineHeight();
            int unread = Contacts().Sum(r => r.Unread);
            float ps = MathF.Max(48, line * 2 + 12);
            Pane(dl, new Vector2(x0, y), new Vector2(x0 + ps, y + ps), sk, Paper, 4);
            float sq = MathF.Floor((ps - 12) / 1.25f);
            pic(dl, Px(x0 + (ps - sq) / 2, y + 6), sq);
            string cl = "Contacts", n = unread.ToString();
            float bh = line + 10, badge = unread > 0 ? ImGui.CalcTextSize(n).X + 10 : 0;
            float bw = 20 + ImGui.CalcTextSize(cl).X + (unread > 0 ? 6 + badge : 0) + 10;
            var ba = Px(x1 - bw, y + (ps - bh) / 2);
            if (GlossButton(dl, ba, ba + new Vector2(bw, bh), "", sk, live)) back = true;
            float cx = ba.X + 10, cy = ba.Y + bh / 2;
            dl.AddLine(new Vector2(cx + 3, cy - 4), new Vector2(cx - 1, cy), U(Navy), 1.8f);
            dl.AddLine(new Vector2(cx - 1, cy), new Vector2(cx + 3, cy + 4), U(Navy), 1.8f);
            dl.AddText(Px(cx + 10, cy - line / 2), U(Ink), cl);
            if (unread > 0)
            {
                var qa = Px(cx + 16 + ImGui.CalcTextSize(cl).X, cy - line / 2);
                dl.AddRectFilled(qa, qa + new Vector2(badge, line), U(0xd9531e), line / 2);
                dl.AddText(Px(qa.X + 5, qa.Y), U(Hi), n);
            }
            if (live && ImGui.IsMouseHoveringRect(ba, ba + new Vector2(bw, bh), false))
                Tip(unread > 0 ? $"Back to the contacts: {unread} new message{(unread == 1 ? "" : "s")} waiting." : "Back to the contacts and the talk.");
            float tx = x0 + ps + 8;
            dl.PushClipRect(new Vector2(tx, y), new Vector2(ba.X - 6, y + ps), true);
            BoldText(dl, Px(tx, y + 2), sk.Text, name);
            if (after != "") dl.AddText(Px(tx + BoldW(name) + 6, y + 2), U(sk.Dim), after);
            if (brief != "" && ImGui.CalcTextSize(sub).X > ba.X - 6 - tx) sub = brief;   // too long beside Contacts
            Rich(dl, new Vector2(tx, y + line + 6), 0, sub, sk.Motto);
            dl.PopClipRect();
            return y + ps + Gap;
        }

        // A row of XP tabs from x0 at y: the chosen one forward with an orange top edge; a click picks another.
        void PageTabs(ImDrawListPtr dl, float x0, float y, string[] tabs, ref int tab, MsnScheme sk, bool live)
        {
            float tabH = ImGui.GetTextLineHeight() + 8, tabX = x0 + 4;
            for (int i = 0; i < tabs.Length; i++)
            {
                bool on = i == tab;
                float tw = ImGui.CalcTextSize(tabs[i]).X + 20;
                var ta = Px(tabX, y + (on ? 0 : 2));
                var tb = Px(tabX + tw, y + tabH + (on ? 1 : 0));
                bool hot = live && ImGui.IsMouseHoveringRect(ta, tb, false);
                if (on) dl.AddRectFilled(ta, tb, U(Paper));
                else Grad(dl, ta, tb, 0xffffff, 0xecebe5);
                dl.AddRect(ta, tb + new Vector2(0, on ? 0 : 1), U(sk.Edge));
                if (on || hot) dl.AddRectFilled(ta, Px(tb.X, ta.Y + 3), U(on ? 0xffc83c : 0xf8b330));
                dl.AddText(Px(tabX + 10, y + (on ? 4 : 5)), U(Ink), tabs[i]);
                if (hot && ImGui.IsMouseClicked(ImGuiMouseButton.Left) && !on) { tab = i; listTop = true; }
                tabX += tw + 1;
            }
        }

        // An XP tick box with its label, clipped at right; true when clicked.
        bool TickBox(ImDrawListPtr dl, Vector2 ca, string label, bool on, bool live, float right)
        {
            float line = ImGui.GetTextLineHeight();
            var kb = new Vector2(MathF.Min(right, ca.X + 21 + ImGui.CalcTextSize(label).X), ca.Y + 13);
            bool hot = live && ImGui.IsMouseHoveringRect(ca, kb, false);
            dl.AddRectFilled(ca, ca + new Vector2(13, 13), U(Paper));
            dl.AddRect(ca, ca + new Vector2(13, 13), U(hot ? 0xf8b330 : 0x1c5180));
            if (on)
            {
                var c = U(0x21a121);
                dl.AddLine(ca + new Vector2(3, 6), ca + new Vector2(5.5f, 9), c, 2);
                dl.AddLine(ca + new Vector2(5.5f, 9), ca + new Vector2(10, 3.5f), c, 2);
            }
            dl.PushClipRect(ca, new Vector2(right, ca.Y + line + 4), true);
            dl.AddText(Px(ca.X + 21, ca.Y + (13 - line) / 2), U(Ink), label);
            dl.PopClipRect();
            return hot && ImGui.IsMouseClicked(ImGuiMouseButton.Left);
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
        float Notes(ImDrawListPtr dl, Vector2 o, float W, float y, List<(string head, string body)> notes)
        {
            foreach (var (head, body) in notes)
            {
                y += Rich(dl, new Vector2(o.X, o.Y + y), W, head, Navy, true, true) + 1;
                y += Rich(dl, new Vector2(o.X + 12, o.Y + y), W - 12, body, Ink) + 8;
            }
            return y;
        }

        // General: home, doing, work, family and how they came; their character; a one-line summary.
        float GeneralPage(ImDrawListPtr dl, Vector2 o, float W, float line, Walker w)
        {
            float y = Rows(dl, o, W, 0, sim.GeneralRows(w)) + 6;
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

        float BondsPage(ImDrawListPtr dl, Vector2 o, float W, Walker w) => Notes(dl, o, W, 0, sim.BondRows(w));

        static readonly int[] HealthInk = { 0x2f7d40, 0x8f5c00, 0xc0281a };   // healthy, something wrong, in danger
        int testBadRow = -1;         // shots: pretend the mouse points at this line of the Health tab

        // Health (0.100): how bad it is and what they can still do beside a small figure, then what is wrong, part by
        // part. Pointing at a line lights its spot on the figure.
        float HealthPage(ImDrawListPtr dl, Vector2 o, float W, Walker w)
        {
            var look = sim.LookAt(w);
            float line = ImGui.GetTextLineHeight();
            float cell = MathF.Max(3, MathF.Floor(line / 3.5f)), figW = cell * 16, tx = figW + 16, tw = W - tx;

            // Beside the figure: the state, the biggest worry, then only what they do worse than before.
            BoldText(dl, Px(o.X + tx, o.Y), HealthInk[look.Level], look.State);
            float y = line + 4;
            y += Rich(dl, new Vector2(o.X + tx, o.Y + y), tw, look.Worry, Ink) + 8;
            if (look.Can.Count > 0)
            {
                y += Rich(dl, new Vector2(o.X + tx, o.Y + y), tw, "What they can still do", Navy, true, true) + 2;
                float cw = look.Can.Max(c => ImGui.CalcTextSize(c.What).X) + 14;
                foreach (var c in look.Can)
                {
                    dl.AddText(Px(o.X + tx, o.Y + y), U(Ink), c.What);
                    y += Rich(dl, new Vector2(o.X + tx + cw, o.Y + y), tw - cw, c.Word, HealthInk[c.Level]) + 2;
                }
            }
            if (look.Bad.Count == 0) y += 6 + Rich(dl, new Vector2(o.X + tx, o.Y + y + 6), tw, look.Foot, Shade);
            y = MathF.Max(y, cell * 26) + 10;

            // What is wrong, the worst first.
            int hot = -1;
            if (look.Bad.Count > 0)
            {
                y = Heading(dl, o, W, y, line, "What is wrong");
                float lw = MathF.Min(W * 0.4f, look.Bad.Max(r => BoldW(r.Where)) + 14);
                for (int i = 0; i < look.Bad.Count; i++)
                {
                    var r = look.Bad[i];
                    float h = BadRow(dl, o, W, y, lw, line, r, false);
                    var ra = Px(o.X - 4, o.Y + y - 2);
                    var rb = Px(o.X + W + 4, o.Y + y + h + 2);
                    if (i == testBadRow || ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(ra, rb)) { hot = i; dl.AddRectFilled(ra, rb, U(0xfff1c9)); }
                    BadRow(dl, o, W, y, lw, line, r, true);
                    y += h + 6;
                }
                y += Rich(dl, new Vector2(o.X, o.Y + y + 2), W, look.Foot, Shade) + 2;
            }
            Figure(dl, Px(o.X, o.Y), cell, w, look, hot);
            return y;
        }

        // One line of what is wrong: where, what, the race if there is one, and more about it. Draw false only measures.
        float BadRow(ImDrawListPtr dl, Vector2 o, float W, float y, float lw, float line, HealthBad r, bool draw)
        {
            float x = o.X + lw, w = W - lw, h = 0;
            if (draw) BoldText(dl, Px(o.X, o.Y + y), Ink, r.Where);
            h += Rich(dl, new Vector2(x, o.Y + y), w, r.What, HealthInk[r.Level], draw);
            if (r.Against >= 0)
            {
                string against = r.Where == "Illness" ? "The illness" : r.Where == "Poison" ? "The poison" : "Infection", fight = "Fighting it";
                float nw = MathF.Max(ImGui.CalcTextSize(against).X, ImGui.CalcTextSize(fight).X) + 10;
                foreach (var (name, v, col) in new[] { (against, r.Against, HealthInk[2]), (fight, r.Fight, HealthInk[0]) })
                {
                    h += 2;
                    if (draw)
                    {
                        dl.AddText(Px(x, o.Y + y + h), U(Shade), name);
                        var a = Px(x + nw, o.Y + y + h + line * 0.25f);
                        var b = Px(x + w, o.Y + y + h + line * 0.8f);
                        dl.AddRectFilled(a, b, U(0xe4e0d4));
                        dl.AddRectFilled(a, new Vector2(a.X + (b.X - a.X) * (float)v, b.Y), U(col));
                        dl.AddRect(a, b, U(Etch));
                    }
                    h += line;
                }
            }
            if (r.More != "") h += 1 + Rich(dl, new Vector2(x, o.Y + y + h + 1), w, r.More, Shade, draw);
            return h;
        }

        // A small dot-man facing us, 16 by 26 cells, in their own colour (their right side is on our left), with each hurt
        // place marked; the line being pointed at shows white.
        void Figure(ImDrawListPtr dl, Vector2 at, float s, Walker w, HealthLook look, int hot)
        {
            void R(int col, int x, int y, int cw, int ch, float alpha = 1) => dl.AddRectFilled(at + new Vector2(x * s, y * s), at + new Vector2((x + cw) * s, (y + ch) * s), U(col, alpha));
            int shirt = Content.DotColors[Math.Clamp(w.C, 0, Content.DotColors.Length - 1)];
            const int Skin = 0xe8b98a, Hair = 0x5a3a22, Eye = 0x2b1a10, Legs = 0x4a3a2c, Shoe = 0x1d140c;
            R(Hair, 5, 1, 6, 2); R(Skin, 5, 3, 6, 5); R(Skin, 4, 5, 1, 1); R(Skin, 11, 5, 1, 1); R(Eye, 6, 4, 1, 1); R(Eye, 9, 4, 1, 1);
            R(shirt, 4, 8, 8, 8); R(shirt, 2, 8, 2, 6); R(shirt, 12, 8, 2, 6); R(0x000000, 4, 8, 1, 8, 0.12f); R(0x000000, 11, 8, 1, 8, 0.12f);
            R(Skin, 2, 14, 2, 2); R(Skin, 12, 14, 2, 2);
            R(Legs, 5, 16, 6, 8); R(0x3a2c1f, 7, 17, 2, 7); R(Shoe, 4, 24, 4, 1); R(Shoe, 8, 24, 4, 1);
            // The line pointed at goes last, so a mark beside it never covers it.
            foreach (int i in Enumerable.Range(0, look.Bad.Count).OrderBy(i => i == hot))
            {
                bool on = i == hot;
                int col = on ? 0xffffff : look.Bad[i].Level == 2 ? 0xe03020 : 0xf0a020, edge = on ? 0xc8301c : 0x4a0a06;
                foreach (string spot in look.Bad[i].Spots)
                {
                    if (spot == "all") { if (on) dl.AddRect(at + new Vector2(s, 0), at + new Vector2(15 * s, 26 * s), U(edge), 0, ImDrawFlags.None, 2); continue; }
                    if (spot == "side") { float al = on ? 0.75f : 0.3f; R(0x40304a, 8, 8, 6, 8, al); R(0x40304a, 8, 16, 3, 8, al); continue; }
                    var (x, y) = SpotOn(spot);
                    R(edge, x - 1, y, 3, 1); R(edge, x, y - 1, 1, 3); R(col, x, y, 1, 1);
                }
            }
        }

        // Where a body part is on the figure.
        static (int x, int y) SpotOn(string part) => part switch
        {
            "head" => (7, 2), "eyel" => (9, 4), "eyer" => (6, 4), "earl" => (12, 5), "earr" => (3, 5), "jaw" => (7, 7), "neck" => (7, 8),
            "heart" => (9, 10), "lungl" => (10, 10), "lungr" => (5, 10), "liver" => (6, 12), "stomach" => (8, 13), "kidney" => (6, 14), "back" => (8, 14),
            "arml" => (13, 11), "armr" => (2, 11), "handl" => (13, 15), "handr" => (2, 15), "legl" => (9, 20), "legr" => (6, 20), _ => (8, 11),
        };
    }
}
