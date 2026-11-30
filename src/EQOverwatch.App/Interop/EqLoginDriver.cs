using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using EQOverwatch.Core.Accounts;

namespace EQOverwatch.App.Interop;

/// <summary>
/// Starts the EverQuest client for a login and presses keys in its window, the way a keyboard does (scan codes). Keys are only sent
/// while that window is in front.
/// </summary>
public sealed class EqLoginDriver : ILoginDriver
{
    private static readonly TimeSpan WindowWait = TimeSpan.FromSeconds(60);
    private Process? _game;

    public async Task<bool> StartGameAsync(string eqFolder, CancellationToken cancellation)
    {
        try
        {
            _game = Process.Start(new ProcessStartInfo(Path.Combine(eqFolder, "eqgame.exe"), "patchme")
            {
                WorkingDirectory = eqFolder,
                UseShellExecute = false,
            });
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or IOException)
        {
            return false;
        }

        if (_game is null)
        {
            return false;
        }

        DateTime until = DateTime.UtcNow + WindowWait;
        while (DateTime.UtcNow < until)
        {
            await Task.Delay(500, cancellation);
            _game.Refresh();
            if (_game.HasExited)
            {
                return false;
            }

            if (_game.MainWindowHandle != IntPtr.Zero)
            {
                return true;
            }
        }

        return false;
    }

    public bool IsRunning()
    {
        try
        {
            return _game is { HasExited: false };
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    private IntPtr Window()
    {
        if (!IsRunning())
        {
            return IntPtr.Zero;
        }

        _game!.Refresh();
        return _game.MainWindowHandle;
    }

    public bool IsInFront()
    {
        IntPtr window = Window();
        return window != IntPtr.Zero && GetForegroundWindow() == window && !IsIconic(window);
    }

    public bool BringToFront()
    {
        IntPtr window = Window();
        if (window == IntPtr.Zero)
        {
            return false;
        }

        if (IsIconic(window))
        {
            ShowWindow(window, SW_RESTORE);
        }

        SetForegroundWindow(window);
        Thread.Sleep(300);
        return IsInFront();
    }

    public bool Type(string text)
    {
        var keys = new List<(ushort Vk, bool Shift)>();
        foreach (char c in text)
        {
            short scan = VkKeyScan(c);
            if (scan == -1 || (scan & 0x0600) != 0)
            {
                return false; // not on this keyboard, or needs Ctrl/Alt
            }

            keys.Add(((ushort)(scan & 0xFF), (scan & 0x0100) != 0));
        }

        foreach ((ushort vk, bool shift) in keys)
        {
            if (!IsInFront())
            {
                return false;
            }

            if (shift)
            {
                Send(VK_SHIFT, up: false);
            }

            Send(vk, up: false);
            Thread.Sleep(15);
            Send(vk, up: true);
            if (shift)
            {
                Send(VK_SHIFT, up: true);
            }

            Thread.Sleep(25);
        }

        return true;
    }

    public void PressEnter()
    {
        if (!IsInFront())
        {
            return;
        }

        Send(VK_RETURN, up: false);
        Thread.Sleep(20);
        Send(VK_RETURN, up: true);
    }

    private static void Send(ushort vk, bool up)
    {
        var input = new INPUT
        {
            type = INPUT_KEYBOARD,
            U = new InputUnion
            {
                ki = new KEYBDINPUT
                {
                    wScan = (ushort)MapVirtualKey(vk, 0),
                    dwFlags = KEYEVENTF_SCANCODE | (up ? KEYEVENTF_KEYUP : 0),
                },
            },
        };
        SendInput(1, new[] { input }, Marshal.SizeOf<INPUT>());
    }

    private const ushort VK_SHIFT = 0x10;
    private const ushort VK_RETURN = 0x0D;
    private const int SW_RESTORE = 9;
    private const uint INPUT_KEYBOARD = 1;
    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const uint KEYEVENTF_SCANCODE = 0x0008;

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public UIntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public UIntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)]
        public MOUSEINPUT mi;

        [FieldOffset(0)]
        public KEYBDINPUT ki;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public InputUnion U;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [DllImport("user32.dll")]
    private static extern uint MapVirtualKey(uint uCode, uint uMapType);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern short VkKeyScan(char ch);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsIconic(IntPtr hWnd);
}
