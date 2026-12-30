using System.IO;
using System.IO.Compression;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using static MeoCursor.CatSheet;

namespace MeoCursor;

internal sealed class CatFrames
{
    private readonly byte[] packed;
    private readonly (int Start, int Length)[] index = new (int, int)[Rows * Directions];
    private readonly WriteableBitmap frame = new(Cell, Cell, 96, 96, PixelFormats.Pbgra32, null);
    private readonly byte[] pixels = new byte[Cell * Cell * 4];
    private int column = -1;
    private int row = -1;

    public CatFrames(string cat)
    {
        var uri = new Uri($"pack://application:,,,/MeoCursor;component/Assets/{cat}.frames");
        using var stream = Application.GetResourceStream(uri).Stream;
        packed = new byte[checked((int)stream.Length)];
        stream.ReadExactly(packed);
        int offset = 0;
        for (int i = 0; i < index.Length; i++)
        {
            int length = BitConverter.ToInt32(packed, offset);
            offset += sizeof(int);
            index[i] = (offset, length);
            offset += length;
        }
        Image = new ImageBrush(frame);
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
        var (start, length) = index[row * Directions + column];
        if (!BrotliDecoder.TryDecompress(packed.AsSpan(start, length), pixels, out int written)
            || written != pixels.Length)
            throw new InvalidDataException("Invalid cat animation frame.");
        frame.WritePixels(new Int32Rect(0, 0, Cell, Cell), pixels, Cell * 4, 0);
    }
}
