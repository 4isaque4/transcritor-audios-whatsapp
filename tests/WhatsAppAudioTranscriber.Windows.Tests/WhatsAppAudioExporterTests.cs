using WhatsAppAudioTranscriber.Core;
using WhatsAppAudioTranscriber.Windows;

namespace WhatsAppAudioTranscriber.Windows.Tests;

public sealed class WhatsAppAudioExporterTests
{
    [Fact]
    public async Task ExportUnderPointerAsync_Closes_Menu_When_Save_As_Is_Missing()
    {
        var ui = new FakeUiAutomationDriver { MenuItemAvailable = false };
        var sut = new WhatsAppAudioExporter(new ValidGuard(), ui, new FakeFileWaiter(true));

        var error = await Assert.ThrowsAsync<UserFacingException>(
            () => sut.ExportUnderPointerAsync("C:/temp/audio.ogg", CancellationToken.None));

        Assert.Equal("Posicione o mouse sobre um audio e tente novamente.", error.Message);
        Assert.True(ui.EscapePressed);
        Assert.False(ui.SaveDialogCompleted);
    }

    [Fact]
    public async Task ExportUnderPointerAsync_Completes_Save_And_Waits_For_Stable_File()
    {
        var ui = new FakeUiAutomationDriver { MenuItemAvailable = true };
        var waiter = new FakeFileWaiter(true);
        var sut = new WhatsAppAudioExporter(new ValidGuard(), ui, waiter);

        var result = await sut.ExportUnderPointerAsync("C:/temp/audio.ogg", CancellationToken.None);

        Assert.Equal("C:/temp/audio.ogg", result);
        Assert.Equal("C:/temp/audio.ogg", ui.SavedPath);
        Assert.Equal("C:/temp/audio.ogg", waiter.Path);
    }

    [Fact]
    public async Task ExportUnderPointerAsync_Reports_When_File_Does_Not_Appear()
    {
        var ui = new FakeUiAutomationDriver { MenuItemAvailable = true };
        var sut = new WhatsAppAudioExporter(new ValidGuard(), ui, new FakeFileWaiter(false));

        var error = await Assert.ThrowsAsync<UserFacingException>(
            () => sut.ExportUnderPointerAsync("C:/temp/audio.ogg", CancellationToken.None));

        Assert.Equal("Nao foi possivel obter o arquivo do audio.", error.Message);
    }

    private sealed class ValidGuard : IWhatsAppWindowGuard
    {
        public WindowIdentity ValidateWindowUnderPointer()
            => new(1, 2, new ScreenPoint(10, 20), "WhatsApp.Root", "official");
    }

    private sealed class FakeUiAutomationDriver : IUiAutomationDriver
    {
        public bool MenuItemAvailable { get; init; }
        public bool EscapePressed { get; private set; }
        public bool SaveDialogCompleted { get; private set; }
        public string? SavedPath { get; private set; }

        public void OpenContextMenu(ScreenPoint point) { }
        public Task<bool> InvokeMenuItemAsync(int processId, string name, TimeSpan timeout, CancellationToken ct)
            => Task.FromResult(MenuItemAvailable);
        public Task CompleteSaveDialogAsync(string destinationPath, TimeSpan timeout, CancellationToken ct)
        {
            SaveDialogCompleted = true;
            SavedPath = destinationPath;
            return Task.CompletedTask;
        }
        public void PressEscape() => EscapePressed = true;
    }

    private sealed class FakeFileWaiter(bool found) : IFileWaiter
    {
        public string? Path { get; private set; }
        public Task<bool> WaitForStableFileAsync(string path, TimeSpan timeout, CancellationToken ct)
        {
            Path = path;
            return Task.FromResult(found);
        }
    }
}
