using System.Numerics;
using ImGuiNET;
using Raylib_cs;

namespace Dotburg;

// Updates (0.94): a quiet check on GitHub Releases a few seconds after start (Birb Engine's Updater), then an XP-style
// box offering Update / Later / Skip this version. Update downloads the new copy, swaps the files, saves the town and
// restarts. Only a copy made from a release zip ever installs; screenshot runs and bin\ builds never check.
public partial class Program
{
    const string Repo = "dontdoubtdusty/dotburg-app";
    static string NumberOnly => Version[(Version.LastIndexOf(' ') + 1)..];   // "Dotburg 0.94.0" -> "0.94.0"

    partial class App
    {
        readonly BirbEngine.Updater updater = new("Dotburg", Repo, NumberOnly);
        bool updateBox;          // the box is up (an update was found, or one is installing)
        bool updateDismissed;    // Later or Skip was clicked: no box again this run
        string updatedNote = ""; // "Dotburg is now 0.94.0" after a restart from an update, until OK

        static string SkipPath => Path.Combine(Storage.Dir, "skip-update");

        // Called once at start: a check five seconds in, and the leftovers of the last update cleared away.
        // --update-box shows the box with made-up notes (screenshot tests).
        void StartUpdates(string[] args, bool testing)
        {
            if (args.Contains("--updated")) updatedNote = $"Dotburg is now version {NumberOnly}. Your town carried on.";
            if (args.Contains("--update-box"))
            {
                updater.Latest = "9.9.9";
                updater.Notes = "Example notes: what changed in this version, one or two lines.";
                updater.State = BirbEngine.Updater.Status.Available;
                return;
            }
            if (testing || BirbEngine.Updater.IsDevBuild) return;
            BirbEngine.Updater.CleanupSoon();
            updater.Check(5000);
        }

        // True when the main loop should end because an update has been installed.
        bool UpdateWantsRestart => updater.State == BirbEngine.Updater.Status.Restart;

        // The box, drawn last so it sits over everything (like the restart box).
        void UpdateDialog()
        {
            // Test only: DOTBURG_TEST_INSTALL installs an update as soon as one is found (with BIRB_ENGINE_UPDATE_FEED and DOTBURG_DIR).
            if (updater.Available && Environment.GetEnvironmentVariable("DOTBURG_TEST_INSTALL") != null) updater.Install();
            string skipped = File.Exists(SkipPath) ? File.ReadAllText(SkipPath).Trim() : "";
            if (!updateDismissed && updater.Available && updater.Latest != skipped) updateBox = true;
            bool working = updater.State is BirbEngine.Updater.Status.Downloading or BirbEngine.Updater.Status.Installing or BirbEngine.Updater.Status.Restart;
            if (!updateBox && updatedNote == "") return;
            if (askRestart) return;   // one box at a time; the restart box wins
            modal = true;

            var lines = new List<string>();
            float wrapW = ImGui.CalcTextSize("conversation will be gone, and a new hamlet founded.").X;
            string[] buttons;
            if (updatedNote != "") { lines.AddRange(Wrap(updatedNote, wrapW)); buttons = new[] { "OK" }; }
            else if (working) { lines.Add(updater.StatusText); buttons = Array.Empty<string>(); }
            else if (updater.State == BirbEngine.Updater.Status.Failed) { lines.AddRange(Wrap(updater.Error, wrapW)); buttons = new[] { "Close" }; }
            else
            {
                lines.Add($"Dotburg {updater.Latest} is out (you have {NumberOnly}).");
                foreach (var n in updater.Notes.Replace("\r", "").Split('\n', StringSplitOptions.RemoveEmptyEntries).Take(6))
                    lines.AddRange(Wrap(n.TrimStart('-', '*', ' '), wrapW));
                lines.Add("Updating saves the town and restarts Dotburg.");
                buttons = new[] { "Update", "Later", "Skip this version" };
            }

            float sw = Raylib.GetScreenWidth(), sh = Raylib.GetScreenHeight();
            var fg = ImGui.GetForegroundDrawList();
            fg.AddRectFilled(Vector2.Zero, new Vector2(sw, sh), U(0x000000, 0.35f));
            float line = ImGui.GetTextLineHeight();
            float textW = lines.Max(t => ImGui.CalcTextSize(t).X);
            float bw = buttons.Length == 0 ? 0 : buttons.Max(t => ImGui.CalcTextSize(t).X) + 28, bh = line + 12;
            float rowW = buttons.Length * bw + Math.Max(0, buttons.Length - 1) * 12;
            float w = MathF.Max(textW + 40, rowW) + 2 * (Bd + Pad);
            float h = Bd + TitleH + Pad * 2 + lines.Count * (line + 2) + (buttons.Length > 0 ? Pad + bh + Pad : 0) + Bd;
            var a = Px((sw - w) / 2, (sh - h) / 2);

            // Catch the mouse everywhere so nothing under the box reacts.
            ImGui.SetNextWindowPos(Vector2.Zero);
            ImGui.SetNextWindowSize(new Vector2(sw, sh));
            ImGui.Begin("updateBlock", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoSavedSettings);
            ImGui.InvisibleButton("block", new Vector2(sw, sh));
            ImGui.End();

            XpWindowOn(fg, a, a + new Vector2(w, h), "Dotburg Update");
            float y = a.Y + Bd + TitleH + Pad;
            // A green round arrow, XP's "something new" colour.
            var ic = new Vector2(a.X + Bd + Pad + 12, y + 12);
            fg.AddCircleFilled(ic, 12, U(0x3c9a3c));
            fg.AddCircle(ic, 12, U(0x1f641f));
            fg.AddTriangleFilled(ic + new Vector2(-6, -2), ic + new Vector2(6, -2), ic + new Vector2(0, 6), U(Hi));
            fg.AddRectFilled(ic + new Vector2(-2.5f, -8), ic + new Vector2(2.5f, -1), U(Hi));
            float tx = a.X + Bd + Pad + 32;
            for (int i = 0; i < lines.Count; i++)
            {
                if (i == 0) BoldText(fg, Px(tx, y), Ink, lines[i]); else fg.AddText(Px(tx, y), U(Ink), lines[i]);
                y += line + 2;
            }
            y += Pad;

            float bx = a.X + (w - rowW) / 2;
            for (int i = 0; i < buttons.Length; i++)
            {
                if (!XpPush(fg, Px(bx + i * (bw + 12), y), new Vector2(bw, bh), buttons[i], i == 0)) continue;
                switch (buttons[i])
                {
                    case "OK": updatedNote = ""; break;
                    case "Update": updater.Install(); break;
                    case "Close": case "Later": updateBox = false; updateDismissed = true; break;
                    case "Skip this version":
                        try { Directory.CreateDirectory(Storage.Dir); File.WriteAllText(SkipPath, updater.Latest); } catch { }
                        updateBox = false; updateDismissed = true;
                        break;
                }
            }
            if (!working && BirbEngine.Input.IsKeyPressed(KeyboardKey.Escape))
            {
                if (updatedNote != "") updatedNote = ""; else { updateBox = false; updateDismissed = true; }
            }
        }

        // Splits text into lines no wider than width.
        static List<string> Wrap(string text, float width)
        {
            var result = new List<string>();
            string cur = "";
            foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                string next = cur == "" ? word : cur + " " + word;
                if (cur != "" && ImGui.CalcTextSize(next).X > width) { result.Add(cur); cur = word; }
                else cur = next;
            }
            if (cur != "") result.Add(cur);
            return result;
        }
    }
}
