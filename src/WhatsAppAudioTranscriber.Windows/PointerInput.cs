namespace WhatsAppAudioTranscriber.Windows;

public sealed class PointerInput : IPointerInput
{
    public void LeftClick(ScreenPoint point)
    {
        _ = NativeMethods.SetCursorPos(point.X, point.Y);
        NativeMethods.mouse_event(NativeMethods.MouseEventLeftDown, 0, 0, 0, 0);
        NativeMethods.mouse_event(NativeMethods.MouseEventLeftUp, 0, 0, 0, 0);
    }
}
