using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace MeoCursor;

// The face is painted in longitude and height so the markings follow the skull in profile.
internal sealed class CatCoat(string style)
{
    private readonly bool white = style == "white";
    private readonly bool orange = style == "orange";
    public Color Fur { get; } = style switch
    {
        "white" => Color.FromRgb(247, 246, 253),
        "orange" => Color.FromRgb(255, 166, 78),
        _ => Color.FromRgb(103, 119, 148)
    };
    public Color Socks { get; } = style == "orange" ? Color.FromRgb(255, 239, 204) : Color.FromRgb(249, 246, 242);
    public Color Stripe { get; } = style == "orange" ? Color.FromRgb(203, 88, 36) : Color.FromRgb(61, 70, 91);

    public Material Back()
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(new SolidColorBrush(Fur), null, new Rect(0, 0, 512, 256));
            if (!white)
            {
                var stripe = new SolidColorBrush(Stripe);
                for (int i = 0; i < 3; i++)
                    dc.DrawEllipse(stripe, null, new Point(256, 59 + 40 * i), 108 - 9 * i, 12);
            }
        }
        return Texture(visual, 512, 256);
    }

    public Material Face(bool blink)
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.PushTransform(new MatrixTransform(1024 / Math.Tau, 0, 0, -192, 512, 192));
            void Oval(Brush b, double x, double y, double w, double h) =>
                dc.DrawEllipse(b, null, new Point(x, y), w, h);
            void Stroke(Brush b, double width, Point a, Point ctrl, Point end)
            {
                var path = new StreamGeometry();
                using (var ctx = path.Open())
                {
                    ctx.BeginFigure(a, false, false);
                    ctx.QuadraticBezierTo(ctrl, end, true, true);
                }
                dc.DrawGeometry(null, new Pen(b, width) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, path);
            }
            var stripe = new SolidColorBrush(Stripe);
            var cream = new SolidColorBrush(Socks);
            var ink = new SolidColorBrush(Color.FromRgb(40, 29, 44));
            var blush = new SolidColorBrush(Color.FromArgb(185, 255, 136, 137));
            dc.DrawRectangle(new SolidColorBrush(Fur), null, new Rect(-3.2, -1.1, 6.4, 2.2));
            if (white)
                Oval(stripe, .45, .06, .43, .54);
            else
            {
                Oval(stripe, 0, .80, .085, .41);
                Oval(cream, 0, -.82, .82, .44);
                if (!orange) Oval(cream, 0, -.42, .15, .52);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                dc.PushTransform(new ScaleTransform(s, 1));
                if (!white)
                {
                    dc.PushTransform(new RotateTransform(-12, .29, .78));
                    Oval(stripe, .29, .78, .08, .31);
                    dc.Pop();
                    Oval(stripe, 1.34, .05, .49, .073);
                    Oval(stripe, 1.46, -.17, .45, .065);
                }
                Oval(cream, .17, -.37, .25, .19);
                Oval(blush, .77, -.31, .15, .066);
                if (blink)
                    Stroke(ink, .061, new(.23, -.07), new(.44, .07), new(.65, -.07));
                else
                {
                    Oval(ink, .435, -.012, .242, .296);
                    var iris = new LinearGradientBrush(
                        white ? Color.FromRgb(39, 115, 107) : orange ? Color.FromRgb(124, 60, 25) : Color.FromRgb(42, 101, 143),
                        white ? Color.FromRgb(202, 246, 125) : orange ? Color.FromRgb(255, 214, 74) : Color.FromRgb(111, 239, 250), 90);
                    Oval(iris, .435, -.035, .208, .241);
                    Oval(ink, .424, .018, .166, .224);
                    Oval(Brushes.White, .426 - s * .066, .128, .071, .082);
                    Oval(Brushes.White, .426 + s * .084, -.083, .033, .039);
                }
                Stroke(ink, .031, new(0, -.31), new(.066, -.45), new(.157, -.35));
                dc.Pop();
            }
            Oval(ink, 0, -.268, .083, .062);
            Oval(Brushes.LightPink, 0, -.25, .056, .031);
            dc.Pop();
        }
        return Texture(visual, 1024, 384);
    }

    private static Material Texture(Visual visual, int width, int height)
    {
        var texture = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        texture.Render(visual);
        var material = new DiffuseMaterial(new ImageBrush(texture));
        material.Freeze();
        return material;
    }
}
