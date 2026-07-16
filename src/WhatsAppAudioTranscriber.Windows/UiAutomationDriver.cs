using System.Windows.Automation;
using WhatsAppAudioTranscriber.Core;

namespace WhatsAppAudioTranscriber.Windows;

public sealed class UiAutomationDriver : IUiAutomationDriver
{
    private readonly RenderedMenuItemInvoker renderedMenuInvoker = new(
        new WindowsOcrScreenTextReader(),
        new PointerInput());
    private readonly SaveDialogKeyboardCompleter saveDialogKeyboardCompleter = new(
        new ForegroundWindowProbe(),
        new KeyboardInput());
    private ScreenPoint? contextMenuAnchor;

    public void OpenContextMenu(ScreenPoint point)
    {
        contextMenuAnchor = point;
        _ = NativeMethods.SetCursorPos(point.X, point.Y);
        NativeMethods.mouse_event(NativeMethods.MouseEventRightDown, 0, 0, 0, 0);
        NativeMethods.mouse_event(NativeMethods.MouseEventRightUp, 0, 0, 0, 0);
    }

    public async Task<bool> InvokeMenuItemAsync(
        int processId,
        string name,
        TimeSpan timeout,
        CancellationToken ct)
    {
        var deadline = DateTime.UtcNow + timeout;
        var condition = new AndCondition(
            new PropertyCondition(AutomationElement.ProcessIdProperty, processId),
            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.MenuItem),
            new PropertyCondition(AutomationElement.NameProperty, name));

        while (DateTime.UtcNow < deadline)
        {
            ct.ThrowIfCancellationRequested();
            var item = AutomationElement.RootElement.FindFirst(TreeScope.Descendants, condition);
            if (item?.TryGetCurrentPattern(InvokePattern.Pattern, out var pattern) == true)
            {
                ((InvokePattern)pattern).Invoke();
                return true;
            }

            await Task.Delay(100, ct);
        }

        if (contextMenuAnchor is null) return false;

        PressKey(NativeMethods.VirtualKeyEnd);
        await Task.Delay(150, ct);
        return await renderedMenuInvoker.InvokeAsync(
                contextMenuAnchor,
                name,
                TimeSpan.FromSeconds(2),
                ct);
    }

    public async Task CompleteSaveDialogAsync(
        string destinationPath,
        TimeSpan timeout,
        CancellationToken ct)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            ct.ThrowIfCancellationRequested();
            if (saveDialogKeyboardCompleter.TryComplete(destinationPath)) return;
            var dialog = FindSaveDialog();
            if (dialog is not null && TryCompleteDialog(dialog, destinationPath)) return;
            await Task.Delay(100, ct);
        }

        PressEscape();
        throw new UserFacingException("A janela para salvar o audio nao foi encontrada.");
    }

    public void PressEscape()
    {
        PressKey(NativeMethods.VirtualKeyEscape);
    }

    private static void PressKey(byte virtualKey)
    {
        NativeMethods.keybd_event(virtualKey, 0, 0, 0);
        NativeMethods.keybd_event(virtualKey, 0, NativeMethods.KeyEventKeyUp, 0);
    }

    private static AutomationElement? FindSaveDialog()
    {
        var windows = AutomationElement.RootElement.FindAll(
            TreeScope.Children,
            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Window));

        return windows.Cast<AutomationElement>().FirstOrDefault(element =>
        {
            var name = element.Current.Name;
            return name.Equals("Salvar como", StringComparison.OrdinalIgnoreCase)
                || name.Equals("Save As", StringComparison.OrdinalIgnoreCase);
        });
    }

    private static bool TryCompleteDialog(AutomationElement dialog, string destinationPath)
    {
        var edit = dialog.FindFirst(
            TreeScope.Descendants,
            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit));
        if (edit?.TryGetCurrentPattern(ValuePattern.Pattern, out var valuePattern) != true) return false;

        var saveButton = FindNamedButton(dialog, "Salvar") ?? FindNamedButton(dialog, "Save");
        if (saveButton?.TryGetCurrentPattern(InvokePattern.Pattern, out var invokePattern) != true) return false;

        ((ValuePattern)valuePattern).SetValue(destinationPath);
        ((InvokePattern)invokePattern).Invoke();
        return true;
    }

    private static AutomationElement? FindNamedButton(AutomationElement root, string name)
        => root.FindFirst(
            TreeScope.Descendants,
            new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button),
                new PropertyCondition(AutomationElement.NameProperty, name)));
}
