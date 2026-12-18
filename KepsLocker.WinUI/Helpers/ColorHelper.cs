using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace KepsLocker.WinUI.Helpers;

public static class ColorHelper
{
    public static Color FromHex(string? hex, byte alpha = 255)
    {
        if (string.IsNullOrWhiteSpace(hex))
            return Color.FromArgb(alpha, 139, 92, 246);

        hex = hex.TrimStart('#');
        if (hex.Length == 6 &&
            byte.TryParse(hex[..2], System.Globalization.NumberStyles.HexNumber, null, out var r) &&
            byte.TryParse(hex[2..4], System.Globalization.NumberStyles.HexNumber, null, out var g) &&
            byte.TryParse(hex[4..6], System.Globalization.NumberStyles.HexNumber, null, out var b))
        {
            return Color.FromArgb(alpha, r, g, b);
        }

        if (hex.Length == 8 &&
            byte.TryParse(hex[..2], System.Globalization.NumberStyles.HexNumber, null, out var a) &&
            byte.TryParse(hex[2..4], System.Globalization.NumberStyles.HexNumber, null, out var r8) &&
            byte.TryParse(hex[4..6], System.Globalization.NumberStyles.HexNumber, null, out var g8) &&
            byte.TryParse(hex[6..8], System.Globalization.NumberStyles.HexNumber, null, out var b8))
        {
            return Color.FromArgb(a, r8, g8, b8);
        }

        return Color.FromArgb(alpha, 139, 92, 246);
    }

    public static SolidColorBrush BrushFromHex(string? hex, byte alpha = 255)
        => new(FromHex(hex, alpha));

    public static Visibility BoolToVis(bool value)
        => value ? Visibility.Visible : Visibility.Collapsed;

    public static Visibility InverseBoolToVis(bool value)
        => value ? Visibility.Collapsed : Visibility.Visible;
}
