using System.IO;
using WhatsAppAudioTranscriber.Core;

namespace WhatsAppAudioTranscriber.Windows;

public sealed class WhatsAppAudioExporter(
    IWhatsAppWindowGuard guard,
    IUiAutomationDriver ui,
    IFileWaiter fileWaiter) : IAudioExporter
{
    public async Task<string> ExportUnderPointerAsync(string destinationPath, CancellationToken ct)
    {
        var target = guard.ValidateWindowUnderPointer();
        ui.OpenContextMenu(target.ScreenPoint);

        var invoked = await ui.InvokeMenuItemAsync(
            target.ProcessId,
            "Salvar como",
            TimeSpan.FromSeconds(2),
            ct);

        if (!invoked)
        {
            ui.PressEscape();
            throw new UserFacingException("Posicione o mouse sobre um audio e tente novamente.");
        }

        await ui.CompleteSaveDialogAsync(destinationPath, TimeSpan.FromSeconds(5), ct);
        if (!await fileWaiter.WaitForStableFileAsync(destinationPath, TimeSpan.FromSeconds(15), ct))
            throw new UserFacingException("Nao foi possivel obter o arquivo do audio.");

        return destinationPath;
    }
}

public sealed class StableFileWaiter : IFileWaiter
{
    public async Task<bool> WaitForStableFileAsync(string path, TimeSpan timeout, CancellationToken ct)
    {
        var deadline = DateTime.UtcNow + timeout;
        long? previousSize = null;

        while (DateTime.UtcNow < deadline)
        {
            ct.ThrowIfCancellationRequested();
            if (File.Exists(path))
            {
                var size = new FileInfo(path).Length;
                if (size > 0 && previousSize == size) return true;
                previousSize = size;
            }

            await Task.Delay(150, ct);
        }

        return false;
    }
}
