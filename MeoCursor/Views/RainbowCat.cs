using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MeoCursor;

internal sealed class RainbowCatVisual : FrameworkElement
{
    public const int CanvasSize = 340;
    private const double Half = CanvasSize / 2.0;
    private const int Segments = 18;
    private const double BandHeight = 4.2;

    private static readonly Color[] RainbowColors =
    {
        Color.FromRgb(255, 0, 0),     // Red
        Color.FromRgb(255, 153, 0),   // Orange
        Color.FromRgb(255, 255, 0),   // Yellow
        Color.FromRgb(51, 255, 0),    // Green
        Color.FromRgb(0, 153, 255),   // Blue
        Color.FromRgb(102, 51, 255)   // Purple
    };

    private static readonly BitmapSource[] RunFrames = BuildFrames(CatPose.Run);
    private static readonly BitmapSource[] LieFrames = BuildFrames(CatPose.LiePlay);
    private static readonly BitmapSource[] PlayFrames = BuildFrames(CatPose.Play);
    private static readonly Pen[,] RainbowPens = BuildRainbowPens();
    private static readonly Brush[] Stars = Enumerable.Range(0, 16).Select(i =>
    {
        var brush = new SolidColorBrush(Color.FromArgb((byte)(i * 16), 255, 255, 255));
        brush.Freeze();
        return (Brush)brush;
    }).ToArray();

    private static Pen[,] BuildRainbowPens()
    {
        // Pre-frozen alpha buckets eliminate per-frame Pen/Brush allocations at 60fps.
        const int buckets = 16;
        var pens = new Pen[RainbowColors.Length, buckets];
        for (int b = 0; b < RainbowColors.Length; b++)
        {
            var c = RainbowColors[b];
            for (int a = 0; a < buckets; a++)
            {
                byte alpha = (byte)Math.Round((a + 1) / (double)buckets * 245);
                var brush = new SolidColorBrush(Color.FromArgb(alpha, c.R, c.G, c.B));
                brush.Freeze();
                var pen = new Pen(brush, BandHeight + 0.6)
                {
                    StartLineCap = PenLineCap.Round,
                    EndLineCap = PenLineCap.Round
                };
                pen.Freeze();
                pens[b, a] = pen;
            }
        }
        return pens;
    }

    private readonly double[] bends = new double[Segments + 1];
    private readonly Point[] spine = new Point[Segments + 1];
    private readonly Vector[] normals = new Vector[Segments + 1];
    private readonly MatrixTransform transform = new();
    private Point previous;
    private bool facingLeft;
    private double tilt;
    private double lastTime = -1;
    private double flight;
    private double rest;
    private double wave;
    private double step;
    private double turn;
    private double bob;
    private BitmapSource sprite = RunFrames[0];

    public RainbowCatVisual()
    {
        Width = Height = CanvasSize;
        IsHitTestVisible = false;
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.NearestNeighbor);
    }

    public void Update(Point position, double angleDeg, double cycle, CatPose pose, double speed, double time)
    {
        double dt = lastTime < 0 ? 1d / 60 : Math.Clamp(time - lastTime, 0, .08);
        Vector delta = lastTime < 0 ? default : position - previous;
        previous = position;
        lastTime = time;
        double angle = angleDeg * Math.PI / 180;
        double dx = Math.Sin(angle);
        double dy = Math.Cos(angle);
        bool left = Math.Abs(dx) < .26 ? facingLeft : dx < 0;
        if (left != facingLeft)
        {
            facingLeft = left;
            turn = 1;
        }
        double sign = facingLeft ? -1 : 1;
        double ease = 1 - Math.Exp(-11 * dt);
        turn *= Math.Exp(-14 * dt);
        flight += (Math.Clamp(speed / 330, 0, 1) - flight) * ease;
        rest += ((pose == CatPose.LiePlay ? 1 : 0) - rest) * ease;
        double pitch = pose == CatPose.Run ? dy * (.19 + .31 * flight) : .055 * Math.Sin(3 * time);
        tilt += (pitch - tilt) * ease;
        wave += dt * (6 + 7 * flight);
        step += dt * (1.0 + 1.8 * flight);
        bob = 2.7 * rest + (1 + flight) * Math.Sin(step * Math.Tau);
        BitmapSource[] frames = pose switch
        {
            CatPose.LiePlay => LieFrames,
            CatPose.Play => PlayFrames,
            _ => RunFrames
        };
        double phase = pose == CatPose.Run ? step : cycle;
        sprite = frames[(int)(phase * frames.Length) % frames.Length];

        // Propagate the flight direction down a chain. Its length varies continuously
        // with speed, even when the pointer moves less than one pixel per refresh.
        double drift = delta.LengthSquared < .01 ? tilt : Math.Atan2(delta.Y, Math.Abs(delta.X));
        double length = (57 + 70 * flight - 12 * rest) * (1 - .68 * turn);
        double spacing = length / Segments;
        double follow = 1 - Math.Exp(-dt * (21 + 48 * flight));
        for (int i = Segments; i > 0; i--)
            bends[i] += (bends[i - 1] - bends[i]) * follow;
        bends[0] = tilt + (Math.Clamp(drift, -1.35, 1.35) - tilt) * flight;
        double cos = Math.Cos(tilt);
        double sin = Math.Sin(tilt);
        double scale = 1 - .24 * turn;
        transform.Matrix = new Matrix(sign * cos * scale, sin * scale, -sign * sin, cos, Half, Half + bob);
        Point p = transform.Transform(new Point(-14, 0));
        for (int i = 0; i <= Segments; i++)
        {
            double t = (double)i / Segments;
            double a = tilt + (bends[i] - tilt) * Math.Min(1, t * 4);
            var normal = new Vector(-sign * Math.Sin(a), Math.Cos(a));
            double offset = Math.Sin(i * spacing * .104 - wave) * (2.1 + 1.5 * flight) * Math.Min(1, t * 4);
            spine[i] = p + normal * offset;
            normals[i] = normal;
            p -= new Vector(sign * normal.Y, -sign * normal.X) * spacing;
        }
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        for (int i = 1; i <= Segments; i++)
        {
            int bucket = Math.Min(15, 19 - 16 * i / Segments);
            for (int b = 0; b < RainbowColors.Length; b++)
            {
                double offset = (b - 2.5) * BandHeight;
                dc.DrawLine(RainbowPens[b, bucket],
                    spine[i - 1] + normals[i - 1] * offset, spine[i] + normals[i] * offset);
            }
        }
        for (int s = 0; s < 3; s++)
        {
            double phase = (wave * .129 + s / 3d) % 1;
            double index = phase * Segments;
            int i = (int)index;
            Point center = spine[i] + (spine[i + 1] - spine[i]) * (index - i)
                + normals[i] * (s == 1 ? -20 : 18 + 3 * s);
            double pulse = Math.Sin(phase * Math.PI);
            var brush = Stars[(int)(pulse * 15)];
            double r = 1 + pulse * 2;
            dc.DrawRectangle(brush, null, new Rect(center.X - r, center.Y - .8, r * 2, 1.6));
            dc.DrawRectangle(brush, null, new Rect(center.X - .8, center.Y - r, 1.6, r * 2));
        }
        dc.PushTransform(transform);
        dc.DrawImage(sprite, new Rect(-34, -21, 68, 42));
        dc.Pop();
    }

    public static BitmapSource CreatePreview()
    {
        const int size = 148;
        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.NearestNeighbor);
        using (var dc = visual.RenderOpen())
        {
            // Deep space navy card badge matching classic Nyan Cat aesthetic.
            var badge = new RectangleGeometry(new Rect(4, 4, size - 8, size - 8), 18, 18);
            dc.DrawGeometry(new SolidColorBrush(Color.FromRgb(11, 50, 94)), null, badge);
            dc.PushClip(badge);

            // Pixel stars in the background.
            var star = Brushes.White;
            void PlusStar(double x, double y)
            {
                dc.DrawRectangle(star, null, new Rect(x, y - 4, 2, 2));
                dc.DrawRectangle(star, null, new Rect(x, y + 4, 2, 2));
                dc.DrawRectangle(star, null, new Rect(x - 4, y, 2, 2));
                dc.DrawRectangle(star, null, new Rect(x + 4, y, 2, 2));
            }
            PlusStar(94, 26);
            PlusStar(118, 52);
            PlusStar(84, 118);
            dc.DrawRectangle(star, null, new Rect(26, 22, 3, 3));
            dc.DrawRectangle(star, null, new Rect(36, 120, 3, 3));

            // Stepped waving pixel rainbow coming cleanly from the left edge.
            for (int col = 0; col < 5; col++)
            {
                double x = 2 + col * 14;
                double wave = col % 2 == 0 ? 0 : 4;
                for (int b = 0; b < RainbowColors.Length; b++)
                {
                    dc.DrawRectangle(new SolidColorBrush(RainbowColors[b]), null,
                        new Rect(x, 54 + b * 6.5 + wave, 15, 7));
                }
            }

            // Crisp Nyan Cat sprite on top.
            dc.DrawImage(RunFrames[0], new Rect(48, 46, 85, 52.5));
            dc.Pop();
        }

        var bmp = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(visual);
        bmp.Freeze();
        return bmp;
    }

    private static BitmapSource[] BuildFrames(CatPose pose) =>
        Enumerable.Range(0, 12).Select(i => RenderPixelArt(i, pose)).ToArray();

    private static BitmapSource RenderPixelArt(int frame, CatPose pose)
    {
        bool lying = pose == CatPose.LiePlay;
        double phase = Math.Tau * frame / 12;
        // 34 x 21 crisp pixel canvas.
        const int w = 34;
        const int h = 21;
        var grid = new char[h][];
        for (int y = 0; y < h; y++)
            grid[y] = new string('.', w).ToCharArray();

        void Put(int x, int y, char c)
        {
            if (x >= 0 && x < w && y >= 0 && y < h)
                grid[y][x] = c;
        }

        void Rect(int x0, int y0, int rw, int rh, char c)
        {
            for (int y = y0; y < y0 + rh; y++)
                for (int x = x0; x < x0 + rw; x++)
                    Put(x, y, c);
        }

        int bodyY = lying ? 2 : 1;
        for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i < 7; i++)
            {
                double t = 1 - i / 6d;
                int ty = bodyY + 10 + (int)Math.Round(t * (lying ? 2 : 4) * Math.Sin(phase - 1.6 * t));
                if (pass == 0) Rect(i, ty - 1, 3, 4, 'K');
                else Rect(i + 1, ty, 1, 2, i < 2 ? 'L' : 'G');
            }

        // 2. Pop-Tart body (rounded black outline, tan crust, pink frosting, magenta sprinkles).
        int bx = 6, bw = 19, bh = 15;
        Rect(bx + 2, bodyY, bw - 4, bh, 'K');
        Rect(bx + 1, bodyY + 1, bw - 2, bh - 2, 'K');
        Rect(bx, bodyY + 2, bw, bh - 4, 'K');

        Rect(bx + 2, bodyY + 1, bw - 4, bh - 2, 'C');
        Rect(bx + 1, bodyY + 2, bw - 2, bh - 4, 'C');

        Rect(bx + 3, bodyY + 2, bw - 6, bh - 4, 'P');
        Rect(bx + 2, bodyY + 3, bw - 4, bh - 6, 'P');

        // Magenta sprinkles on frosting.
        (int sx, int sy)[] sprinkles =
        {
            (10, 4), (14, 3), (18, 4), (12, 6), (16, 6),
            (9, 8), (13, 9), (10, 11), (14, 12), (17, 9)
        };
        foreach (var (sx, sy) in sprinkles)
            Put(sx, bodyY + sy, 'S');

        // 3. Animated pixel paws along the bottom.
        Rect(9, bodyY + 2, 6, 1, 'H');
        Rect(8, bodyY + 3, 1, 2, 'H');
        Rect(9, bodyY + 12, 9, 1, 'S');
        ReadOnlySpan<int> pawBaseX = [6, 11, 19, 24];
        for (int p = 0; p < 4; p++)
        {
            double stride = phase + (p is 1 or 2 ? Math.PI : 0);
            int px = pawBaseX[p] + (int)Math.Round(Math.Sin(stride) * (lying ? .7 : 1.5));
            int py = bodyY + bh - 2 + (int)Math.Round(.5 - .5 * Math.Cos(stride));
            if (lying) py = bodyY + bh - 1;
            if (p >= 2 && pose != CatPose.Run)
            {
                px += (int)Math.Round(1.5 + 1.5 * Math.Cos(stride));
                py -= (int)Math.Round(.5 + .5 * Math.Cos(stride));
            }
            int root = Math.Clamp(px, 8, 20);
            Rect(Math.Min(root, px), py - 2, 4 + Math.Abs(root - px), 3, 'K');
            Rect(px, py - 1, 4, 4, 'K');
            Rect(Math.Min(root, px) + 1, py - 1, 2 + Math.Abs(root - px), 1, 'D');
            Rect(px + 1, py, 2, 2, p % 2 == 0 ? 'D' : 'G');
        }

        // 4. Iconic pixel gray cat head overlapping the right side of the Pop-Tart.
        int hx = 17 + (int)Math.Round(Math.Sin(phase) * .75);
        int hy = bodyY + (lying ? 5 : 4 + (int)Math.Round(Math.Cos(phase) * .75));
        // Pointed pixel ears.
        Rect(hx + 1, hy - 2, 3, 4, 'K');
        Rect(hx + 2, hy - 1, 2, 3, 'G');
        Rect(hx + 3, hy, 2, 2, 'K');
        Put(hx + 3, hy, 'G');

        Rect(hx + 10, hy - 2, 3, 4, 'K');
        Rect(hx + 10, hy - 1, 2, 3, 'G');
        Rect(hx + 9, hy, 2, 2, 'K');
        Put(hx + 10, hy, 'G');

        // Head rounded outline & gray fill.
        Rect(hx + 1, hy + 1, 13, 9, 'K');
        Rect(hx, hy + 2, 15, 7, 'K');
        Rect(hx + 2, hy + 2, 11, 7, 'G');
        Rect(hx + 1, hy + 3, 13, 5, 'G');
        // Connect ears smoothly into head fill.
        Rect(hx + 2, hy, 2, 2, 'G');
        Rect(hx + 10, hy, 2, 2, 'G');

        Rect(hx + 2, hy - 1, 1, 2, 'B');
        Rect(hx + 11, hy - 1, 1, 2, 'B');
        Rect(hx + 2, hy + 8, 11, 1, 'D');
        for (int x = 5; x <= 9; x += 2)
            Rect(hx + x, hy + 2, 1, x == 7 ? 2 : 1, 'D');

        // Eyes (shiny black squares normally, happy curved '^ ^' when lying down playing!).
        if (lying || (pose == CatPose.Play && frame == 10))
        {
            Put(hx + 3, hy + 5, 'K'); Put(hx + 4, hy + 4, 'K'); Put(hx + 5, hy + 5, 'K');
            Put(hx + 9, hy + 5, 'K'); Put(hx + 10, hy + 4, 'K'); Put(hx + 11, hy + 5, 'K');
        }
        else
        {
            Rect(hx + 3, hy + 4, 2, 2, 'K'); Put(hx + 3, hy + 4, 'W');
            Rect(hx + 10, hy + 4, 2, 2, 'K'); Put(hx + 10, hy + 4, 'W');
        }

        // Tiny nose, blush cheeks, and classic ':3' pixel mouth.
        Put(hx + 7, hy + 5, 'K');
        Rect(hx + 1, hy + 6, 2, 2, 'B');
        Rect(hx + 12, hy + 6, 2, 2, 'B');
        Put(hx + 4, hy + 6, 'K'); Put(hx + 7, hy + 6, 'K'); Put(hx + 10, hy + 6, 'K');
        Rect(hx + 4, hy + 7, 7, 1, 'K');

        // Convert char grid to crisp BGRA bitmap.
        var pixels = new byte[w * h * 4];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Color c = grid[y][x] switch
                {
                    'K' => Color.FromRgb(18, 18, 24),
                    'C' => Color.FromRgb(255, 204, 153),
                    'P' => Color.FromRgb(255, 143, 209),
                    'S' => Color.FromRgb(255, 51, 153),
                    'G' => Color.FromRgb(168, 178, 201),
                    'H' => Color.FromRgb(255, 214, 239),
                    'L' => Color.FromRgb(239, 242, 255),
                    'D' => Color.FromRgb(105, 116, 146),
                    'W' => Colors.White,
                    'B' => Color.FromRgb(255, 153, 153),
                    _ => Colors.Transparent
                };
                int idx = (y * w + x) * 4;
                pixels[idx] = c.B;
                pixels[idx + 1] = c.G;
                pixels[idx + 2] = c.R;
                pixels[idx + 3] = c.A;
            }
        }

        var bmp = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, pixels, w * 4);
        bmp.Freeze();
        return bmp;
    }
}
