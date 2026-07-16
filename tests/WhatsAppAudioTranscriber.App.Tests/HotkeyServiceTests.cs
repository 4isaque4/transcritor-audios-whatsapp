using WhatsAppAudioTranscriber.App;
using WhatsAppAudioTranscriber.Core;

namespace WhatsAppAudioTranscriber.App.Tests;

public sealed class HotkeyServiceTests
{
    [Fact]
    public void Register_Reports_When_The_Hotkey_Is_Already_In_Use()
    {
        var sut = new HotkeyService(new FakeHotkeyNative(registerResult: false));

        var error = Assert.Throws<UserFacingException>(() => sut.Register(123, () => { }));

        Assert.Equal("O atalho Ctrl+Alt+T ja esta sendo usado por outro programa.", error.Message);
    }

    [Fact]
    public void HandleMessage_Invokes_Callback_Only_For_Registered_Hotkey()
    {
        var count = 0;
        var sut = new HotkeyService(new FakeHotkeyNative(registerResult: true));
        sut.Register(123, () => count++);

        sut.HandleMessage(HotkeyService.WmHotkey, HotkeyService.HotkeyId);
        sut.HandleMessage(HotkeyService.WmHotkey, 99);

        Assert.Equal(1, count);
    }

    [Fact]
    public void Dispose_Unregisters_The_Hotkey()
    {
        var native = new FakeHotkeyNative(registerResult: true);
        var sut = new HotkeyService(native);
        sut.Register(123, () => { });

        sut.Dispose();

        Assert.Equal((123, HotkeyService.HotkeyId), native.Unregistered);
    }

    private sealed class FakeHotkeyNative(bool registerResult) : IHotkeyNative
    {
        public (nint Hwnd, int Id)? Unregistered { get; private set; }
        public bool Register(nint hwnd, int id, uint modifiers, uint virtualKey) => registerResult;
        public bool Unregister(nint hwnd, int id)
        {
            Unregistered = (hwnd, id);
            return true;
        }
    }
}
