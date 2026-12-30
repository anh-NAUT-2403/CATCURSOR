using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MeoCursor.Services;

internal static class YarnCursor
{
    public static byte[] Create()
    {
        var visual = new DrawingVisual();
        var plum = new SolidColorBrush(Color.FromRgb(128, 52, 86));
        var outline = new Pen(plum, 1.8);
        using (var dc = visual.RenderOpen())
        {
            var thread = Geometry.Parse("M3,3 Q14,4 9,11 Q4,18 15,18");
            dc.DrawGeometry(null, new Pen(plum, 3.8), thread);
            dc.DrawGeometry(null, new Pen(Brushes.LightPink, 2), thread);
            dc.DrawEllipse(plum, null, new Point(3, 3), 2.5, 2.5);
            var ball = new EllipseGeometry(new Point(26, 26), 17, 17);
            dc.DrawGeometry(Brushes.LightPink, outline, ball);
            dc.PushClip(ball);
            dc.DrawGeometry(null, new Pen(Brushes.PaleVioletRed, 2.4),
                Geometry.Parse("M7,27 Q14,10 29,8 M9,34 Q14,17 34,9 M11,40 Q18,23 39,12 M17,43 Q25,29 43,17 M25,45 Q32,35 46,26"));
            var wrap = Geometry.Parse("M5,20 Q27,19 42,42 M8,15 Q31,15 46,38 M12,10 Q35,11 49,33");
            dc.DrawGeometry(null, new Pen(Brushes.LightPink, 5), wrap);
            dc.DrawGeometry(null, new Pen(Brushes.PaleVioletRed, 1.8), wrap);
            dc.Pop();
            dc.DrawGeometry(null, outline, ball);
            dc.DrawEllipse(Brushes.White, null, new Point(17, 16), 2.5, 1.5);
        }

        var bitmap = new RenderTargetBitmap(48, 48, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        // CUR directory: the click point is the end of the loose thread.
        writer.Write(new byte[] { 0, 0, 2, 0, 1, 0, 48, 48, 0, 0, 3, 0, 3, 0 });
        writer.Write(0);
        writer.Write(22);
        png.Save(stream);
        stream.Position = 14;
        writer.Write((int)stream.Length - 22);
        return stream.ToArray();
    }
}
