using System.Diagnostics;
using System.Text;

namespace WhatsAppAudioTranscriber.Windows;

public sealed class ForegroundWindowProbe : IForegroundWindowProbe
{
    public ForegroundWindowInfo? GetForegroundWindow()
    {
        var hwnd = NativeMethods.GetForegroundWindow();
        if (hwnd == nint.Zero) return null;

        _ = NativeMethods.GetWindowThreadProcessId(hwnd, out var processId);
        if (processId == 0) return null;

        string processName;
        try
        {
            processName = Process.GetProcessById((int)processId).ProcessName;
        }
        catch (ArgumentException)
        {
            return null;
        }

        var length = NativeMethods.GetWindowTextLength(hwnd);
        var title = new StringBuilder(length + 1);
        _ = NativeMethods.GetWindowText(hwnd, title, title.Capacity);
        return new ForegroundWindowInfo(hwnd, processName, title.ToString());
    }
}
