using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MeoCursor;
using MeoCursor.Services;

static class Demo
{
    // Render the same pointer path for each overlay without installing a system cursor.
    public static void Render()
    {
        const int w = 960, h = 640, fps = 60;
        var frames = new[] { new CatFrames("white"), new CatFrames("orange"), new CatFrames("gray") };
        var rainbow = new RainbowCatVisual();
        var size = new Size(RainbowCatVisual.CanvasSize, RainbowCatVisual.CanvasSize);
        rainbow.Measure(size);
        rainbow.Arrange(new Rect(size));
        var canvas = new DrawingVisual();
        var target = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        var pixels = new byte[w * h * 4];
        var yarn = BitmapFrame.Create(new MemoryStream(YarnCursor.Create()[22..]));
        string[] names = ["Daijin", "Ting", "Mao", "Rainbow Cat"];
        string[] colors = ["#E5DCFA", "#FFE1BF", "#D6E5FA", "#23365D"];
        var cards = new DrawingVisual();
        using (var dc = cards.RenderOpen())
        {
            dc.DrawRectangle(Brushes.FloralWhite, null, new Rect(0, 0, w, h));
            for (int i = 0; i < 4; i++)
            {
                double x = 480 * (i % 2), y = 320 * (i / 2);
                var bg = new SolidColorBrush((Color)ColorConverter.ConvertFromString(colors[i]));
                dc.DrawRoundedRectangle(bg, null, new Rect(x + 8, y + 8, 464, 304), 22, 22);
                var label = new FormattedText(names[i], CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                    new Typeface("Segoe UI Semibold"), 22, i == 3 ? Brushes.White : Brushes.DarkSlateBlue, 1);
                dc.DrawText(label, new Point(x + 31, y + 22));
            }
        }
        var background = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        background.Render(cards);
        var info = new ProcessStartInfo("ffmpeg", $"-loglevel error -y -f rawvideo -pix_fmt bgra -s {w}x{h} -r {fps} -i - -an -c:v libx264 -preset veryfast -crf 16 -pix_fmt yuv420p -movflags +faststart MeoCursor-preview.mp4")
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            CreateNoWindow = true
        };
        using var encoder = Process.Start(info)!;
        var cat = new CatMotion(new Point(-95, 0));
        var trail = new RenderTargetBitmap((int)size.Width, (int)size.Height, 96, 96, PixelFormats.Pbgra32);
        for (int frame = 0; frame < 15 * fps; frame++)
        {
            double time = (double)frame / fps;
            double t = Math.Min(time, 3.5) / 3.5;
            Point pointer = new(-95 * Math.Cos(3 * Math.PI * t), 41 * Math.Sin(4 * Math.PI * t));
            if (time > 14) pointer = new Point(95 * Math.Cos(Math.PI * (time - 14)), 0);
            cat.Update(pointer, time);
            rainbow.Update(cat.Position, cat.Angle, cat.Cycle, cat.Pose, cat.Speed, time);
            rainbow.UpdateLayout();
            trail.Clear();
            trail.Render(rainbow);
            using (var dc = canvas.RenderOpen())
            {
                dc.DrawImage(background, new Rect(0, 0, w, h));
                for (int i = 0; i < 4; i++)
                {
                    double x = 480 * (i % 2), y = 320 * (i / 2);
                    dc.PushClip(new RectangleGeometry(new Rect(x + 8, y + 8, 464, 304), 22, 22));
                    dc.PushTransform(new MatrixTransform(1.22, 0, 0, 1.22, x + 240, y + 173));
                    Point p = cat.Position;
                    if (i == 3)
                        dc.DrawImage(trail, new Rect(p.X - size.Width / 2, p.Y - size.Height / 2, size.Width, size.Height));
                    else
                    {
                        frames[i].Show(cat.Angle, cat.Cycle, cat.Pose, cat.Recline);
                        dc.DrawRectangle(frames[i].Image, null, new Rect(p.X - 44, p.Y - 44, 88, 88));
                    }
                    dc.DrawImage(yarn, new Rect(pointer.X - 16, pointer.Y - 16, 30, 30));
                    dc.Pop();
                    dc.Pop();
                }
            }
            target.Render(canvas);
            target.CopyPixels(pixels, w * 4, 0);
            encoder.StandardInput.BaseStream.Write(pixels);
        }
        encoder.StandardInput.Close();
        encoder.WaitForExit();
        if (encoder.ExitCode != 0) throw new InvalidOperationException("Demo encoding failed");
    }
}
