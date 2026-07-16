using WhatsAppAudioTranscriber.Windows;

namespace WhatsAppAudioTranscriber.Windows.Tests;

public sealed class SaveDialogKeyboardCompleterTests
{
    [Fact]
    public void TryComplete_Enters_The_Path_Only_In_The_Windows_Save_Picker()
    {
        var keyboard = new FakeKeyboardInput();
        var sut = new SaveDialogKeyboardCompleter(
            new FakeForegroundWindowProbe(
                new ForegroundWindowInfo(10, "PickerHost", "Salvar como")),
            keyboard);

        var completed = sut.TryComplete("C:\\Temp\\audio.ogg");

        Assert.True(completed);
        Assert.Equal(
            ["SelectAll", "Text:C:\\Temp\\audio.ogg", "Enter"],
            keyboard.Actions);
    }

    [Fact]
    public void TryComplete_Does_Not_Type_When_Another_Window_Is_In_Front()
    {
        var keyboard = new FakeKeyboardInput();
        var sut = new SaveDialogKeyboardCompleter(
            new FakeForegroundWindowProbe(
                new ForegroundWindowInfo(20, "WhatsApp.Root", "WhatsApp")),
            keyboard);

        var completed = sut.TryComplete("C:\\Temp\\audio.ogg");

        Assert.False(completed);
        Assert.Empty(keyboard.Actions);
    }

    private sealed class FakeForegroundWindowProbe(ForegroundWindowInfo? window)
        : IForegroundWindowProbe
    {
        public ForegroundWindowInfo? GetForegroundWindow() => window;
    }

    private sealed class FakeKeyboardInput : IKeyboardInput
    {
        public List<string> Actions { get; } = [];
        public void SelectAll() => Actions.Add("SelectAll");
        public void TypeText(string text) => Actions.Add($"Text:{text}");
        public void PressEnter() => Actions.Add("Enter");
    }
}
