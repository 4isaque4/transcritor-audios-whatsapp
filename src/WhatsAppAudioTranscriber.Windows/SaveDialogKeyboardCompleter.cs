namespace WhatsAppAudioTranscriber.Windows;

public sealed class SaveDialogKeyboardCompleter(
    IForegroundWindowProbe foregroundWindowProbe,
    IKeyboardInput keyboardInput)
{
    public bool TryComplete(string destinationPath)
    {
        var window = foregroundWindowProbe.GetForegroundWindow();
        if (window is null || !IsWindowsSavePicker(window)) return false;

        keyboardInput.SelectAll();
        keyboardInput.TypeText(destinationPath);
        keyboardInput.PressEnter();
        return true;
    }

    private static bool IsWindowsSavePicker(ForegroundWindowInfo window)
        => window.ProcessName.Equals("PickerHost", StringComparison.OrdinalIgnoreCase)
            && (window.Title.Equals("Salvar como", StringComparison.OrdinalIgnoreCase)
                || window.Title.Equals("Save As", StringComparison.OrdinalIgnoreCase));
}
