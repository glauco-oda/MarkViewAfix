using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace MarkViewAfix.Helpers;

public class LevelToMarginConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var level = value is int l ? l : 1;
        return new Thickness((level - 1) * 14, 1, 4, 1);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
