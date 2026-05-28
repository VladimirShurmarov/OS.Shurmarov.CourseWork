using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Windows.Data;
using System.Windows.Media;

namespace ChatClient.MVVM.View.Converters
{
    public class UsernameColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool isOwnMessage = (bool)value;

            if (isOwnMessage)
                return new SolidColorBrush(Color.FromRgb(200, 220, 255));  // Светло-синий
            else
                return new SolidColorBrush(Color.FromRgb(150, 255, 150));  // Светло-зелёный
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
