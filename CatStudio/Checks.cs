using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MeoCursor;

static class Checks
{
    public static void Run(string assemblyPath)
    {
        TestMotion();
        var assembly = Assembly.LoadFrom(assemblyPath);
        var window = (Window)Activator.CreateInstance(assembly.GetType("MeoCursor.MainWindow")!)!;
        window.Measure(new Size(540, 680));
        window.Arrange(new Rect(0, 0, 540, 680));
        Console.WriteLine("Loaded settings");
        foreach (string cat in new[] { "white", "gray", "orange" })
        {
            var clock = Stopwatch.StartNew();
            var frames = new CatFrames(cat);
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
                dc.DrawRectangle(frames.Image, null, new Rect(0, 0, 88, 88));
            var target = new RenderTargetBitmap(88, 88, 96, 96, PixelFormats.Pbgra32);
            frames.Show(90, 0, CatPose.Run, 0);
            Console.Write($"{cat} load {clock.ElapsedMilliseconds}ms");
            var times = new double[240];
            for (int i = -10; i < times.Length; i++)
            {
                clock.Restart();
                frames.Show(i * 15, (i + 10) * .07, (CatPose)((i + 10) % 3), (i + 10) % 6 * .2);
                target.Clear();
                target.Render(visual);
                if (i >= 0) times[i] = clock.Elapsed.TotalMilliseconds;
            }
            Array.Sort(times);
            Console.WriteLine($" frame + software render median {times[120]:F3} ms, p95 {times[228]:F3} ms");
        }
    }

    private static void TestMotion()
    {
        foreach (int hz in new[] { 30, 60, 120, 144 })
        {
            var cat = new CatMotion(new Point());
            cat.Update(new Point(), 0);
            var pointer = new Point(800, 400);
            for (int i = 1; i <= 13 * hz; i++)
            {
                Point previous = cat.Position;
                cat.Update(pointer, (double)i / hz);
                if ((cat.Position - previous).Length * hz > 1450.1 || !double.IsFinite(cat.Angle))
                    throw new Exception("Discontinuous motion");
                if (i == hz * 3 && (cat.Pose != CatPose.LiePlay || Math.Abs((cat.Position - pointer).Length - 36) > .1))
                    throw new Exception("Failed to settle");
                if (i == hz * 8 && cat.Pose != CatPose.Run) throw new Exception("Missing orbit");
                if (i == hz * 12 && cat.Pose != CatPose.Play) throw new Exception("Missing play");
            }
            cat.Update(new Point(0, 200), 13 + 1d / hz);
            if (cat.Pose != CatPose.Run) throw new Exception("Failed to resume");
        }
        Console.WriteLine("Pursuit, rest, orbit, play, resume OK at 30/60/120/144 Hz");
    }
}
