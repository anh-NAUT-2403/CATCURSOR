using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MeoCursor;

static class Program
{
    static readonly string[] Cats = ["white", "orange", "gray"];
    const int Side = 240;
    static readonly Size Size = new(Side, Side);

    [STAThread]
    static void Main(string[] args)
    {
        var app = new Application();
        if (args.Contains("--pack"))
        {
            foreach (string name in Cats) FramePack.Encode(name);
            return;
        }
        if (args.Length == 2 && args[0] == "--check")
            Checks.Run(Path.GetFullPath(args[1]));
        if (args.Length == 2 && args[0] == "--demo")
        {
            System.Reflection.Assembly.LoadFrom(Path.GetFullPath(args[1]));
            Demo.Render();
            return;
        }
        if (args.Contains("--bake"))
        {
            foreach (string cat in Cats)
                if (args.Length == 1 || args.Contains(cat))
                {
                    Bake(cat);
                    FramePack.Encode(cat);
                }
            return;
        }
        var panel = new DrawingVisual();
        using (var dc = panel.RenderOpen())
        {
            dc.DrawRectangle(Brushes.Linen, null, new Rect(0, 0, Side * 5, Side * 4));
            for (int i = 0; i < Cats.Length; i++)
            {
                var view = new Viewport3D();
                var model = new CatModel(view, Cats[i]);
                view.Measure(Size);
                view.Arrange(new Rect(Size));
                for (int j = 0; j < 5; j++)
                {
                    model.Pose(new[] { 0, 30, 90, 135, -45 }[j], .12, j == 2 ? 1 : 0, j == 3 ? 1 : 0, j == 4 ? 1 : 0);
                    dc.DrawImage(Render(view, Side, Side), new Rect(j * Side, i * Side, Side, Side));
                }
            }
            dc.DrawImage(RainbowCatVisual.CreatePreview(), new Rect(30, Side * 3 + 30, 180, 180));
            var cat = new RainbowCatVisual();
            var size = new Size(RainbowCatVisual.CanvasSize, RainbowCatVisual.CanvasSize);
            cat.Measure(size);
            cat.Arrange(new Rect(size));
            var watch = new Stopwatch();
            long allocated = 0;
            for (int i = 0; i < 260; i++)
            {
                if (i == 60) { allocated = GC.GetAllocatedBytesForCurrentThread(); watch.Start(); }
                cat.Update(new Point(i * 5, 0), 90, i / 30d, CatPose.Run, 300, i / 60d);
                cat.UpdateLayout();
                if (i % 65 == 64) dc.DrawImage(Render(cat, (int)size.Width, (int)size.Height), new Rect(240 + i / 65 * 240, Side * 3 - 60, 360, 360));
            }
            watch.Stop();
            Console.WriteLine($"Rainbow update + layout {watch.Elapsed.TotalMilliseconds / 200:F3} ms, {(GC.GetAllocatedBytesForCurrentThread() - allocated) / 200} B/frame");
        }
        Save(Render(panel, Side * 5, Side * 4), "preview.png");
    }

    static void Bake(string cat)
    {
        const int side = CatSheet.Cell;
        const int width = side * CatSheet.Directions;
        const int height = side * CatSheet.Rows;
        const int sample = side * 2;
        string assets = Path.GetFullPath("../MeoCursor/Assets");
        var clock = Stopwatch.StartNew();
        var view = new Viewport3D();
        var model = new CatModel(view, cat);
        view.Measure(new Size(512, 512));
        view.Arrange(new Rect(0, 0, 512, 512));
        var camera = (System.Windows.Media.Media3D.OrthographicCamera)view.Camera;
        double originalWidth = camera.Width;
        camera.Width = 4.02;
        model.Pose(cat == "white" ? 17 : cat == "gray" ? 33 : -28, .28, 0, cat == "orange" ? .85 : 0);
        Save(Render(view, 512, 512), Path.Combine(assets, cat + "-preview.png"));
        camera.Width = originalWidth;
        view.Measure(new Size(sample, sample));
        view.Arrange(new Rect(0, 0, sample, sample));
        var target = new RenderTargetBitmap(sample, sample, 96, 96, PixelFormats.Pbgra32);
        var pixels = new byte[sample * sample * 4];
        var sheet = new byte[width * height * 4];
        int margin = side;
        for (int row = 0; row < CatSheet.Rows; row++)
        {
            if (row % 8 == 0) Console.WriteLine($"{cat} row {row} margin {margin}");
            int idle = row - CatSheet.Run;
            int lying = idle - CatSheet.Play;
            int transition = lying - CatSheet.Lie;
            for (int col = 0; col < CatSheet.Directions; col++)
            {
                double angle = col * 360d / CatSheet.Directions;
                if (idle < 0) model.Pose(angle, (double)row / CatSheet.Run, 1, 0);
                else if (lying < 0) model.Pose(angle, (double)idle / CatSheet.Play, 0, 1);
                else if (transition < 0) model.Pose(angle, (double)lying / CatSheet.Lie, 0, 0, 1);
                else model.Pose(angle, 0, 0, 0, (transition + 1d) / (CatSheet.Transition + 1));
                target.Clear();
                target.Render(view);
                target.CopyPixels(pixels, sample * 4, 0);

                // Box filter in premultiplied space to keep edges clean over any desktop.
                for (int y = 0; y < side; y++)
                    for (int x = 0; x < side; x++)
                    {
                        int src = (y * sample + x) * 8;
                        int dst = ((row * side + y) * width + col * side + x) * 4;
                        for (int c = 0; c < 4; c++, src++)
                            sheet[dst + c] = (byte)((pixels[src] + pixels[src + 4] + pixels[src + sample * 4] + pixels[src + sample * 4 + 4] + 2) / 4);
                        if (sheet[dst + 3] > 0)
                            margin = Math.Min(margin, Math.Min(Math.Min(x, y), side - 1 - Math.Max(x, y)));
                    }
                if (margin < 1)
                {
                    Save(target, cat + "-clip.png");
                    throw new InvalidOperationException($"Clip at {row}, {col}");
                }
            }
        }
        Console.WriteLine($"{cat} margin {margin}px after {clock.Elapsed.TotalSeconds:F1}s");
        if (margin < 1) throw new InvalidOperationException("Clipped animation");
        Save(BitmapSource.Create(width, height, 96, 96, PixelFormats.Pbgra32, null, sheet, width * 4), Path.Combine(assets, cat + ".png"));
    }

    static RenderTargetBitmap Render(Visual visual, int width, int height)
    {
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }

    static void Save(BitmapSource bitmap, string path)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var file = File.Create(path);
        encoder.Save(file);
    }
}
