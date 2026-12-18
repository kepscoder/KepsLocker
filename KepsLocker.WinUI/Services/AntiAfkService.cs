using System.Runtime.InteropServices;

namespace KepsLocker.WinUI.Services;

public sealed class AntiAfkService : IDisposable
{
    private const uint WmKeyDown = 0x0100;
    private const uint WmKeyUp = 0x0101;
    private const uint InputKeyboard = 1;
    private const uint KeyeventfScancode = 0x0008;
    private const uint KeyeventfKeyup = 0x0002;

    private static readonly (ushort Vk, ushort Scan)[] Keys =
    [
        (0x57, 0x11), // W
        (0x41, 0x1E), // A
        (0x53, 0x1F), // S
        (0x44, 0x20), // D
        (0x20, 0x39)  // SPACE
    ];

    private CancellationTokenSource? _cts;
    private Task? _workerTask;
    public bool IsRunning => _cts is not null && !_cts.IsCancellationRequested;

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr FindWindowW(string? lpClassName, string lpWindowName);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool PostMessageW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public InputUnion U;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public MOUSEINPUT mi;
        [FieldOffset(0)] public KEYBDINPUT ki;
        [FieldOffset(0)] public HARDWAREINPUT hi;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HARDWAREINPUT
    {
        public uint uMsg;
        public ushort wParamL;
        public ushort wParamH;
    }

    public void Start()
    {
        if (IsRunning) return;
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        _workerTask = Task.Run(async () =>
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    var (vk, scan) = Keys[Random.Shared.Next(Keys.Length)];
                    var hwnd = FindWindowW(null, "VALORANT  ");
                    if (hwnd == IntPtr.Zero)
                        hwnd = FindWindowW(null, "VALORANT");

                    if (hwnd != IntPtr.Zero)
                    {
                        var lParamDown = (IntPtr)((scan << 16) | 0x00000001);
                        var lParamUp = (IntPtr)unchecked((int)((scan << 16) | 0xC0000001));
                        PostMessageW(hwnd, WmKeyDown, (IntPtr)vk, lParamDown);
                        await Task.Delay(Random.Shared.Next(60, 140), token).ConfigureAwait(false);
                        PostMessageW(hwnd, WmKeyUp, (IntPtr)vk, lParamUp);
                    }
                    else
                    {
                        SendKeyScan(scan, isKeyUp: false);
                        await Task.Delay(Random.Shared.Next(80, 220), token).ConfigureAwait(false);
                        SendKeyScan(scan, isKeyUp: true);
                    }

                    await Task.Delay(Random.Shared.Next(5000, 15000), token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch
                {
                    try { await Task.Delay(3000, token).ConfigureAwait(false); } catch { break; }
                }
            }
        }, token);
    }

    public void Stop()
    {
        if (_cts is null) return;
        try { _cts.Cancel(); } catch { }
        _cts.Dispose();
        _cts = null;
        _workerTask = null;
    }

    private static void SendKeyScan(ushort scanCode, bool isKeyUp)
    {
        var input = new INPUT
        {
            type = InputKeyboard,
            U = new InputUnion
            {
                ki = new KEYBDINPUT
                {
                    wVk = 0,
                    wScan = scanCode,
                    dwFlags = isKeyUp ? (KeyeventfScancode | KeyeventfKeyup) : KeyeventfScancode,
                    time = 0,
                    dwExtraInfo = IntPtr.Zero
                }
            }
        };
        SendInput(1, [input], Marshal.SizeOf<INPUT>());
    }

    public void Dispose() => Stop();
}
