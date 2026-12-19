using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace ShoeStore.Core
{
    public class CardColorConverter : IValueConverter
    {
        public object Convert(object value, Type type, object parameter, CultureInfo culture)
        {
            var p = value as ProductCard;
            if (p == null)
            {
                return Brushes.White;
            }
            if (p.Stock == 0)
            {
                return Brushes.LightBlue;
            }
            return p.Product.Discount > 15 ? new SolidColorBrush(Color.FromRgb(46, 139, 87)) : Brushes.White;
        }

        public object ConvertBack(object value, Type type, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
