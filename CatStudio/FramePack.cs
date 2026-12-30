using System.IO;
using System.IO.Compression;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using static MeoCursor.CatSheet;

static class FramePack
{
    public static void Encode(string cat)
    {
        string path = Path.GetFullPath("../MeoCursor/Assets/" + cat);
        var png = new BitmapImage(new Uri(path + ".png"));
        var sheet = new CachedBitmap(new FormatConvertedBitmap(png, PixelFormats.Pbgra32, null, 0),
            BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        var pixels = new byte[Cell * Cell * 4];
        var compressed = new byte[BrotliEncoder.GetMaxCompressedLength(pixels.Length)];
        var check = new byte[pixels.Length];
        using var output = new BinaryWriter(File.Create(path + ".frames"));
        for (int row = 0; row < Rows; row++)
        for (int col = 0; col < Directions; col++)
        {
            sheet.CopyPixels(new Int32Rect(col * Cell, row * Cell, Cell, Cell), pixels, Cell * 4, 0);
            if (!BrotliEncoder.TryCompress(pixels, compressed, out int n, 5, 16)
                || !BrotliDecoder.TryDecompress(compressed.AsSpan(0,n), check, out int size)
                || size != pixels.Length || !pixels.AsSpan().SequenceEqual(check))
                throw new InvalidDataException(cat);
            output.Write(n);
            output.Write(compressed, 0, n);
        }
        Console.WriteLine($"{cat}: verified {Rows * Directions} frames");
    }
}
