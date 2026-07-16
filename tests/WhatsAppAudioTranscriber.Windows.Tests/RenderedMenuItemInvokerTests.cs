using WhatsAppAudioTranscriber.Windows;

namespace WhatsAppAudioTranscriber.Windows.Tests;

public sealed class RenderedMenuItemInvokerTests
{
    [Fact]
    public async Task InvokeAsync_Clicks_The_Exact_Recognized_Menu_Label()
    {
        var reader = new FakeScreenTextReader(
        [
            new("Salvar como...", new ScreenRectangle(100, 100, 120, 30)),
            new("Salvar como", new ScreenRectangle(320, 500, 140, 34))
        ]);
        var pointer = new FakePointerInput();
        var sut = new RenderedMenuItemInvoker(reader, pointer);

        var invoked = await sut.InvokeAsync(
            new ScreenPoint(300, 300),
            "Salvar como",
            TimeSpan.FromMilliseconds(50),
            CancellationToken.None);

        Assert.True(invoked);
        Assert.Equal(new ScreenPoint(390, 517), pointer.ClickedPoint);
    }

    [Fact]
    public async Task InvokeAsync_Does_Not_Click_A_Similar_Label()
    {
        var reader = new FakeScreenTextReader(
        [
            new("Salvar como...", new ScreenRectangle(100, 100, 120, 30))
        ]);
        var pointer = new FakePointerInput();
        var sut = new RenderedMenuItemInvoker(reader, pointer);

        var invoked = await sut.InvokeAsync(
            new ScreenPoint(300, 300),
            "Salvar como",
            TimeSpan.FromMilliseconds(1),
            CancellationToken.None);

        Assert.False(invoked);
        Assert.Null(pointer.ClickedPoint);
    }

    private sealed class FakeScreenTextReader(IReadOnlyList<RecognizedScreenText> lines) : IScreenTextReader
    {
        public Task<IReadOnlyList<RecognizedScreenText>> ReadAsync(
            ScreenRectangle region,
            CancellationToken ct) => Task.FromResult(lines);
    }

    private sealed class FakePointerInput : IPointerInput
    {
        public ScreenPoint? ClickedPoint { get; private set; }
        public void LeftClick(ScreenPoint point) => ClickedPoint = point;
    }
}
