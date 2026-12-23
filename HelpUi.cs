using System.Diagnostics;
using System.Numerics;
using ImGuiNET;
using Raylib_cs;

namespace Dotburg;

// Help > Dotburg Help (0.91): the wiki in an XP-style window over everything, with the contents on the left and
// one page on the right laid out like a game wiki: infobox on the right, a Contents box, tables, See also, the
// group's navbox and the category bar; the main page has portals and "Did you know...". Pages come from Wiki.cs.
// Links move between pages; Back returns. F1 opens it, Esc closes it.
public partial class Program
{
    partial class App
    {
        bool helpOpen;                           // the help window is up
        string helpPage = "";                    // the page shown
        readonly Stack<string> helpBack = new(); // pages to go back to
        bool helpTop;                            // scroll the page back to the top this frame
        float helpScrollTo = -1;                 // a Contents link asked to scroll here
        readonly List<float> helpHeads = new();  // where each heading of the shown page sat last frame
        readonly Dictionary<string, Texture2D> helpTex = new();   // wiki screenshots, loaded when first shown
        string helpZoom = "";                    // the picture shown full size over the help window, if any

        // Wiki colours, as on the web page: tan headers and parchment boxes inside the white page.
        const int WikiHead = 0xd6c49d, WikiHead2 = 0xe8dcbf, WikiBox = 0xf6f0e1, WikiEdge = 0xa8977a, WikiLink = 0x7a4b12,
                  WikiHot = 0xa8641a, WikiZebra = 0xf3ecdb;

        // Opens help on a page (the main page if none), remembering the page left for Back.
        void OpenHelp(string id = "")
        {
            if (!helpOpen) helpBack.Clear();
            else if (helpPage != id) helpBack.Push(helpPage);
            helpOpen = true;
            helpPage = Wiki.Find(id) != null ? id : Wiki.Pages[0].Id;
            helpTop = true;
            menuOpen = 0;
            helpZoom = "";
        }

        // Writes the wiki as a web page next to Dotburg (or in the temp folder if that cannot be written) and opens
        // it in the default browser, on the page being read.
        void OpenWikiInBrowser()
        {
            if (BirbEngine.Harness.Active) return;   // a tool run (chaos clicks Help) never opens another program
            string path = Path.Combine(AppContext.BaseDirectory, "Dotburg Wiki.html");
            try { Wiki.WriteHtml(path, Version); }
            catch { path = Path.Combine(Path.GetTempPath(), "Dotburg Wiki.html"); Wiki.WriteHtml(path, Version); }
            string url = new Uri(path).AbsoluteUri + (helpOpen && helpPage.Length > 0 ? "#" + Uri.EscapeDataString(helpPage) : "");
            try { Process.Start(new ProcessStartInfo("explorer.exe", $"\"{url}\"") { UseShellExecute = true }); }
            catch { try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); } catch { } }
        }

        // The help window, drawn last. A full-screen see-through window holds it, so the town below ignores the
        // mouse, and the two panes are child windows of it, so they scroll with the wheel.
        void HelpBox()
        {
            float sw = Raylib.GetScreenWidth(), sh = Raylib.GetScreenHeight();
            float line = ImGui.GetTextLineHeight();
            if (helpZoom.Length > 0) { HelpZoomBox(sw, sh, line); return; }
            if (BirbEngine.Input.IsKeyPressed(KeyboardKey.Escape)) { helpOpen = false; return; }
            if (BirbEngine.Input.IsKeyPressed(KeyboardKey.Backspace) && helpBack.Count > 0) { helpPage = helpBack.Pop(); helpTop = true; }

            ImGui.SetNextWindowPos(Vector2.Zero);
            ImGui.SetNextWindowSize(new Vector2(sw, sh));
            ImGui.SetNextWindowFocus();
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
            ImGui.Begin("helpBlock", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoMove |
                ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoScrollWithMouse);
            ImGui.PopStyleVar(2);
            var dl = ImGui.GetWindowDrawList();
            dl.AddRectFilled(Vector2.Zero, new Vector2(sw, sh), U(0x000000, 0.35f));

            // The window: as large as fits, up to a comfortable reading size.
            float w = MathF.Min(sw - 24, MathF.Max(720, line * 60)), h = MathF.Min(sh - 24, MathF.Max(500, line * 38));
            var a = Px((sw - w) / 2, (sh - h) / 2);
            var b = a + new Vector2(w, h);
            XpWindowOn(dl, a, b, "Dotburg Help - " + (Wiki.Find(helpPage)?.Title ?? "Main page"));

            // The button row: Back and Main page on the left, the browser and Close on the right.
            float bh = line + 12, top = a.Y + Bd + TitleH + Pad, left = a.X + Bd + Pad, right = b.X - Bd - Pad;
            float backW = ImGui.CalcTextSize("Back").X + 40, homeW = ImGui.CalcTextSize("Main page").X + 30;
            float webW = ImGui.CalcTextSize("Open in browser").X + 30, closeW = ImGui.CalcTextSize("Close").X + 40;
            bool canBack = helpBack.Count > 0;
            if (XpPush(dl, Px(left, top), new Vector2(backW, bh), "Back") && canBack) { helpPage = helpBack.Pop(); helpTop = true; }
            if (!canBack) dl.AddRectFilled(Px(left, top), Px(left + backW, top + bh), U(Face, 0.55f), 3);
            if (XpPush(dl, Px(left + backW + Pad, top), new Vector2(homeW, bh), "Main page") && helpPage != Wiki.Pages[0].Id) OpenHelp(Wiki.Pages[0].Id);
            if (XpPush(dl, Px(right - closeW - Pad - webW, top), new Vector2(webW, bh), "Open in browser")) OpenWikiInBrowser();
            if (XpPush(dl, Px(right - closeW, top), new Vector2(closeW, bh), "Close", true)) { ImGui.End(); helpOpen = false; return; }

            // The two panes: white fields with XP's thin edge, each a scrolling child window.
            float paneTop = top + bh + Pad, paneBot = b.Y - Bd - Pad;
            float tocW = MathF.Min(w * 0.26f, line * 13);
            var ta = Px(left, paneTop); var tb = Px(left + tocW, paneBot);
            var pa = Px(left + tocW + Gap, paneTop); var pb = Px(right, paneBot);
            Sunken(dl, ta, tb, Paper);
            Sunken(dl, pa, pb, Paper);
            HelpContents(ta + new Vector2(1, 1), tb - new Vector2(1, 1), line);
            HelpPage(pa + new Vector2(1, 1), pb - new Vector2(1, 1), line);
            ImGui.End();
        }

        // A wiki picture full size over a dark screen: a screenshot at its own size (smaller if the window is), a
        // sprite as large as fits. A click anywhere, Esc or Backspace returns to the help window.
        void HelpZoomBox(float sw, float sh, float line)
        {
            ImGui.SetNextWindowPos(Vector2.Zero);
            ImGui.SetNextWindowSize(new Vector2(sw, sh));
            ImGui.SetNextWindowFocus();
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
            ImGui.Begin("helpBlock", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoMove |
                ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoScrollWithMouse);
            ImGui.PopStyleVar(2);
            var dl = ImGui.GetWindowDrawList();
            dl.AddRectFilled(Vector2.Zero, new Vector2(sw, sh), U(0x0f0a05, 0.9f));

            float aspect = Wiki.Aspect(helpZoom);
            var (nw, _) = helpZoom.StartsWith("shot:") ? Wiki.PngSize(helpZoom) : (99999, 0);
            float maxW = sw - 32, maxH = sh - 32 - line * 2;
            float w = MathF.Min(MathF.Min(maxW, nw > 0 ? nw : maxW), maxH * aspect), h = w / aspect;
            var at = Px((sw - w) / 2, (sh - h - line * 2) / 2);
            DrawWikiPic(dl, helpZoom, at, new Vector2(w, h));
            const string hint = "Click anywhere or press Esc to close";
            dl.AddText(Px((sw - ImGui.CalcTextSize(hint).X) / 2, at.Y + h + line * 0.8f), U(0xb8a888), hint);

            if (ImGui.IsMouseReleased(ImGuiMouseButton.Left) || BirbEngine.Input.IsKeyPressed(KeyboardKey.Escape) || BirbEngine.Input.IsKeyPressed(KeyboardKey.Backspace))
                helpZoom = "";
            ImGui.End();
        }

        // The contents: each group's name in bold, then its pages; the page shown is highlighted. Categories last.
        void HelpContents(Vector2 a, Vector2 b, float line)
        {
            ImGui.SetCursorScreenPos(a);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(6, 6));
            ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, Vector2.Zero);
            ImGui.BeginChild("helpToc", b - a, ImGuiChildFlags.AlwaysUseWindowPadding, ImGuiWindowFlags.NoBackground);
            var dl = ImGui.GetWindowDrawList();
            float rowH = line + 4, width = ImGui.GetContentRegionAvail().X;
            void Row(WikiPage page, float indent)
            {
                var r = ImGui.GetCursorScreenPos();
                if (ImGui.InvisibleButton("toc" + page.Id, new Vector2(width, rowH)) && page.Id != helpPage) OpenHelp(page.Id);
                bool on = page.Id == helpPage, hot = ImGui.IsItemHovered();
                if (on) dl.AddRectFilled(r, r + new Vector2(width, rowH), U(Select));
                dl.AddText(Px(r.X + indent, r.Y + 2), U(on ? Hi : Ink), page.Title);
                if (hot && !on) dl.AddLine(Px(r.X + indent, r.Y + 2 + line), Px(r.X + indent + ImGui.CalcTextSize(page.Title).X, r.Y + 2 + line), U(Ink));
            }
            foreach (var g in Wiki.Groups)
            {
                var p = ImGui.GetCursorScreenPos();
                BoldText(dl, Px(p.X + 2, p.Y + 4), Navy, g);
                ImGui.Dummy(new Vector2(width, rowH + 4));
                foreach (var page in Wiki.InGroup(g)) Row(page, 14);
            }
            ImGui.Dummy(new Vector2(width, 6));
            if (Wiki.Find("categories") is { } cats) Row(cats, 2);
            ImGui.EndChild();
            ImGui.PopStyleVar(2);
        }

        // One page, laid out top to bottom on our own y: title, infobox floating right (text wraps beside it),
        // blocks with a Contents box before the first heading, the main page's portals, See also, navbox, categories.
        void HelpPage(Vector2 a, Vector2 b, float line)
        {
            var page = Wiki.Find(helpPage) ?? Wiki.Pages[0];
            bool isMain = page.Id == Wiki.Pages[0].Id;
            ImGui.SetCursorScreenPos(a);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(16, 12));
            ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, Vector2.Zero);
            ImGui.BeginChild("helpPage", b - a, ImGuiChildFlags.AlwaysUseWindowPadding, ImGuiWindowFlags.NoBackground);
            if (helpTop) { ImGui.SetScrollY(0); helpTop = false; helpHeads.Clear(); }
            if (helpScrollTo >= 0) { ImGui.SetScrollY(helpScrollTo); helpScrollTo = -1; }
            var dl = ImGui.GetWindowDrawList();
            var o = ImGui.GetCursorScreenPos();
            float W = ImGui.GetContentRegionAvail().X, y = 0;
            string? go = null;

            // Title, with a rule under it and the group in grey.
            BoldText(dl, Px(o.X, o.Y), Ink, isMain ? "Welcome to the Dotburg Wiki" : page.Title);
            y += line + 4;
            dl.AddLine(Px(o.X, o.Y + y), Px(o.X + W, o.Y + y), U(WikiEdge));
            y += 4;
            if (!isMain && page.Group.Length > 0) { dl.AddText(Px(o.X, o.Y + y), U(Shade), "From the Dotburg Wiki, in " + page.Group); y += line + 6; }
            else y += 6;

            // The infobox: beside the text when there is room, else above it.
            float ibW = 0, ibBottom = y, gap = 14;
            if (page.HasInfobox)
            {
                bool beside = W > line * 28;
                ibW = beside ? MathF.Min(line * 15, W * 0.42f) : W;
                ibBottom = Infobox(dl, o, W - ibW, y, ibW, line, page, ref go);
                if (!beside) { y = ibBottom + 10; ibW = 0; }
            }
            float WAt(float yy) => yy < ibBottom ? W - ibW - gap : W;

            var heads = Wiki.Headings(page);
            bool tocDone = heads.Count < 3;
            int headNo = 0;
            for (int bi = 0; bi < page.Blocks.Count; bi++)
            {
                var (kind, text) = page.Blocks[bi];
                if (kind == 'h' && !tocDone) { tocDone = true; y = TocBox(dl, o, y, heads, line) + 8; }
                switch (kind)
                {
                    case 'h':
                        y += 8;
                        while (helpHeads.Count <= headNo) helpHeads.Add(0);
                        helpHeads[headNo++] = y;
                        BoldText(dl, Px(o.X, o.Y + y), Ink, Wiki.Plain(text));
                        y += line + 3;
                        dl.AddLine(Px(o.X, o.Y + y), Px(o.X + WAt(y), o.Y + y), U(WikiEdge));
                        y += 6;
                        break;
                    case 'n':
                        y = Flow(dl, o, 22, y, WAt, line, text, Shade, true, ref go) + line * 0.5f;
                        break;
                    case 'b':
                        dl.AddRectFilled(Px(o.X + 7, o.Y + y + line / 2 - 2), Px(o.X + 11, o.Y + y + line / 2 + 2), U(Ink));
                        y = Flow(dl, o, 20, y, WAt, line, text, Ink, true, ref go);
                        bool more = bi + 1 < page.Blocks.Count && page.Blocks[bi + 1].Kind == 'b';
                        y += more ? 3 : line * 0.6f;
                        break;
                    case 't':
                        int end = bi;
                        while (end + 1 < page.Blocks.Count && page.Blocks[end + 1].Kind == 't') end++;
                        var rows = page.Blocks.Skip(bi).Take(end - bi + 1).Select(r => Wiki.Cells(r.Text)).ToList();
                        if (WAt(y) < line * 18) y = MathF.Max(y, ibBottom + 6);   // too narrow beside the infobox: go under it
                        y = Table(dl, o, y, WAt(y), line, rows, ref go) + line * 0.7f;
                        bi = end;
                        break;
                    default:
                        y = Flow(dl, o, 0, y, WAt, line, text, Ink, true, ref go) + line * 0.6f;
                        break;
                }
            }

            if (isMain) y = MainExtras(dl, o, MathF.Max(y, ibBottom), W, line, page, ref go);

            if (page.See.Count > 0)
            {
                y = MathF.Max(y, ibBottom) + 8;
                BoldText(dl, Px(o.X, o.Y + y), Ink, "See also");
                y += line + 3;
                dl.AddLine(Px(o.X, o.Y + y), Px(o.X + W, o.Y + y), U(WikiEdge));
                y += 6;
                foreach (var s in page.See)
                {
                    dl.AddRectFilled(Px(o.X + 7, o.Y + y + line / 2 - 2), Px(o.X + 11, o.Y + y + line / 2 + 2), U(Ink));
                    y = Flow(dl, o, 20, y, _ => W, line, $"[[{s}]]", Ink, true, ref go) + 3;
                }
            }

            // The navbox of the page's group and the category bar, full width under everything.
            y = MathF.Max(y, ibBottom) + line;
            if (!isMain && page.Group.Length > 0)
            {
                string links = string.Join("  ·  ", Wiki.InGroup(page.Group).Select(x => x.Id == page.Id ? x.Title : $"[[{x.Id}]]"));
                y = Boxed(dl, o, y, W, line, page.Group, links, ref go) + 8;
            }
            if (page.Cats.Count > 0)
                y = Boxed(dl, o, y, W, line, null, "[[categories|Categories]]:  " + string.Join("  |  ", page.Cats.Select(c => $"[[cat:{c}|{c}]]")), ref go) + 8;

            ImGui.Dummy(new Vector2(W, y + line));
            ImGui.EndChild();
            ImGui.PopStyleVar(2);
            if (go != null) OpenHelp(go);
        }

        // The infobox at (x, y): the title in a tan bar, the picture with its caption, then label and value rows.
        // Returns its bottom.
        float Infobox(ImDrawListPtr dl, Vector2 o, float x, float y, float w, float line, WikiPage page, ref string? go)
        {
            var a = o + new Vector2(x, y);
            float cy = y, pad = 6;
            // Three layers: 0 the box background (drawn last, once its height is known), 1 bars and cells, 2 text.
            dl.ChannelsSplit(3);
            dl.ChannelsSetCurrent(2);
            var tsz = BoldW(page.Title);
            BoldText(dl, Px(a.X + (w - tsz) / 2, o.Y + cy + 4), Ink, page.Title);
            dl.ChannelsSetCurrent(1);
            dl.AddRectFilled(Px(a.X, o.Y + cy), Px(a.X + w, o.Y + cy + line + 8), U(WikiHead));
            cy += line + 8;
            dl.ChannelsSetCurrent(2);
            if (page.Image.Length > 0)
            {
                float pw = page.Image.StartsWith("sprite:") ? w * 0.55f : w - pad * 2;
                float ph = pw / Wiki.Aspect(page.Image);
                var pa = Px(a.X + (w - pw) / 2, o.Y + cy + pad);
                DrawWikiPic(dl, page.Image, pa, new Vector2(pw, ph));
                if (ImGui.IsMouseHoveringRect(pa, pa + new Vector2(pw, ph), true))
                {
                    ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
                    if (ImGui.IsMouseReleased(ImGuiMouseButton.Left)) helpZoom = page.Image;
                }
                cy += ph + pad * 2;
                if (page.Caption.Length > 0)
                    cy = Flow(dl, o, x + pad, cy - 2, _ => x + w - pad, line, page.Caption, Shade, true, ref go) + 4;
            }
            if (page.Info.Count > 0)
            {
                dl.ChannelsSetCurrent(1);
                dl.AddRectFilled(Px(a.X, o.Y + cy), Px(a.X + w, o.Y + cy + line + 6), U(WikiHead));
                dl.ChannelsSetCurrent(2);
                float iw = BoldW("Information");
                BoldText(dl, Px(a.X + (w - iw) / 2, o.Y + cy + 3), Ink, "Information");
                cy += line + 6;
                float labW = w * 0.42f;
                foreach (var (label, value) in page.Info)
                {
                    float top = cy;
                    float endL = Flow(dl, o, x + pad, top + 3, _ => x + labW - pad, line, label, Ink, true, ref go);
                    float endV = Flow(dl, o, x + labW + pad, top + 3, _ => x + w - pad, line, value, Ink, true, ref go);
                    cy = MathF.Max(endL, endV) + 3;
                    dl.ChannelsSetCurrent(1);
                    dl.AddRectFilled(Px(a.X, o.Y + top), Px(a.X + labW, o.Y + cy), U(WikiHead2));
                    dl.AddLine(Px(a.X, o.Y + top), Px(a.X + w, o.Y + top), U(WikiEdge));
                    dl.AddLine(Px(a.X + labW, o.Y + top), Px(a.X + labW, o.Y + cy), U(WikiEdge));
                    dl.ChannelsSetCurrent(2);
                }
            }
            dl.ChannelsSetCurrent(0);
            dl.AddRectFilled(Px(a.X, o.Y + y + line + 8), Px(a.X + w, o.Y + cy), U(WikiBox));
            dl.ChannelsMerge();
            dl.AddRect(Px(a.X, o.Y + y), Px(a.X + w, o.Y + cy), U(WikiEdge));
            return cy;
        }

        // A wiki picture: a building sprite drawn pixel by pixel on grass, or a screenshot from resources/wiki-images.
        void DrawWikiPic(ImDrawListPtr dl, string img, Vector2 at, Vector2 size)
        {
            if (img.StartsWith("sprite:"))
            {
                var px = Wiki.SpritePixels(img[7..]);
                if (px == null) return;
                int sw = px.GetLength(0), sh = px.GetLength(1);
                float cell = MathF.Floor(MathF.Min(size.X / sw, size.Y / sh));
                var s = Px(at.X + (size.X - cell * sw) / 2, at.Y + (size.Y - cell * sh) / 2);
                dl.AddRectFilled(s, s + new Vector2(cell * sw, cell * sh), U(Wiki.SpriteGrass));
                for (int yy = 0; yy < sh; yy++)
                    for (int xx = 0; xx < sw; xx++)
                        if (px[xx, yy] >= 0) dl.AddRectFilled(s + new Vector2(xx * cell, yy * cell), s + new Vector2((xx + 1) * cell, (yy + 1) * cell), U(px[xx, yy]));
                dl.AddRect(s, s + new Vector2(cell * sw, cell * sh), U(WikiEdge));
                return;
            }
            string name = img[5..];
            if (!helpTex.TryGetValue(name, out var tex))
            {
                string path = Wiki.ShotPath(name);
                tex = File.Exists(path) ? Raylib.LoadTexture(path) : default;
                if (tex.Id != 0) Raylib.SetTextureFilter(tex, TextureFilter.Bilinear);
                helpTex[name] = tex;
            }
            if (tex.Id == 0) return;
            dl.AddImage((IntPtr)tex.Id, at, at + size);
            dl.AddRect(at, at + size, U(WikiEdge));
        }

        // The Contents box: "Contents" and the numbered headings; a click scrolls to that heading.
        float TocBox(ImDrawListPtr dl, Vector2 o, float y, List<string> heads, float line)
        {
            float w = heads.Max(h => ImGui.CalcTextSize(Wiki.Plain(h)).X) + 54;
            w = MathF.Max(w, BoldW("Contents") + 40);
            float h = (heads.Count + 1) * (line + 2) + 12;
            var a = Px(o.X, o.Y + y);
            dl.AddRectFilled(a, a + new Vector2(w, h), U(WikiBox));
            dl.AddRect(a, a + new Vector2(w, h), U(WikiEdge));
            BoldText(dl, Px(a.X + (w - BoldW("Contents")) / 2, a.Y + 5), Ink, "Contents");
            for (int i = 0; i < heads.Count; i++)
            {
                string t = Wiki.Plain(heads[i]);
                var ra = Px(a.X + 10, a.Y + 6 + (i + 1) * (line + 2));
                string num = (i + 1) + "  ";
                dl.AddText(ra, U(Shade), num);
                var ta = ra + new Vector2(ImGui.CalcTextSize(num).X, 0);
                float tw = ImGui.CalcTextSize(t).X;
                bool hot = ImGui.IsMouseHoveringRect(ta, ta + new Vector2(tw, line), true);
                dl.AddText(ta, U(hot ? WikiHot : WikiLink), t);
                if (hot)
                {
                    dl.AddLine(ta + new Vector2(0, line - 1), ta + new Vector2(tw, line - 1), U(WikiHot));
                    ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
                    if (ImGui.IsMouseReleased(ImGuiMouseButton.Left) && i < helpHeads.Count) helpScrollTo = helpHeads[i];
                }
            }
            return y + h;
        }

        // A table: the first row is the header (tan), the rest alternate parchment shades; columns share the width by
        // how much text they hold. Returns its bottom.
        float Table(ImDrawListPtr dl, Vector2 o, float y, float avail, float line, List<string[]> rows, ref string? go)
        {
            int cols = rows.Max(r => r.Length);
            float pad = 7;
            var nat = new float[cols];
            foreach (var r in rows)
                for (int c = 0; c < r.Length; c++)
                    nat[c] = MathF.Max(nat[c], ImGui.CalcTextSize(Wiki.Plain(r[c])).X + pad * 2 + 2);
            float total = nat.Sum();
            var colW = new float[cols];
            if (total <= avail) Array.Copy(nat, colW, cols);
            else
            {
                // Each column gets at most its fair share; what is left goes to the wider ones by need.
                float fair = avail / cols, used = 0, need = 0;
                for (int c = 0; c < cols; c++) { colW[c] = MathF.Min(nat[c], fair); used += colW[c]; need += nat[c] - colW[c]; }
                for (int c = 0; c < cols; c++) colW[c] += need > 0 ? (avail - used) * (nat[c] - colW[c]) / need : 0;
            }
            float tw = colW.Sum(), cy = y;
            string? none = null;
            for (int ri = 0; ri < rows.Count; ri++)
            {
                var r = rows[ri];
                // Measure the row, then fill it, then write it.
                float rowH = line + 6;
                float cx = 0;
                for (int c = 0; c < r.Length; c++)
                {
                    float x0 = cx + pad;
                    float right = cx + colW[c] - pad;
                    rowH = MathF.Max(rowH, Flow(dl, o, x0, cy + 3, _ => right, line, r[c], Ink, false, ref none) - cy + 3);
                    cx += colW[c];
                }
                int fill = ri == 0 ? WikiHead : ri % 2 == 1 ? WikiZebra : Paper;
                dl.AddRectFilled(Px(o.X, o.Y + cy), Px(o.X + tw, o.Y + cy + rowH), U(fill));
                cx = 0;
                for (int c = 0; c < cols; c++)
                {
                    if (c < r.Length)
                    {
                        float right = cx + colW[c] - pad;
                        if (ri == 0) BoldText(dl, Px(o.X + cx + pad, o.Y + cy + 3), Ink, Wiki.Plain(r[c]));
                        else Flow(dl, o, cx + pad, cy + 3, _ => right, line, r[c], Ink, true, ref go);
                    }
                    dl.AddLine(Px(o.X + cx, o.Y + cy), Px(o.X + cx, o.Y + cy + rowH), U(WikiEdge));
                    cx += colW[c];
                }
                dl.AddLine(Px(o.X, o.Y + cy), Px(o.X + tw, o.Y + cy), U(WikiEdge));
                cy += rowH;
            }
            dl.AddRect(Px(o.X, o.Y + y), Px(o.X + tw, o.Y + cy), U(WikiEdge));
            return cy;
        }

        // A full-width box with an optional tan title bar (the navbox) and flowing linked text. Returns its bottom.
        float Boxed(ImDrawListPtr dl, Vector2 o, float y, float w, float line, string? title, string text, ref string? go)
        {
            float top = y, pad = 8;
            dl.ChannelsSplit(2);
            dl.ChannelsSetCurrent(1);
            if (title != null)
            {
                BoldText(dl, Px(o.X + (w - BoldW(title)) / 2, o.Y + y + 4), Ink, title);
                y += line + 8;
            }
            float end = Flow(dl, o, pad, y + pad - 2, _ => w - pad, line, text, Ink, true, ref go) + pad - 4;
            dl.ChannelsSetCurrent(0);
            dl.AddRectFilled(Px(o.X, o.Y + top), Px(o.X + w, o.Y + end), U(WikiBox));
            if (title != null) dl.AddRectFilled(Px(o.X, o.Y + top), Px(o.X + w, o.Y + top + line + 8), U(WikiHead));
            dl.AddRect(Px(o.X, o.Y + top), Px(o.X + w, o.Y + end), U(WikiEdge));
            dl.ChannelsMerge();
            return end;
        }

        // The main page's portals (a tile per group with its picture and pages) and its "Did you know..." list.
        float MainExtras(ImDrawListPtr dl, Vector2 o, float y, float W, float line, WikiPage page, ref string? go)
        {
            y += 8;
            BoldText(dl, Px(o.X, o.Y + y), Ink, "Explore");
            y += line + 3;
            dl.AddLine(Px(o.X, o.Y + y), Px(o.X + W, o.Y + y), U(WikiEdge));
            y += 8;
            int per = W > line * 34 ? 2 : 1;
            float tileW = (W - (per - 1) * 10) / per, thumb = line * 4;
            float rowTop = y, rowBot = y;
            int i = 0;
            foreach (var (g, img) in page.Portals)
            {
                var gp = Wiki.InGroup(g).ToList();
                if (gp.Count == 0) continue;
                int col = i % per;
                if (col == 0 && i > 0) { rowTop = rowBot + 10; }
                float x = col * (tileW + 10);
                var a = Px(o.X + x, o.Y + rowTop);
                dl.ChannelsSplit(2);
                dl.ChannelsSetCurrent(1);
                float th = thumb / Wiki.Aspect(img);
                if (img.Length > 0) DrawWikiPic(dl, img, a + new Vector2(8, 8), new Vector2(thumb, th));
                float tx = x + thumb + 18;
                float ty = Flow(dl, o, tx, rowTop + 6, _ => x + tileW - 8, line, $"[[{gp[0].Id}|{g}]]", Ink, true, ref go);
                float tEnd = Flow(dl, o, tx, ty, _ => x + tileW - 8, line, string.Join("  ·  ", gp.Select(p => $"[[{p.Id}]]")), Ink, true, ref go);
                float bottom = MathF.Max(tEnd + 6, rowTop + th + 16);
                dl.ChannelsSetCurrent(0);
                dl.AddRectFilled(a, Px(o.X + x + tileW, o.Y + bottom), U(WikiBox));
                dl.AddRect(a, Px(o.X + x + tileW, o.Y + bottom), U(WikiEdge));
                dl.ChannelsMerge();
                rowBot = col == 0 ? bottom : MathF.Max(rowBot, bottom);
                i++;
            }
            y = rowBot + 14;
            if (page.Facts.Count > 0)
            {
                BoldText(dl, Px(o.X, o.Y + y), Ink, "Did you know...");
                y += line + 3;
                dl.AddLine(Px(o.X, o.Y + y), Px(o.X + W, o.Y + y), U(WikiEdge));
                y += 6;
                foreach (var f in page.Facts)
                {
                    dl.AddRectFilled(Px(o.X + 7, o.Y + y + line / 2 - 2), Px(o.X + 11, o.Y + y + line / 2 + 2), U(Ink));
                    y = Flow(dl, o, 20, y, _ => W, line, f, Ink, true, ref go) + 3;
                }
            }
            return y + 6;
        }

        // Draws text word by word from (x0, y) in the page's own coordinates, wrapping at right(y) (the right edge
        // for the line starting at y); links are brown and underlined when hovered and set go when clicked. With
        // draw false it only measures. Returns the y under the last line.
        static float Flow(ImDrawListPtr dl, Vector2 o, float x0, float y, Func<float, float> right, float line, string text, int ink, bool draw, ref string? go)
        {
            float x = x0, space = ImGui.CalcTextSize(" ").X, lineH = line + 3;
            bool gap = false;   // a space came before the next word (inside a run or at the end of the last one)
            foreach (var (runText, link) in Wiki.Runs(text))
            {
                var words = runText.Split(' ');
                for (int i = 0; i < words.Length; i++)
                {
                    string word = words[i];
                    if (i > 0) gap = true;
                    if (word.Length == 0) continue;
                    float ww = ImGui.CalcTextSize(word).X;
                    bool spaced = x > x0 && gap;
                    gap = false;
                    if (spaced) x += space;
                    if (x > x0 && x + ww > right(y)) { x = x0; y += lineH; }
                    if (draw)
                    {
                        var wa = Px(o.X + x, o.Y + y);
                        if (link == null) dl.AddText(wa, U(ink), word);
                        else
                        {
                            bool hot = ImGui.IsMouseHoveringRect(wa, wa + new Vector2(ww, line), true);
                            dl.AddText(wa, U(hot ? WikiHot : WikiLink), word);
                            if (hot)
                            {
                                dl.AddLine(wa + new Vector2(0, line - 1), wa + new Vector2(ww, line - 1), U(WikiHot));
                                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
                                if (ImGui.IsMouseReleased(ImGuiMouseButton.Left)) go = link;
                            }
                        }
                    }
                    x += ww;
                }
            }
            return y + lineH;
        }
    }
}
