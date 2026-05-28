using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows;

namespace ChatClient.MVVM.View.Converters
{
    public class MessageBackgroundConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool isOwnMessage = (bool)value;

            // Свои сообщения - зелёные, чужие - синие
            if (isOwnMessage)
                return new SolidColorBrush(Color.FromRgb(2, 98, 60));  // Зеленый
            else
                return new SolidColorBrush(Color.FromRgb(70, 70, 90));   // Тёмно-серый
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
