using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using NetworkService.Model;

namespace NetworkService.Converters
{
   
    public class ValidityToBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var entity = value as TemperatureEntity;
            if (entity == null)
            {
                return Brushes.Transparent;
            }
            return entity.IsValid ? (Brush)new SolidColorBrush(Color.FromRgb(200, 255, 200))
                                  : (Brush)new SolidColorBrush(Color.FromRgb(255, 200, 200));
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}