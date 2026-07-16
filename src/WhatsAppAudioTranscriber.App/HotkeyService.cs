using System.Runtime.InteropServices;
using WhatsAppAudioTranscriber.Core;

namespace WhatsAppAudioTranscriber.App;

public interface IHotkeyNative
{
    bool Register(nint hwnd, int id, uint modifiers, uint virtualKey);
    bool Unregister(nint hwnd, int id);
}

public sealed class Win32HotkeyNative : IHotkeyNative
{
    public bool Register(nint hwnd, int id, uint modifiers, uint virtualKey)
        => RegisterHotKey(hwnd, id, modifiers, virtualKey);

    public bool Unregister(nint hwnd, int id) => UnregisterHotKey(hwnd, id);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(nint hwnd, int id, uint modifiers, uint virtualKey);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(nint hwnd, int id);
}

public sealed class HotkeyService(IHotkeyNative native) : IDisposable
{
    public const int WmHotkey = 0x0312;
    public const int HotkeyId = 0x5741;
    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;
    private const uint ModNoRepeat = 0x4000;
    private const uint VirtualKeyT = 0x54;

    private nint hwnd;
    private Action? callback;

    public void Register(nint windowHandle, Action action)
    {
        if (!native.Register(windowHandle, HotkeyId, ModControl | ModAlt | ModNoRepeat, VirtualKeyT))
            throw new UserFacingException("O atalho Ctrl+Alt+T ja esta sendo usado por outro programa.");

        hwnd = windowHandle;
        callback = action;
    }

    public void HandleMessage(int message, nint wParam)
    {
        if (message == WmHotkey && wParam == HotkeyId) callback?.Invoke();
    }

    public void Dispose()
    {
        if (hwnd != nint.Zero) _ = native.Unregister(hwnd, HotkeyId);
        hwnd = nint.Zero;
        callback = null;
    }
}
