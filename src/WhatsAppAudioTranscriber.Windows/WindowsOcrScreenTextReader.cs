using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;

namespace WhatsAppAudioTranscriber.Windows;

public sealed class WindowsOcrScreenTextReader : IScreenTextReader
{
    public async Task<IReadOnlyList<RecognizedScreenText>> ReadAsync(
        ScreenRectangle region,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (region.Width <= 0 || region.Height <= 0) return [];

        using var screenshot = new Bitmap(
            region.Width,
            region.Height,
            PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(screenshot))
        {
            graphics.CopyFromScreen(
                region.X,
                region.Y,
                0,
                0,
                screenshot.Size,
                CopyPixelOperation.SourceCopy);
        }

        using var encoded = new MemoryStream();
        screenshot.Save(encoded, ImageFormat.Png);
        using var randomAccess = new InMemoryRandomAccessStream();
        using (var writer = new DataWriter(randomAccess))
        {
            writer.WriteBytes(encoded.ToArray());
            await writer.StoreAsync();
            await writer.FlushAsync();
            writer.DetachStream();
        }

        randomAccess.Seek(0);
        var decoder = await BitmapDecoder.CreateAsync(randomAccess);
        using var softwareBitmap = await decoder.GetSoftwareBitmapAsync();
        var engine = OcrEngine.TryCreateFromUserProfileLanguages();
        if (engine is null) return [];

        var result = await engine.RecognizeAsync(softwareBitmap);
        ct.ThrowIfCancellationRequested();

        return result.Lines
            .Select(line => ToScreenText(line, region))
            .Where(line => line is not null)
            .Cast<RecognizedScreenText>()
            .ToArray();
    }

    private static RecognizedScreenText? ToScreenText(OcrLine line, ScreenRectangle region)
    {
        if (line.Words.Count == 0) return null;

        var left = line.Words.Min(word => word.BoundingRect.X);
        var top = line.Words.Min(word => word.BoundingRect.Y);
        var right = line.Words.Max(word => word.BoundingRect.X + word.BoundingRect.Width);
        var bottom = line.Words.Max(word => word.BoundingRect.Y + word.BoundingRect.Height);

        return new RecognizedScreenText(
            line.Text,
            new ScreenRectangle(
                region.X + (int)Math.Floor(left),
                region.Y + (int)Math.Floor(top),
                (int)Math.Ceiling(right - left),
                (int)Math.Ceiling(bottom - top)));
    }
}
