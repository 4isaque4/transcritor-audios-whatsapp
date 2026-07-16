using System.ComponentModel;
using System.Runtime.InteropServices;

namespace WhatsAppAudioTranscriber.Windows;

public sealed class KeyboardInput : IKeyboardInput
{
    public void SelectAll()
    {
        SendVirtualKey(NativeMethods.VirtualKeyControl, keyUp: false);
        SendVirtualKey(NativeMethods.VirtualKeyA, keyUp: false);
        SendVirtualKey(NativeMethods.VirtualKeyA, keyUp: true);
        SendVirtualKey(NativeMethods.VirtualKeyControl, keyUp: true);
    }

    public void TypeText(string text)
    {
        foreach (var character in text)
        {
            SendUnicode(character, keyUp: false);
            SendUnicode(character, keyUp: true);
        }
    }

    public void PressEnter()
    {
        SendVirtualKey(NativeMethods.VirtualKeyEnter, keyUp: false);
        SendVirtualKey(NativeMethods.VirtualKeyEnter, keyUp: true);
    }

    private static void SendVirtualKey(ushort virtualKey, bool keyUp)
        => Send(new NativeMethods.KeyboardInput
        {
            VirtualKey = virtualKey,
            Flags = keyUp ? NativeMethods.KeyEventKeyUp : 0
        });

    private static void SendUnicode(char character, bool keyUp)
        => Send(new NativeMethods.KeyboardInput
        {
            ScanCode = character,
            Flags = NativeMethods.KeyEventUnicode
                | (keyUp ? NativeMethods.KeyEventKeyUp : 0)
        });

    private static void Send(NativeMethods.KeyboardInput keyboardInput)
    {
        var input = new NativeMethods.Input
        {
            Type = NativeMethods.InputKeyboard,
            Union = new NativeMethods.InputUnion { Keyboard = keyboardInput }
        };

        if (NativeMethods.SendInput(1, [input], Marshal.SizeOf<NativeMethods.Input>()) != 1)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }
}
