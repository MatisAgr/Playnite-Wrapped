using System;
using System.Globalization;
using System.Windows.Data;

namespace PlayniteWrapped.UI
{
    /// <summary>Half of a size: a corner radius of half the height rounds the ends fully (CSS's border-radius: 9999px).</summary>
    public sealed class HalfConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is double d ? d / 2 : 0.0;
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
