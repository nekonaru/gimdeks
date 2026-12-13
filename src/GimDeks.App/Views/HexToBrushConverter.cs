using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace GimDeks.App.Views;

/// <summary>
/// Converts a hex color stored on a tag into a brush. Parameter "fg" returns a
/// readable foreground color for that background; anything else returns the background.
/// </summary>
public sealed class HexToBrushConverter : IValueConverter
{
    private static readonly Brush FallbackBackground = new SolidColorBrush(Color.FromRgb(0x1F, 0x2B, 0x30));
    private static readonly Brush DarkText = new SolidColorBrush(Color.FromRgb(0x10, 0x14, 0x18));
    private static readonly Brush LightText = new SolidColorBrush(Color.FromRgb(0xEF, 0xF7, 0xF2));

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var foreground = string.Equals(parameter as string, "fg", StringComparison.OrdinalIgnoreCase);
        if (value is not string hex || !TryParse(hex, out var color))
        {
            return foreground ? LightText : FallbackBackground;
        }
        if (!foreground)
        {
            return new SolidColorBrush(color);
        }
        var luminance = 0.299 * color.R + 0.587 * color.G + 0.114 * color.B;
        return luminance > 150 ? DarkText : LightText;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();

    private static bool TryParse(string hex, out Color color)
    {
        color = default;
        var text = hex.Trim().TrimStart('#');
        if (text.Length != 6)
        {
            return false;
        }
        if (!byte.TryParse(text[..2], System.Globalization.NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var r)
            || !byte.TryParse(text.Substring(2, 2), System.Globalization.NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var g)
            || !byte.TryParse(text.Substring(4, 2), System.Globalization.NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var b))
        {
            return false;
        }
        color = Color.FromRgb(r, g, b);
        return true;
    }
}
