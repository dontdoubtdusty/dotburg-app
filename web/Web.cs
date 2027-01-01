using BirbEngine;
using ImGuiNET;
using Raylib_cs;

namespace Dotburg;

// Dotburg on a web page: WebHost opens the window and calls one frame at a time. The save lives in the browser's storage.
// Left out against the desktop: tool runs, updates, window fitting.
public partial class Program
{
    static void Main()
    {
        App app = null!;
        WebHost.Run(new WebGame
        {
            Title = "Dotburg",
            Start = () =>
            {
                Environment.SetEnvironmentVariable("DOTBURG_DIR", WebSaves.Open("dotburg"));   // before Storage is first touched
                app = new App();
                app.WebStart();
            },
            Frame = () => app.WebFrame(),
            Hidden = () => app?.WebSave(),
            State = () => app == null ? [] : app.WebState(),
            Command = word => app.WebCommand(word),
        });
    }

    partial class App
    {
        static bool InBrowser => true;
        static void ToggleFull() => AppWindow.ToggleFullscreen();
        // Updates.cs is left out: a page is always the newest version.
        static bool UpdateWantsRestart => false;
        static void StartUpdates(string[] args, bool testing) { }
        static void UpdateDialog() { }

        int webFrame;
        bool tooSmall;   // a phone, or a small window: the town alone
        bool TownAlone => tooSmall;

        // Loads the town, or founds a new one, then the pictures, the sounds and the letters.
        public void WebStart()
        {
            string test = Path.Combine(Storage.Dir, "test");   // check scripts: a grown town from a fixed seed, never saved
            if (File.Exists(test))
            {
                testing = true;
                sim = new Sim(1); sim.FreshRegion();
                sim.Quiet = true; sim.Earn(double.Parse(File.ReadAllText(test))); sim.Grow(); sim.Quiet = false; sim.FreshFood();
            }
            else
            {
                TimeSpan? away = Storage.Load(sim);
                if (away == null) { sim = new Sim(Environment.TickCount); sim.FreshRegion(); }
                LoadOffline(); PlanCatchUp(away);
                if (Storage.Unreadable != null) sim.Note($"Dotburg could not read the old town's save, so a new region begins with the hamlet of {sim.Name}.");
                chronicleView.AddRange(Storage.ReadChronicleTail(200));
            }
            signInOn = !testing;
            sim.Tick(0);
            botSeen = chronicleView.Count;
            OpenWindow();
            XpText.AfterBuild();
        }

        // One frame. The save goes to the browser each time the town has saved itself.
        public void WebFrame()
        {
            webFrame++;
            Input.NextFrame();
            FitPage();
            double dt = Math.Min(Input.GetFrameTime() * 1000.0, 1000), before = saveAcc;
            bool ticked = StepTime(dt, webFrame);
            if (!testing && saveAcc < before) WebSaves.Keep();
            RefreshPicture(ticked, webFrame);
            HandleKeys();
            DrawFrame(webFrame);
        }

        // Where the windows do not fit, as on a phone, the town shows alone; they come back when there is room again.
        void FitPage()
        {
            bool small = Raylib.GetScreenWidth() < MinWinW || Raylib.GetScreenHeight() < MinWinH;
            if (small) { panelsOn = false; signInOn = false; helpOpen = false; menuOpen = 0; }
            else if (tooSmall) { panelsOn = true; pickRank = -1; }
            tooSmall = small;
        }

        // The page's own buttons.
        public void WebCommand(string word)
        {
            if (word == "mute") { ToggleMute(); WebSaves.Keep(); }
        }

        public void WebSave()
        {
            if (testing) return;
            Storage.FlushChronicle(sim, chronicleView); Storage.Save(sim); WebSaves.Keep();
        }

        // The first line feeds the page's taskbar (page/index.html); the rest is for check scripts.
        public unsafe IEnumerable<string> WebState() => [
            $"town {sim.Name}, tick {sim.TickNo}, {sim.Walkers.Count} dot-men, {(tooSmall ? "town alone" : "windows")}, {(muted ? "muted" : "sounds on")}",
            $"{sim.Built.Count} buildings, founded {sim.Founded}, frame {webFrame}, screen {Raylib.GetScreenWidth()}x{Raylib.GetScreenHeight()}, panels {panelsOn}, version {Version}",
            $"save ok {Storage.SaveFails == 0} {Storage.SaveError}, storage {WebSaves.Working}, modal {modal}, help {helpOpen}, picked {selKey}, letters {ImGui.GetFont().FindGlyphNoFallback('a').NativePtr != null}",
        ];
    }
}
