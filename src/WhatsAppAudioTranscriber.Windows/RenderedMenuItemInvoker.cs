namespace WhatsAppAudioTranscriber.Windows;

public sealed class RenderedMenuItemInvoker(
    IScreenTextReader textReader,
    IPointerInput pointerInput)
{
    private const int HorizontalSearchRadius = 360;

    public async Task<bool> InvokeAsync(
        ScreenPoint anchor,
        string exactLabel,
        TimeSpan timeout,
        CancellationToken ct)
    {
        var region = GetSearchRegion(anchor);
        var deadline = DateTime.UtcNow + timeout;

        do
        {
            ct.ThrowIfCancellationRequested();
            var lines = await textReader.ReadAsync(region, ct);
            var match = lines
                .Where(line => string.Equals(
                    line.Text.Trim(),
                    exactLabel,
                    StringComparison.OrdinalIgnoreCase))
                .Where(line => line.Bounds.Width is >= 40 and <= 260)
                .Where(line => line.Bounds.Height is >= 8 and <= 70)
                .OrderBy(line => DistanceSquared(anchor, Center(line.Bounds)))
                .FirstOrDefault();

            if (match is not null)
            {
                pointerInput.LeftClick(Center(match.Bounds));
                return true;
            }

            if (DateTime.UtcNow < deadline)
            {
                await Task.Delay(100, ct);
            }
        }
        while (DateTime.UtcNow < deadline);

        return false;
    }

    private static ScreenRectangle GetSearchRegion(ScreenPoint anchor)
    {
        var virtualLeft = NativeMethods.GetSystemMetrics(NativeMethods.SmXVirtualScreen);
        var virtualTop = NativeMethods.GetSystemMetrics(NativeMethods.SmYVirtualScreen);
        var virtualWidth = NativeMethods.GetSystemMetrics(NativeMethods.SmCxVirtualScreen);
        var virtualHeight = NativeMethods.GetSystemMetrics(NativeMethods.SmCyVirtualScreen);
        var virtualRight = virtualLeft + virtualWidth;

        var left = Math.Max(virtualLeft, anchor.X - HorizontalSearchRadius);
        var right = Math.Min(virtualRight, anchor.X + HorizontalSearchRadius);
        return new ScreenRectangle(left, virtualTop, right - left, virtualHeight);
    }

    private static ScreenPoint Center(ScreenRectangle rectangle)
        => new(
            rectangle.X + rectangle.Width / 2,
            rectangle.Y + rectangle.Height / 2);

    private static long DistanceSquared(ScreenPoint left, ScreenPoint right)
    {
        var x = (long)left.X - right.X;
        var y = (long)left.Y - right.Y;
        return x * x + y * y;
    }
}
