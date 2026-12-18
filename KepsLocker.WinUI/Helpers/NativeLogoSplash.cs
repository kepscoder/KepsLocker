using System.Diagnostics;
using System.Runtime.InteropServices;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace KepsLocker.WinUI.Helpers;

public static class NativeLogoSplash
{
    private const int WsPopup = unchecked((int)0x80000000);
    private const int WsExLayered = 0x00080000;
    private const int WsExToolWindow = 0x00000080;
    private const int WsExTopMost = 0x00000008;
    private const int WsExNoActivate = 0x08000000;
    private const int SwShowNoActivate = 4;
    private const int UlwAlpha = 0x00000002;
    private const byte AcSrcOver = 0x00;
    private const byte AcSrcAlpha = 0x01;
    private const uint PmRemove = 0x0001;
    private const uint WmQuit = 0x0012;

    private delegate IntPtr WndProcDelegate(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);
    private static WndProcDelegate? _wndProcRef;

    public static unsafe void Show(string pngPath)
    {
        if (!File.Exists(pngPath))
            return;

        // Decode PNG on MTA background thread to avoid UI thread deadlock
        var (srcPixels, srcW, srcH) = Task.Run(() => LoadPngPremultipliedAsync(pngPath)).GetAwaiter().GetResult();
        if (srcPixels.Length == 0)
            return;

        // Pre-apply smooth anti-aliased circular badge mask to remove square corners of app.png
        ApplyCircularBadgeMask(srcPixels, srcW, srcH);

        const int canvasSize = 340;
        const int baseLogoSize = 158;

        int screenW = GetSystemMetrics(0 /* SM_CXSCREEN */);
        int screenH = GetSystemMetrics(1 /* SM_CYSCREEN */);
        int winX = (screenW - canvasSize) / 2;
        int winY = (screenH - canvasSize) / 2;

        _wndProcRef = DefWindowProcW;
        var className = "KepsLockerLogoSplash_" + Environment.ProcessId;
        var hInstance = GetModuleHandleW(null);

        var wc = new WNDCLASSEXW
        {
            cbSize = (uint)Marshal.SizeOf<WNDCLASSEXW>(),
            lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_wndProcRef),
            hInstance = hInstance,
            lpszClassName = className
        };

        RegisterClassExW(ref wc);

        IntPtr hwnd = CreateWindowExW(
            WsExLayered | WsExToolWindow | WsExTopMost | WsExNoActivate,
            className,
            "",
            WsPopup,
            winX, winY, canvasSize, canvasSize,
            IntPtr.Zero, IntPtr.Zero, hInstance, IntPtr.Zero);

        if (hwnd == IntPtr.Zero)
        {
            UnregisterClassW(className, hInstance);
            return;
        }

        IntPtr screenDc = GetDC(IntPtr.Zero);
        IntPtr memDc = CreateCompatibleDC(screenDc);

        var bmi = new BITMAPINFO
        {
            bmiHeader = new BITMAPINFOHEADER
            {
                biSize = (uint)Marshal.SizeOf<BITMAPINFOHEADER>(),
                biWidth = canvasSize,
                biHeight = -canvasSize, // top-down DIB
                biPlanes = 1,
                biBitCount = 32,
                biCompression = 0 // BI_RGB
            }
        };

        IntPtr dib = CreateDIBSection(memDc, ref bmi, 0, out IntPtr bitsPtr, IntPtr.Zero, 0);
        IntPtr oldBmp = SelectObject(memDc, dib);

        try
        {
            byte* dst = (byte*)bitsPtr;
            ShowWindow(hwnd, SwShowNoActivate);

            var sw = Stopwatch.StartNew();
            const double totalDurationMs = 1680.0;

            fixed (byte* srcPtr = srcPixels)
            {
                while (true)
                {
                    while (PeekMessageW(out MSG msg, IntPtr.Zero, 0, 0, PmRemove))
                    {
                        if (msg.message == WmQuit) break;
                        TranslateMessage(ref msg);
                        DispatchMessageW(ref msg);
                    }

                    double tMs = sw.Elapsed.TotalMilliseconds;
                    if (tMs >= totalDurationMs)
                        break;

                    ComputeAnimationState(tMs, out float scale, out float alpha, out float glowIntensity);
                    RenderFrame(dst, canvasSize, srcPtr, srcW, srcH, baseLogoSize * scale, glowIntensity);

                    var ptDst = new POINT { x = winX, y = winY };
                    var size = new SIZE { cx = canvasSize, cy = canvasSize };
                    var ptSrc = new POINT { x = 0, y = 0 };
                    var blend = new BLENDFUNCTION
                    {
                        BlendOp = AcSrcOver,
                        BlendFlags = 0,
                        SourceConstantAlpha = (byte)Math.Clamp((int)(alpha * 255f), 0, 255),
                        AlphaFormat = AcSrcAlpha
                    };

                    UpdateLayeredWindow(hwnd, screenDc, ref ptDst, ref size, memDc, ref ptSrc, 0, ref blend, UlwAlpha);

                    if (DwmFlush() != 0)
                        Thread.Sleep(12);
                }
            }
        }
        finally
        {
            SelectObject(memDc, oldBmp);
            DeleteObject(dib);
            DeleteDC(memDc);
            ReleaseDC(IntPtr.Zero, screenDc);
            DestroyWindow(hwnd);
            UnregisterClassW(className, hInstance);
        }
    }

    private static void ComputeAnimationState(double tMs, out float scale, out float alpha, out float glow)
    {
        if (tMs < 480.0)
        {
            float p = (float)(tMs / 480.0);
            float ease = EaseOutBack(p);
            scale = 0.38f + (1.0f - 0.38f) * ease;
            alpha = Math.Clamp(p / 0.55f, 0f, 1f);
            glow = Math.Clamp(p * 1.15f, 0f, 1f);
        }
        else if (tMs < 1360.0)
        {
            float p = (float)((tMs - 480.0) / 880.0);
            float breath = MathF.Sin(p * MathF.PI);
            scale = 1.0f + 0.04f * breath;
            alpha = 1.0f;
            glow = 0.72f + 0.28f * breath;
        }
        else
        {
            float p = (float)((tMs - 1360.0) / 320.0);
            float ease = p * p * (3f - 2f * p);
            scale = 1.0f - 0.10f * ease;
            alpha = 1.0f - ease;
            glow = (1.0f - ease) * 0.72f;
        }
    }

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.45f;
        const float c3 = c1 + 1f;
        float xm1 = x - 1f;
        return 1f + c3 * xm1 * xm1 * xm1 + c1 * xm1 * xm1;
    }

    private static unsafe void RenderFrame(
        byte* dst,
        int canvasSize,
        byte* src,
        int srcW,
        int srcH,
        float logoSize,
        float glowIntensity)
    {
        float half = canvasSize * 0.5f;
        float logoHalf = logoSize * 0.5f;
        float logoMin = half - logoHalf;
        float logoMax = half + logoHalf;
        float glowRadius = MathF.Max(logoHalf * 1.68f, 120f);
        float glowRadiusSq = glowRadius * glowRadius;
        float invLogoSize = 1.0f / MathF.Max(logoSize, 1f);

        for (int y = 0; y < canvasSize; y++)
        {
            float dy = y + 0.5f - half;
            float dySq = dy * dy;
            int rowOffset = y * canvasSize * 4;

            for (int x = 0; x < canvasSize; x++)
            {
                float dx = x + 0.5f - half;
                float distSq = dx * dx + dySq;
                int idx = rowOffset + x * 4;

                // Soft crimson radial glow behind the logo
                float gb = 0f, gg = 0f, gr = 0f, ga = 0f;
                if (distSq < glowRadiusSq && glowIntensity > 0.005f)
                {
                    float dist = MathF.Sqrt(distSq);
                    float norm = 1.0f - dist / glowRadius;
                    float falloff = norm * norm * norm * 0.58f * glowIntensity;
                    // Premultiplied #FF4655 (B=85, G=70, R=255)
                    gb = 85f * falloff;
                    gg = 70f * falloff;
                    gr = 255f * falloff;
                    ga = 255f * falloff;
                }

                // Sample logo if within bounds
                if (x >= logoMin && x < logoMax && y >= logoMin && y < logoMax)
                {
                    float u = (x - logoMin) * invLogoSize * (srcW - 1);
                    float v = (y - logoMin) * invLogoSize * (srcH - 1);

                    int x0 = (int)u;
                    int y0 = (int)v;
                    int x1 = Math.Min(x0 + 1, srcW - 1);
                    int y1 = Math.Min(y0 + 1, srcH - 1);
                    float fx = u - x0;
                    float fy = v - y0;

                    int i00 = (y0 * srcW + x0) * 4;
                    int i10 = (y0 * srcW + x1) * 4;
                    int i01 = (y1 * srcW + x0) * 4;
                    int i11 = (y1 * srcW + x1) * 4;

                    float w00 = (1f - fx) * (1f - fy);
                    float w10 = fx * (1f - fy);
                    float w01 = (1f - fx) * fy;
                    float w11 = fx * fy;

                    float lb = src[i00] * w00 + src[i10] * w10 + src[i01] * w01 + src[i11] * w11;
                    float lg = src[i00 + 1] * w00 + src[i10 + 1] * w10 + src[i01 + 1] * w01 + src[i11 + 1] * w11;
                    float lr = src[i00 + 2] * w00 + src[i10 + 2] * w10 + src[i01 + 2] * w01 + src[i11 + 2] * w11;
                    float la = src[i00 + 3] * w00 + src[i10 + 3] * w10 + src[i01 + 3] * w01 + src[i11 + 3] * w11;

                    // Alpha composite logo over glow (SrcOver premultiplied)
                    float invLa = 1.0f - la / 255f;
                    dst[idx] = (byte)Math.Clamp((int)(lb + gb * invLa), 0, 255);
                    dst[idx + 1] = (byte)Math.Clamp((int)(lg + gg * invLa), 0, 255);
                    dst[idx + 2] = (byte)Math.Clamp((int)(lr + gr * invLa), 0, 255);
                    dst[idx + 3] = (byte)Math.Clamp((int)(la + ga * invLa), 0, 255);
                }
                else
                {
                    dst[idx] = (byte)Math.Clamp((int)gb, 0, 255);
                    dst[idx + 1] = (byte)Math.Clamp((int)gg, 0, 255);
                    dst[idx + 2] = (byte)Math.Clamp((int)gr, 0, 255);
                    dst[idx + 3] = (byte)Math.Clamp((int)ga, 0, 255);
                }
            }
        }
    }

    private static void ApplyCircularBadgeMask(byte[] pixels, int w, int h)
    {
        float cx = w * 0.5f;
        float cy = h * 0.5f;
        float radius = MathF.Min(w, h) * 0.445f;
        float feather = 2.0f;

        for (int y = 0; y < h; y++)
        {
            float dy = y + 0.5f - cy;
            for (int x = 0; x < w; x++)
            {
                float dx = x + 0.5f - cx;
                float dist = MathF.Sqrt(dx * dx + dy * dy);
                int idx = (y * w + x) * 4;

                if (dist >= radius + feather)
                {
                    pixels[idx] = 0;
                    pixels[idx + 1] = 0;
                    pixels[idx + 2] = 0;
                    pixels[idx + 3] = 0;
                }
                else if (dist > radius - feather)
                {
                    float mask = 1.0f - (dist - (radius - feather)) / (2f * feather);
                    pixels[idx] = (byte)(pixels[idx] * mask);
                    pixels[idx + 1] = (byte)(pixels[idx + 1] * mask);
                    pixels[idx + 2] = (byte)(pixels[idx + 2] * mask);
                    pixels[idx + 3] = (byte)(pixels[idx + 3] * mask);
                }
            }
        }
    }

    private static async Task<(byte[] Pixels, int Width, int Height)> LoadPngPremultipliedAsync(string path)
    {
        using var fs = File.OpenRead(path);
        using IRandomAccessStream ras = fs.AsRandomAccessStream();
        var decoder = await BitmapDecoder.CreateAsync(ras);
        var provider = await decoder.GetPixelDataAsync(
            BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Premultiplied,
            new BitmapTransform(),
            ExifOrientationMode.IgnoreExifOrientation,
            ColorManagementMode.DoNotColorManage);

        var bytes = provider.DetachPixelData();
        return (bytes, (int)decoder.PixelWidth, (int)decoder.PixelHeight);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WNDCLASSEXW
    {
        public uint cbSize;
        public uint style;
        public IntPtr lpfnWndProc;
        public int cbClsExtra;
        public int cbWndExtra;
        public IntPtr hInstance;
        public IntPtr hIcon;
        public IntPtr hCursor;
        public IntPtr hbrBackground;
        public string? lpszMenuName;
        public string lpszClassName;
        public IntPtr hIconSm;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int x, y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct SIZE { public int cx, cy; }

    [StructLayout(LayoutKind.Sequential)]
    private struct BLENDFUNCTION
    {
        public byte BlendOp;
        public byte BlendFlags;
        public byte SourceConstantAlpha;
        public byte AlphaFormat;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BITMAPINFOHEADER
    {
        public uint biSize;
        public int biWidth;
        public int biHeight;
        public ushort biPlanes;
        public ushort biBitCount;
        public uint biCompression;
        public uint biSizeImage;
        public int biXPelsPerMeter;
        public int biYPelsPerMeter;
        public uint biClrUsed;
        public uint biClrImportant;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BITMAPINFO
    {
        public BITMAPINFOHEADER bmiHeader;
        public uint bmiColors;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MSG
    {
        public IntPtr hwnd;
        public uint message;
        public IntPtr wParam;
        public IntPtr lParam;
        public uint time;
        public POINT pt;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandleW(string? lpModuleName);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern ushort RegisterClassExW(ref WNDCLASSEXW lpwcx);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterClassW(string lpClassName, IntPtr hInstance);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr CreateWindowExW(
        int dwExStyle, string lpClassName, string lpWindowName, int dwStyle,
        int x, int y, int nWidth, int nHeight,
        IntPtr hWndParent, IntPtr hMenu, IntPtr hInstance, IntPtr lpParam);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern IntPtr DefWindowProcW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int nIndex);

    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleDC(IntPtr hdc);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteDC(IntPtr hdc);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPINFO pbmi, uint iUsage, out IntPtr ppvBits, IntPtr hSection, uint dwOffset);

    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(IntPtr hObject);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UpdateLayeredWindow(
        IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize,
        IntPtr hdcSrc, ref POINT pptSrc, uint crKey, ref BLENDFUNCTION pblend, uint dwFlags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PeekMessageW(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax, uint wRemoveMsg);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool TranslateMessage(ref MSG lpMsg);

    [DllImport("user32.dll")]
    private static extern IntPtr DispatchMessageW(ref MSG lpMsg);

    [DllImport("dwmapi.dll")]
    private static extern int DwmFlush();
}
