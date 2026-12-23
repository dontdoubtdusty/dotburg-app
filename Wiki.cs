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
        ExtraCss = ExtraCss,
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

    // What differs from Birb Engine's built-in layout: no brass lines, a pixel-art logo and pictures, a slightly narrower
    // infobox, sprites at 60% width, smaller portal pictures, and a brown lightbox.
    const string ExtraCss = """
.top { border-bottom:none; }
.brand { letter-spacing:normal; } .brand img { border-radius:0; width:36px; height:36px; image-rendering:pixelated; }
.infobox { width:290px; } .infobox caption { border-bottom:none; }
img.ibpic, img.ppic, #lb .lb-pic img, .sprite { image-rendering:pixelated; }
svg.ibpic { width:60%; height:auto; margin:8px auto; border:none; }
.pimg { width:88px; } .ppic { width:88px; height:auto; object-fit:fill; border-radius:0; } svg.ppic { display:block; border:none; }
#lb { background:rgba(15,10,5,.88); } .lb-cap { color:#f4ead2; } .lb-cap a { color:#f2c57e; } .lb-hint { color:#b8a888; }

""";

    // The colors: parchment and brown, and a dark brown theme too.
    const string Theme = """
:root { --bg:#cdbf9e; --page:#f6f0e1; --side:#e9dfc6; --ink:#2b2117; --muted:#6f6047; --link:#7a4b12; --link2:#a8641a;
  --edge:#a8977a; --head:#d6c49d; --head2:#e8dcbf; --zebra:#efe6d0; --topbar:#4a3a28; --topink:#f4ead2; --shadow:rgba(60,40,10,.18); }
:root[data-theme="dark"] { --bg:#15110d; --page:#221c16; --side:#1b1611; --ink:#e9dfca; --muted:#a8987c; --link:#e2ad5c; --link2:#f2c57e;
  --edge:#4d4133; --head:#3a2f23; --head2:#2c241b; --zebra:#29221a; --topbar:#0f0c09; --topink:#efe3c8; --shadow:rgba(0,0,0,.4); }
@media (prefers-color-scheme: dark) { :root:not([data-theme="light"]) { --bg:#15110d; --page:#221c16; --side:#1b1611; --ink:#e9dfca; --muted:#a8987c; --link:#e2ad5c; --link2:#f2c57e;
  --edge:#4d4133; --head:#3a2f23; --head2:#2c241b; --zebra:#29221a; --topbar:#0f0c09; --topink:#efe3c8; --shadow:rgba(0,0,0,.4); } }
""";
}
