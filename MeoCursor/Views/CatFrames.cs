using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using static MeoCursor.CatSheet;

namespace MeoCursor;

internal sealed class CatFrames
{
    private readonly BitmapSource sheet;
    private readonly WriteableBitmap frame = new(Cell, Cell, 96, 96, PixelFormats.Pbgra32, null);
    private readonly byte[] pixels = new byte[Cell * Cell * 4];
    private int column = -1;
    private int row = -1;

    public CatFrames(string cat)
    {
        sheet = Load(cat);
        Image = new ImageBrush(frame);
    }

    private static BitmapSource Load(string cat)
    {
        var uri = new Uri($"pack://application:,,,/MeoCursor;component/Assets/{cat}.png");
        using var stream = Application.GetResourceStream(uri).Stream;
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnDemand);
        // Decode once. Only the selected 96px square goes to the compositor.
        var converted = new FormatConvertedBitmap(decoder.Frames[0], PixelFormats.Pbgra32, null, 0);
        var bitmap = new CachedBitmap(converted, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        bitmap.Freeze();
        return bitmap;
    }

    public Brush Image { get; }

    public void Show(double angle, double cycle, CatPose pose, double recline)
    {
        const double degrees = 360d / Directions;
        int nextColumn = column;
        if (column < 0 || Math.Abs(Math.IEEERemainder(angle - column * degrees, 360)) > degrees * .63)
            nextColumn = ((int)Math.Round(angle / degrees) % Directions + Directions) % Directions;

        int level = (int)Math.Round(recline * (Transition + 1));
        int nextRow = level switch
        {
            > 0 and <= Transition => Run + Play + Lie + level - 1,
            > Transition => Run + Play + (pose == CatPose.LiePlay ? (int)(cycle * Lie) % Lie : 0),
            _ when pose == CatPose.Play => Run + (int)(cycle * Play) % Play,
            _ => (int)(cycle * Run) % Run
        };
        if (row == nextRow && column == nextColumn) return;
        row = nextRow;
        column = nextColumn;
        sheet.CopyPixels(new Int32Rect(column * Cell, row * Cell, Cell, Cell), pixels, Cell * 4, 0);
        frame.WritePixels(new Int32Rect(0, 0, Cell, Cell), pixels, Cell * 4, 0);
    }
}
