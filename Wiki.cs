global using WikiPage = BirbEngine.WikiPage;
using System.Text;

namespace Dotburg;

// The Dotburg wiki: pages read from resources/wiki.txt (format at its top) by Birb Engine's Wiki. The same pages feed the
// in-app Help window (HelpUi.cs) and Dotburg Wiki.html (WriteHtml), so the two never disagree. This file holds only
// what is Dotburg's own: the name, the colors, buildings drawn from their sprites, and picture sizes for Help.
public static class Wiki
{
    static readonly BirbEngine.Wiki book = new(new BirbEngine.WikiOptions
    {
        App = "Dotburg",
        LogoFile = "dotburg.png",
        Footer = "made from resources/wiki.txt, the same pages as Help > Dotburg Help in the game.",
        Theme = Theme,
        ExtraCss = FontFace() + Layout,
        CustomPicture = SpriteSvg,
    });

    public static List<WikiPage> Pages => book.Pages;
    public static WikiPage? Find(string id) => book.Find(id);
    public static List<string> Groups => book.Groups;
    public static IEnumerable<WikiPage> InGroup(string g) => book.InGroup(g);
    public static string[] Cells(string row) => BirbEngine.Wiki.Cells(row);
    public static List<(string Text, string? Link)> Runs(string text) => book.Runs(text);
    public static string Plain(string text) => book.Plain(text);
    public static List<string> Headings(WikiPage p) => BirbEngine.Wiki.Headings(p);

    // Writes the whole wiki as one web page and returns the problems found (broken links, missing pictures).
    public static List<string> WriteHtml(string path, string version) => book.WriteHtml(path, version);

    // ---------- pictures ----------

    // The file behind a "shot:name" picture.
    public static string ShotPath(string name) => Path.Combine(AppContext.BaseDirectory, "resources", "wiki-images", name + ".png");

    // A building's sprite as colours (-1 where the grass shows through), in the meadow town's colours.
    public static int[,]? SpritePixels(string name)
    {
        if (!Content.Sprites.TryGetValue(name, out var rows)) return null;
        var s = Content.Schemes[0];
        var px = new int[rows[0].Length, rows.Length];
        for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++)
            {
                char ch = rows[y][x];
                px[x, y] = ch == '.' ? -1 : ch == 'R' ? s.Roofs[0][0] : ch == 'r' ? s.Roofs[0][1] : ch == 'W' ? s.Wall :
                    Content.Pal.TryGetValue(ch, out int c) ? c : -1;
            }
        return px;
    }

    public const int SpriteGrass = 0x7fae5a;   // the meadow grass behind a sprite

    // A "sprite:name" picture for the web page: the building as a small SVG, one square per pixel, on grass.
    static string? SpriteSvg(string img, string cls)
    {
        if (!img.StartsWith("sprite:")) return null;
        var px = SpritePixels(img[7..]);
        if (px == null) return null;
        var sb = new StringBuilder($"<svg class=\"{cls} sprite\" viewBox=\"0 0 {px.GetLength(0)} {px.GetLength(1)}\" shape-rendering=\"crispEdges\" role=\"img\"><rect width=\"100%\" height=\"100%\" fill=\"#{SpriteGrass:x6}\"/>");
        for (int y = 0; y < px.GetLength(1); y++)
            for (int x = 0; x < px.GetLength(0); x++)
                if (px[x, y] >= 0) sb.Append($"<rect x=\"{x}\" y=\"{y}\" width=\"1\" height=\"1\" fill=\"#{px[x, y]:x6}\"/>");
        return sb.Append("</svg>").ToString();
    }

    // The width over height of a picture.
    public static float Aspect(string img)
    {
        if (img.StartsWith("sprite:")) return 7f / 6f;
        var (w, h) = PngSize(img);
        return h > 0 ? (float)w / h : 1.2f;
    }

    // A screenshot's size in pixels, read from its PNG header; (0, 0) if it cannot be read.
    public static (int W, int H) PngSize(string img)
    {
        try
        {
            using var f = File.OpenRead(ShotPath(img[5..]));
            var h = new byte[24];
            if (f.Read(h, 0, 24) < 24) return (0, 0);
            return (h[16] << 24 | h[17] << 16 | h[18] << 8 | h[19], h[20] << 24 | h[21] << 16 | h[22] << 8 | h[23]);
        }
        catch { return (0, 0); }
    }

    // ---------- the look ----------

    // The game's pixel font for headings, put inside the page so it needs no internet. Without the file they use Tahoma.
    static string FontFace()
    {
        string file = Path.Combine(AppContext.BaseDirectory, "resources", "fonts", "PixelifySans.ttf");
        if (!File.Exists(file)) return "";
        return $"@font-face {{ font-family:\"Pixelify Sans\"; font-weight:400 700; src:url(data:font/ttf;base64,{Convert.ToBase64String(File.ReadAllBytes(file))}); }}\n";
    }

    // The colors are the app's own screen: the meadow behind Windows XP windows, by day and by night. Follows the
    // system's light or dark setting; the switch in the header overrides it. --bar and the names after it are used only
    // by the layout below: title bars, the taskbar, the Start button, the task pane, and the yellow balloon.
    const string Light = """
--bg:#74a583; --page:#ffffff; --side:#f3f6fd; --ink:#1b1d28; --muted:#555c70; --link:#0a46c4; --link2:#062d85;
  --edge:#aebfe6; --head:#ece9d8; --head2:#f4f2e8; --zebra:#f5f8ff; --topbar:#1f55cf; --topink:#ffffff; --brass:#0c3aa8; --shadow:rgba(10,40,30,.35);
  --bar:#0a52dc; --bar2:#2670dc; --barink:#ffffff; --taskbar2:#3f7de8; --start:#2f7d32; --start2:#4c9f4b; --frame:#0a46c8;
  --pane:#6a80da; --pane2:#86a9ea; --pbox:#dbe4fa; --phead:#c6d5f8; --phead2:#ffffff; --plink:#1c50b4; --on:#2b62bd; --onink:#ffffff;
  --balloon:#ffffe1; --balloonedge:#4a4a3a;
""";
    const string Dark = """
--bg:#1c3530; --page:#151a2b; --side:#1b2238; --ink:#e3e8f6; --muted:#a3adc8; --link:#8fb8ff; --link2:#bcd4ff;
  --edge:#36436a; --head:#28324f; --head2:#202942; --zebra:#1a2136; --topbar:#12296b; --topink:#ffffff; --brass:#0b1a48; --shadow:rgba(0,0,0,.5);
  --bar:#173a96; --bar2:#2a57bd; --barink:#ffffff; --taskbar2:#1d3f94; --start:#23602a; --start2:#357a3a; --frame:#2348a4;
  --pane:#222c58; --pane2:#2b3a70; --pbox:#1a2140; --phead:#2a3768; --phead2:#354580; --plink:#b4cbff; --on:#2b62bd; --onink:#ffffff;
  --balloon:#33321f; --balloonedge:#8c8960;
""";
    const string Theme = ":root {" + Light + "}\n:root[data-theme=\"dark\"] {" + Dark + "}\n"
        + "@media (prefers-color-scheme: dark) { :root:not([data-theme=\"light\"]) {" + Dark + "} }\n";

    // The layout, on top of Birb Engine's: grass with tufts and flowers behind the page, a taskbar with a Start button
    // for the header, the task pane for navigation, and pages, infoboxes and main page tiles as windows with title bars.
    const string Layout = """
body { font-family:Tahoma, "Segoe UI", Verdana, sans-serif; background-image:url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 16 16' shape-rendering='crispEdges'%3E%3Cpath d='M7 9h1v1h-1z' fill='%23235c2f' fill-opacity='.22'/%3E%3Cpath d='M3 12h1v1h-1z' fill='%23235c2f' fill-opacity='.22'/%3E%3Cpath d='M15 4h1v1h-1z' fill='%23235c2f' fill-opacity='.22'/%3E%3Cpath d='M2 2h1v1h-1z' fill='%23235c2f' fill-opacity='.22'/%3E%3Cpath d='M0 12h1v1h-1z' fill='%23235c2f' fill-opacity='.22'/%3E%3Cpath d='M9 1h1v1h-1z' fill='%23235c2f' fill-opacity='.22'/%3E%3Cpath d='M7 11h1v1h-1z' fill='%23235c2f' fill-opacity='.22'/%3E%3Cpath d='M8 5h1v1h-1z' fill='%23235c2f' fill-opacity='.22'/%3E%3Cpath d='M3 8h1v1h-1z' fill='%23235c2f' fill-opacity='.22'/%3E%3Cpath d='M6 0h1v1h-1z' fill='%23235c2f' fill-opacity='.22'/%3E%3Cpath d='M8 8h1v1h-1z' fill='%23235c2f' fill-opacity='.22'/%3E%3Cpath d='M6 5h1v1h-1z' fill='%23235c2f' fill-opacity='.22'/%3E%3Cpath d='M9 9h1v1h-1z' fill='%23235c2f' fill-opacity='.22'/%3E%3Cpath d='M11 2h1v1h-1z' fill='%23235c2f' fill-opacity='.22'/%3E%3Cpath d='M10 12h1v1h-1z' fill='%23235c2f' fill-opacity='.22'/%3E%3Cpath d='M7 5h1v1h-1z' fill='%23235c2f' fill-opacity='.22'/%3E%3Cpath d='M7 15h1v1h-1z' fill='%23235c2f' fill-opacity='.22'/%3E%3Cpath d='M8 2h1v1h-1z' fill='%23235c2f' fill-opacity='.22'/%3E%3Cpath d='M9 0h1v1h-1z' fill='%23235c2f' fill-opacity='.22'/%3E%3Cpath d='M9 9h1v1h-1z' fill='%23235c2f' fill-opacity='.22'/%3E%3Cpath d='M6 13h1v1h-1z' fill='%23235c2f' fill-opacity='.22'/%3E%3Cpath d='M13 9h1v1h-1z' fill='%23235c2f' fill-opacity='.22'/%3E%3Cpath d='M13 14h1v1h-1z' fill='%23235c2f' fill-opacity='.22'/%3E%3Cpath d='M5 7h1v1h-1z' fill='%23235c2f' fill-opacity='.22'/%3E%3Cpath d='M9 8h1v1h-1z' fill='%23235c2f' fill-opacity='.22'/%3E%3Cpath d='M1 2h1v1h-1z' fill='%23235c2f' fill-opacity='.22'/%3E%3Cpath d='M3 2h1v1h-1z' fill='%23f3b6cb' fill-opacity='.8'/%3E%3Cpath d='M12 6h1v1h-1z' fill='%23f3b6cb' fill-opacity='.8'/%3E%3Cpath d='M7 13h1v1h-1z' fill='%23f3b6cb' fill-opacity='.8'/%3E%3C/svg%3E"); background-size:176px 176px; }
.brand, .bh, h1.title, h2, .infobox caption, .infobox .ib-sec, .toc-h, .navbox summary, .ptitle { font-family:"Pixelify Sans", Tahoma, sans-serif; font-weight:500; }
.top { padding:0 16px 0 0; min-height:52px; border-bottom:2px solid var(--brass); background-image:linear-gradient(var(--taskbar2), var(--topbar) 18%, var(--topbar) 82%, var(--brass)); }
.brand { align-self:stretch; padding:6px 30px 6px 16px; font-size:25px; letter-spacing:0; background:var(--start); background-image:linear-gradient(var(--start2), var(--start) 30%); border-radius:0 14px 14px 0; box-shadow:2px 0 5px rgba(0,0,0,.35); }
.brand img { border-radius:0; width:36px; height:36px; image-rendering:pixelated; }
#q { border-radius:3px; } #theme { border-color:var(--barink); border-radius:3px; }
.top :focus-visible { outline:2px solid #ffe27a; outline-offset:1px; }
.layout { max-width:1300px; gap:18px; padding-top:18px; }
.side { width:226px; top:70px; max-height:calc(100vh - 88px); padding:12px; background:var(--pane); background-image:linear-gradient(var(--pane2), var(--pane)); border-radius:4px; box-shadow:0 2px 6px var(--shadow); }
.side .box { background:var(--pbox); border:0; border-radius:7px 7px 0 0; margin-bottom:10px; padding:0; }
.side .bh { background:var(--phead); background-image:linear-gradient(90deg, var(--phead2), var(--phead)); color:var(--plink); font-size:17px; border:0; border-radius:7px 7px 0 0; padding:4px 12px; }
.side details.grp > summary.bh::before { color:var(--plink); }
.side .box a { color:var(--plink); font-size:13px; padding:4px 12px; } .side .box a.on { background:var(--on); color:var(--onink); font-weight:bold; }
main { border:3px solid var(--frame); border-radius:9px 9px 3px 3px; padding:0 26px 20px; box-shadow:0 3px 10px var(--shadow); overflow:clip; }
h1.title { margin:0 -26px 14px; padding:5px 16px 6px; font-size:28px; color:var(--barink); border:0; background:var(--bar); background-image:linear-gradient(var(--bar2), var(--bar) 25%, var(--bar) 85%, var(--frame)); }
article, article h2 { scroll-margin-top:130px; } article h2 { display:flow-root; }
h2 { font-size:25px; color:var(--link); border-bottom:1px solid var(--edge); margin-top:26px; }
.hatnote { background:var(--balloon); color:var(--ink); border:1px solid var(--balloonedge); border-radius:4px; padding:6px 12px; }
.infobox { width:300px; background:var(--page); border:3px solid var(--frame); border-radius:8px 8px 2px 2px; border-collapse:separate; border-spacing:0; }
.infobox caption, .ptitle { background:var(--bar); background-image:linear-gradient(var(--bar2), var(--bar) 25%); color:var(--barink); }
.infobox caption { border:0; border-radius:8px 8px 0 0; font-size:20px; text-align:left; padding:5px 12px; margin-bottom:-3px; }
.infobox th, .infobox td { border:0; border-bottom:1px solid var(--edge); padding:6px 9px; } .infobox .ib-sec { font-size:17px; text-align:left; } .ib-img { padding:0 !important; }
img.ibpic, img.ppic, #lb .lb-pic img, .sprite { image-rendering:pixelated; }
.ibpic { border:0; } svg.ibpic { width:60%; height:auto; margin:12px auto; } .ib-cap { padding:6px 9px; }
.toc { background:var(--side); border-radius:4px; padding:8px 20px 8px 12px; } .toc-h { text-align:left; font-size:17px; color:var(--link); }
.wikitable th { background:var(--head); border-bottom:3px solid var(--edge); }
.navbox, .catlinks { border-radius:4px; } .navbox { overflow:hidden; } .navbox summary { font-size:18px; padding:4px; }
.grid { grid-template-columns:repeat(auto-fill, minmax(270px, 1fr)); gap:14px; }
.portal { display:grid; grid-template-columns:96px 1fr; align-content:start; gap:10px; padding:0 10px 10px; background:var(--page); border:3px solid var(--frame); border-radius:8px 8px 2px 2px; overflow:hidden; }
.portal > div { display:contents; } .ptitle { order:-1; grid-column:1 / -1; margin:0 -10px; padding:3px 10px 4px; font-size:19px; } .ptitle:hover { color:var(--barink); }
.pimg, .ppic { width:96px; } .ppic { height:auto; object-fit:fill; border-radius:0; } svg.ppic { display:block; border:0; }
.dyk { background:var(--balloon); border:1px solid var(--balloonedge); border-radius:9px; box-shadow:2px 3px 5px var(--shadow); padding:8px 16px 12px; } .dyk h2 { border:0; margin-bottom:4px; }
#lb { background:rgba(8,20,48,.93); } .lb-cap { color:#e9effc; } .lb-cap a { color:#9cc0ff; } .lb-hint { color:#aab6d2; }
@media (max-width:820px) {
  .top { gap:10px; padding:0 0 8px; } .brand { flex:1; font-size:22px; } .brand img { width:30px; height:30px; } #theme { margin-right:12px; } .search { margin:0 12px; }
  .layout { padding:12px 10px 20px; } .side { width:100%; } main { width:100%; padding:0 14px 16px; } h1.title { margin:0 -14px 12px; font-size:25px; }
  .infobox { width:100%; } .dyk { width:100%; }
}

""";
}
