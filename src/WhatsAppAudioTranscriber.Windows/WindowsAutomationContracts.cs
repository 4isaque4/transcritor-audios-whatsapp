namespace WhatsAppAudioTranscriber.Windows;

public sealed record ScreenPoint(int X, int Y);

public sealed record ScreenRectangle(int X, int Y, int Width, int Height);

public sealed record RecognizedScreenText(string Text, ScreenRectangle Bounds);

public sealed record ForegroundWindowInfo(
    nint Hwnd,
    string ProcessName,
    string Title);

public sealed record WindowIdentity(
    nint Hwnd,
    int ProcessId,
    ScreenPoint ScreenPoint,
    string ProcessName,
    string ExecutablePath);

public interface IWindowProbe
{
    WindowIdentity GetWindowUnderPointer();
}

public interface IWhatsAppWindowGuard
{
    WindowIdentity ValidateWindowUnderPointer();
}

public interface IUiAutomationDriver
{
    void OpenContextMenu(ScreenPoint point);
    Task<bool> InvokeMenuItemAsync(int processId, string name, TimeSpan timeout, CancellationToken ct);
    Task CompleteSaveDialogAsync(string destinationPath, TimeSpan timeout, CancellationToken ct);
    void PressEscape();
}

public interface IFileWaiter
{
    Task<bool> WaitForStableFileAsync(string path, TimeSpan timeout, CancellationToken ct);
}

public interface IScreenTextReader
{
    Task<IReadOnlyList<RecognizedScreenText>> ReadAsync(
        ScreenRectangle region,
        CancellationToken ct);
}

public interface IPointerInput
{
    void LeftClick(ScreenPoint point);
}

public interface IForegroundWindowProbe
{
    ForegroundWindowInfo? GetForegroundWindow();
}

public interface IKeyboardInput
{
    void SelectAll();
    void TypeText(string text);
    void PressEnter();
}
