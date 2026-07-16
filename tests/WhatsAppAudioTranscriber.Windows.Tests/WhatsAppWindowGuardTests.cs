using WhatsAppAudioTranscriber.Core;
using WhatsAppAudioTranscriber.Windows;

namespace WhatsAppAudioTranscriber.Windows.Tests;

public sealed class WhatsAppWindowGuardTests
{
    [Theory]
    [InlineData("WhatsApp.Root", @"C:\Program Files\WindowsApps\5319275A.WhatsAppDesktop_2.2625.101.0_x64__cv1g1gvanyjgm\WhatsApp.Root.exe", true)]
    [InlineData("WhatsApp.Root.exe", @"C:\Program Files\WindowsApps\5319275A.WhatsAppDesktop_2.2625.101.0_x64__cv1g1gvanyjgm\WhatsApp.Root.exe", true)]
    [InlineData("notepad", @"C:\Windows\notepad.exe", false)]
    [InlineData("WhatsApp.Root", @"C:\Temp\WhatsApp.Root.exe", false)]
    public void IsOfficialWhatsApp_Requires_Process_And_Package(string process, string path, bool expected)
        => Assert.Equal(expected, WhatsAppWindowGuard.IsOfficialWhatsApp(process, path));

    [Fact]
    public void ValidateWindowUnderPointer_Rejects_A_Foreign_Process()
    {
        var probe = new FakeProbe(new WindowIdentity(1, 2, new ScreenPoint(10, 20), "notepad", @"C:\Windows\notepad.exe"));
        var sut = new WhatsAppWindowGuard(probe);

        var error = Assert.Throws<UserFacingException>(() => sut.ValidateWindowUnderPointer());

        Assert.Equal("Posicione o mouse sobre um audio no WhatsApp.", error.Message);
    }

    private sealed class FakeProbe(WindowIdentity identity) : IWindowProbe
    {
        public WindowIdentity GetWindowUnderPointer() => identity;
    }
}
