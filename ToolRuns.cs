using System.Numerics;
using Raylib_cs;
using BirbEngine;

namespace Dotburg;

// Tool runs in the shared kit format (../claude/kit/tools/README.md; Birb Engine Harness): `Dotburg.exe --run <mode>
// [--seed N]` builds a town from the seed, does one job, writes a report ending in a verdict line beside the exe
// (Reports\<mode>\last.txt) and exits 0 or 1. Every mode keeps its files in a sandbox folder beside its report
// (DOTBURG_DIR), so nothing reaches the player's town. Tool Runs.bat runs them.
//   smoke                 20 town days without a window, then checks the town and a save round trip
//   shots [--scenes a,b]  pictures of named scenes into --out, for the kit's shot-diff.js
//   bench [--scenes a,b]  frame times of a few towns, for the kit's bench-compare.js (the checkup's --bench N stays as it was)
//   chaos [--minutes N]   random keys and clicks through Birb Engine Input; each new error or broken rule is saved to found\
//   replay --in <find>    plays a chaos find back (REPRODUCED while the bug is there)
public partial class Program
{
    partial class App
    {
        const double SmokeDays = 20;
        const float ChaosMinutes = 5f;
        int toolFrame;    // frames drawn in this tool run (the first one sizes and shows the window)

        // Runs the mode named by --run.
        void RunTool(string[] args)
        {
            testing = true;
            signInOn = false;
            var modes = new Dictionary<string, Action<ToolRun>>
            {
                ["smoke"] = Smoke,
                ["shots"] = ShotsRun,
                ["bench"] = BenchRun,
                ["chaos"] = ChaosRun,
                ["replay"] = ReplayRun,
            };
            Harness.Run(args, "Dotburg", Version.Replace("Dotburg ", ""), modes);
        }

        // The save folder becomes a throwaway one beside the report. Storage reads DOTBURG_DIR the first time it is used.
        static void Sandbox(ToolRun run)
        {
            string dir = Path.Combine(run.OutFolder, "sandbox");
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            Environment.SetEnvironmentVariable("DOTBURG_DIR", dir);
        }

        // A fresh region from the run's seed, grown by this many units, at noon.
        void NewTown(ToolRun run, double units)
        {
            sim = new Sim(run.Seed);
            sim.FreshRegion();
            sim.Quiet = true;
            sim.Earn(units);
            sim.Grow();
            sim.Quiet = false;
            sim.FreshFood();
            sim.Tick(0);
            sim.Age = Math.Floor(sim.Age / Sim.DayMs) * Sim.DayMs + 0.5 * Sim.DayMs;
            acc = unitAcc = saveAcc = 0;
            toasts.Clear();    // as Restart does, so one scene's pop-ups never show in the next
            heardTick = -1;
            chronicleView.Clear();
            chronicleView.AddRange(sim.ChronicleQueue);
            botSeen = chronicleView.Count;
            selKey = "bot";    // the chronicle open, as on a fresh start
            (inspectOpen, inspectId, ringId, hoverDot) = (false, 0, 0, null);    // no page or ring left over from the scene before
            if (tex.Id != 0) { sim.Frame(); UploadFrame(); }
        }

        // One tick of the town with its own clock's growth, as the open app does.
        void TickTown()
        {
            sim.Tick(Sim.TickMs);
            unitAcc += power.Earned(Sim.TickMs);
            if (unitAcc >= 1) { sim.Earn(Math.Floor(unitAcc)); unitAcc -= Math.Floor(unitAcc); sim.Grow(); }
        }

        // One whole frame of the app for dt seconds (input already read): time, picture, keys, drawing. The first one
        // sizes the window to the panels and shows it.
        void ToolFrame(float dt)
        {
            toolFrame++;
            bool ticked = StepTime(dt * 1000.0, toolFrame);
            RefreshPicture(ticked, toolFrame);
            HandleKeys();
            DrawFrame(toolFrame);
            if (toolFrame == 1)
            {
                FitWindow();
                Raylib.ClearWindowState(ConfigFlags.HiddenWindow);
            }
        }

        // The window for a drawing mode, with scripted input: the mouse off the window, so no hover tips.
        void OpenForTool(ToolRun run)
        {
            OpenWindow();
            var script = new ScriptedInput(run.Step);
            script.SetMousePosition(-10, -10);
            Input.Use(script);
            testMouse = new Vector2(-1, -1);
        }

        // ---------------- smoke ----------------

        // 20 town days without a window from a fresh region, then the town is checked and saved and read back.
        void Smoke(ToolRun run)
        {
            Sandbox(run);
            run.Step = (float)(Sim.TickMs / 1000.0);
            NewTown(run, 150);
            int ticks = (int)(SmokeDays * Sim.DayMs / Sim.TickMs);
            for (int i = 0; i < ticks; i++)
            {
                int at = i;
                run.Tick(_ => { TickTown(); if (at % 50 == 0) sim.Frame(); });
            }
            sim.Frame();

            var live = sim.Walkers.Where(w => !w.Gone).ToList();
            run.Report.Line("World", $"{sim.Name}, {Sim.TierNames[sim.Tier - 1]}, {sim.Age / Sim.DayMs:0.0} days, rule {sim.G.Name}");
            run.Report.Line("World", $"{live.Count} dot-men, {sim.Built.Count} buildings, gold {sim.Gold:0}, food in store {sim.FoodTotal():0}, mood {sim.Mood:0.00}");
            run.Report.Check("the town has dot-men", live.Count > 0, $"{live.Count}");
            run.Report.Check("the town has buildings", sim.Built.Count > 0, $"{sim.Built.Count}");
            run.Report.Check("the picture has more than a few colors", sim.Out.Distinct().Count() > 4, $"{sim.Out.Distinct().Count()} colors");
            foreach ((string name, Func<string?> broken) in Rules())
            {
                string? what = broken();
                run.Report.Check(name, what == null, what ?? "");
            }

            // Leaders' health, on a town of its own so the checks above and the save below keep theirs (0.100.1).
            Sim Spare() { var s = new Sim(run.Seed); s.FreshRegion(); s.Quiet = true; s.Earn(150); s.Grow(); s.Quiet = false; s.FreshFood(); s.Tick(Sim.TickMs); return s; }
            string? marks = Spare().TestMarks(), ownAge = Spare().TestOwnAge(), vote = Spare().TestEmptyVote();
            run.Report.Check("a scar keeps who dealt the wound and when", marks == null, marks ?? "");
            run.Report.Check("a new leader keeps their own age", ownAge == null, ownAge ?? "");
            run.Report.Check("a council vote with nobody free for the seats", vote == null, vote ?? "");

            // The save written and read back into a new town gives the same town.
            Storage.Save(sim);
            var copy = new Sim(1);
            bool loaded = Storage.Load(copy) != null;
            run.Report.Check("the save loads back", loaded && copy.Name == sim.Name && copy.Walkers.Count == sim.Walkers.Count && copy.Built.Count == sim.Built.Count,
                loaded ? $"{copy.Name}, {copy.Walkers.Count} dot-men, {copy.Built.Count} buildings" : "Storage.Load gave nothing");
        }

        // What must always hold in a town (smoke checks them once, chaos after every frame). Null while it holds.
        IEnumerable<(string Name, Func<string?> Broken)> Rules()
        {
            yield return ("town numbers are numbers", () =>
                double.IsFinite(sim.Gold) && double.IsFinite(sim.FoodTotal()) && double.IsFinite(sim.Mood) && double.IsFinite(sim.Age) ? null
                : $"gold {sim.Gold}, food {sim.FoodTotal()}, mood {sim.Mood}, age {sim.Age}");
            yield return ("no newcomer let in short of food", () => sim.ShortSettlers == 0 ? null : $"{sim.ShortSettlers}");
            yield return ("no guard vanished off the gate", () => sim.GuardsVanished == 0 ? null : $"{sim.GuardsVanished}");
            yield return ("leaders have one age", () => sim.TwoAges());
            yield return ("a Health page has no line twice and no red under a calm headline", () => sim.OddPage());
            yield return ("no remembered life with a raw tag", () =>
                sim.Dead.FirstOrDefault(m => m.H.Contains('#')) is { } m ? m.H : null);
        }

        // ---------------- shots ----------------

        // Named scenes, each from a fresh town of the run's seed, saved as <out>\<name>.png.
        void ShotsRun(ToolRun run)
        {
            Sandbox(run);
            OpenForTool(run);
            var shots = new Shots(run, (path, crop) =>
            {
                Frames(run, 3);
                captureTo = path;
                Frames(run, 1);
            });

            shots.Scene("town", () => { NewTown(run, 150); Frames(run, 6); shots.Picture("town"); });
            shots.Scene("city", () => { NewTown(run, 1500); Frames(run, 6); shots.Picture("city"); });
            shots.Scene("night", () =>
            {
                NewTown(run, 400);
                sim.Age = Math.Floor(sim.Age / Sim.DayMs) * Sim.DayMs;
                sim.Frame(); UploadFrame();
                Frames(run, 6);
                shots.Picture("night");
            });
            shots.Scene("winter", () =>
            {
                NewTown(run, 400);
                sim.Age = (3 * Sim.DaysPerSeason + 1) * Sim.DayMs + 0.5 * Sim.DayMs;
                sim.Tick(0); sim.Frame(); UploadFrame();
                Frames(run, 6);
                shots.Picture("winter");
            });
            shots.Scene("inspect", () =>
            {
                NewTown(run, 400);
                testInspect = 0; testTab = 0;
                try { Frames(run, 6); shots.Picture("inspect"); }
                finally { testInspect = -1; }
            });
            // The Health tab for a healthy, an old and a wounded leader; the last again with its third line pointed at.
            foreach (string kind in new[] { "healthy", "old", "wounded" })
                shots.Scene("health-" + kind, () =>
                {
                    NewTown(run, 400);
                    OpenInspectId(sim.TestPatient(kind));
                    inspectTab = 2;
                    try
                    {
                        Frames(run, 6);
                        shots.Picture("health-" + kind);
                        if (kind == "wounded") { testBadRow = 2; Frames(run, 2); shots.Picture("health-pointed"); }
                    }
                    finally { testBadRow = -1; inspectOpen = false; }
                });
            shots.Scene("no-panels", () =>
            {
                NewTown(run, 400);
                panelsOn = false;
                try { Frames(run, 6); shots.Picture("no-panels"); }
                finally { panelsOn = true; }
            });
            shots.Finish();
        }

        // Draws this many frames at the run's step.
        void Frames(ToolRun run, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Input.NextFrame();
                run.Tick(ToolFrame, run.Step);
            }
        }

        // ---------------- bench ----------------

        // Frame times of a small town, a big one, and the big one at night with the panels hidden.
        void BenchRun(ToolRun run)
        {
            Sandbox(run);
            OpenForTool(run);
            Frames(run, 2);    // the window sized and shown before timing
            var bench = new BirbEngine.Bench(run,
                dt => { Input.NextFrame(); toolFrame++; RefreshPicture(StepTime(dt * 1000.0, toolFrame), toolFrame); HandleKeys(); },
                () => DrawFrame(toolFrame));
            bench.Scene("town", () => NewTown(run, 400));
            bench.Scene("city", () => NewTown(run, 1500));
            bench.Scene("city-bare", () => { NewTown(run, 1500); panelsOn = false; }, tearDown: () => panelsOn = true);
            bench.Finish();
        }

        // ---------------- chaos and replay ----------------

        void ChaosRun(ToolRun run)
        {
            Sandbox(run);
            float minutes = float.TryParse(run.Args.Value("--minutes"), out float m) && m > 0f ? m : ChaosMinutes;
            run.Report.Line("World", $"{minutes:0.#} sim minutes of chaos in a town grown by 300 units");
            OpenForTool(run);
            NewTown(run, 300);
            Frames(run, 2);
            Chaos chaos = MakeChaos(run);
            chaos.Share("a menu open", () => menuOpen != 0);
            chaos.Share("help open", () => helpOpen);
            chaos.Share("panels hidden", () => !panelsOn);
            chaos.Run(minutes * 60f);
            chaos.Finish();
        }

        // Plays a chaos find back (--in <file>, default the newest in Reports\chaos\found\).
        void ReplayRun(ToolRun run)
        {
            Sandbox(run);
            string file = run.InputFile;
            if (string.IsNullOrEmpty(file))
            {
                string found = Path.Combine(AppContext.BaseDirectory, "Reports", "chaos", "found");
                file = Directory.Exists(found) ? Directory.GetFiles(found, "*.txt").OrderBy(File.GetLastWriteTimeUtc).LastOrDefault() ?? "" : "";
            }
            if (!File.Exists(file)) { run.Report.Check("a recording to play", false, file == "" ? "no --in and no chaos finds" : $"{file} not found"); return; }
            InputRecording recording = InputRecording.Load(file);
            if (recording.Header.GetValueOrDefault("version") != Version) run.Report.Line("Notes", "recorded with another version; a different result may be a real change, not a fix");
            OpenForTool(run);
            NewTown(run, 300);
            Frames(run, 2);
            MakeChaos(run).Replay(recording);
        }

        // The chaos set-up both modes share: what to press, where to click, the rules, the close step.
        Chaos MakeChaos(ToolRun run)
        {
            var plan = new ChaosPlan();
            plan.Keys.Add((KeyboardKey.H, 1f));
            plan.Keys.Add((KeyboardKey.M, 0.5f));
            plan.Keys.Add((KeyboardKey.F1, 0.5f));
            foreach (KeyboardKey k in new[] { KeyboardKey.Enter, KeyboardKey.Backspace, KeyboardKey.Tab, KeyboardKey.Up, KeyboardKey.Down })
                plan.Keys.Add((k, 1f));
            plan.MenuKeys.Add(KeyboardKey.Escape);
            plan.Never.Add(KeyboardKey.F);    // borderless fullscreen would take over the screen mid-run
            plan.WayOut("close the menu", () => menuOpen != 0 || aboutOpen, 4f, KeyboardKey.Escape);
            plan.WayOut("close help", () => helpOpen, 8f, KeyboardKey.Escape);
            plan.WayOut("show the panels", () => !panelsOn, 6f, KeyboardKey.H);
            plan.Areas.Add((new Rectangle(0f, 0f, 1f, 0.06f), 2f));       // the menu bar and caption buttons
            plan.Areas.Add((new Rectangle(0f, 0.06f, 0.5f, 0.94f), 3f));  // the town picture side
            plan.Areas.Add((new Rectangle(0.5f, 0.06f, 0.5f, 0.94f), 3f)); // the panels and the Messenger
            plan.Areas.Add((new Rectangle(0.66f, 0.04f, 0.14f, 0.025f), 1.5f)); // the Messenger's File, View and Help menus

            Chaos chaos = new(run, plan, ToolFrame)
            {
                Header = () => new() { ["app"] = "Dotburg", ["version"] = Version },
                State = () => new() { $"{sim.Name}", $"dot-men {sim.Walkers.Count}", $"buildings {sim.Built.Count}", $"gold {sim.Gold:0.00}", $"age {sim.Age:0}" },
                CloseMidAction = () => { Storage.FlushChronicle(sim, chronicleView); Storage.Save(sim); },    // what quitting writes, into the sandbox
            };
            foreach ((string name, Func<string?> broken) in Rules()) chaos.Rule(name, broken);
            return chaos;
        }
    }
}
