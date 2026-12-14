using System.Globalization;
using System.Windows.Data;
using Quan_Ly_Shop_Online.Services;

namespace Quan_Ly_Shop_Online.Converters;

public class ProductImageConverter : IValueConverter {
    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is string path ? ProductImageStorage.LoadPreview(path) : null;
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
