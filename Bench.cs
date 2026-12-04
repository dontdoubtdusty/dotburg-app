using System.Diagnostics;

namespace Dotburg;

// --bench N: a fixed, repeatable run for checkups (../claude/checkup.md, results in claude/checkup.md). Seed 1, a town
// pre-grown by 400 units (or --units), N frames with the panels open, never touching the save. Writes bench.txt next to
// the exe and exits. Keep it unchanged so numbers from different checkups compare.
public partial class Program
{
    partial class App
    {
        int bench;                                     // frames to measure, 0 when not benching
        const int BenchWarmup = 60;                    // first frames left out of the frame stats (start-up is timed apart)
        readonly List<double> benchWork = new();       // per frame: update and draw, before the wait for the screen
        readonly List<double> benchGap = new();        // per frame: time from one frame start to the next
        readonly List<double> benchTick = new();       // per sim tick
        double benchStartupMs;
        long benchFrameStart, benchLastStart;
        int benchGc0, benchGc1, benchGc2;

        static double MsSince(long t) => (Stopwatch.GetTimestamp() - t) * 1000.0 / Stopwatch.Frequency;

        // Called at the top of each frame.
        void BenchFrameStart(int frameNo)
        {
            long now = Stopwatch.GetTimestamp();
            if (frameNo > BenchWarmup + 1) benchGap.Add((now - benchLastStart) * 1000.0 / Stopwatch.Frequency);
            if (frameNo == BenchWarmup + 1) { benchGc0 = GC.CollectionCount(0); benchGc1 = GC.CollectionCount(1); benchGc2 = GC.CollectionCount(2); }
            benchLastStart = benchFrameStart = now;
        }

        // Called just before EndDrawing (which waits for the screen).
        void BenchWorkDone(int frameNo)
        {
            if (frameNo == 1) benchStartupMs = (DateTime.Now - Process.GetCurrentProcess().StartTime).TotalMilliseconds;
            if (frameNo > BenchWarmup) benchWork.Add(MsSince(benchFrameStart));
        }

        // Times one sim tick when benching.
        void BenchTick(int frameNo, long t0) { if (bench > 0 && frameNo > BenchWarmup) benchTick.Add(MsSince(t0)); }

        // True once enough frames are measured; then writes bench.txt.
        bool BenchDone(int frameNo)
        {
            if (frameNo < BenchWarmup + bench) return false;
            static string Stats(List<double> v)
            {
                if (v.Count == 0) return "none";
                var s = v.OrderBy(x => x).ToList();
                return $"avg {v.Average():F2} ms, p99 {s[(int)Math.Min(s.Count - 1, Math.Ceiling(s.Count * 0.99) - 1)]:F2} ms, worst {s[^1]:F2} ms ({v.Count})";
            }
            var p = Process.GetCurrentProcess();
            File.WriteAllLines(Path.Combine(AppContext.BaseDirectory, "bench.txt"), new[]
            {
                $"{Version} bench, {DateTime.Now:yyyy-MM-dd HH:mm}, {bench} frames after {BenchWarmup} warm-up, seed 1, {sim.Walkers.Count} dot-men, {sim.Built.Count} buildings, tier {sim.Tier}",
                $"start-up to first frame: {benchStartupMs:F0} ms",
                $"frame work (update + draw): {Stats(benchWork)}",
                $"frame interval (60 fps cap): {Stats(benchGap)}",
                $"sim tick: {Stats(benchTick)}",
                $"memory: working set {p.WorkingSet64 / 1048576.0:F0} MB, managed heap {GC.GetTotalMemory(false) / 1048576.0:F1} MB",
                $"GCs during the run: gen0 {GC.CollectionCount(0) - benchGc0}, gen1 {GC.CollectionCount(1) - benchGc1}, gen2 {GC.CollectionCount(2) - benchGc2}",
            });
            return true;
        }
    }
}
