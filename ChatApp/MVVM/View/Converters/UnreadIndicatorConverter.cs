//using System;
//using System.Collections.Generic;
//using System.Globalization;
//using System.Text;
//using System.Windows;
//using System.Windows.Data;

//namespace ChatClient.MVVM.View.Converters
//{
//    public class UnreadIndicatorConverter : IValueConverter
//    {
//        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
//        {
//            var username = value as string;
//            if (string.IsNullOrEmpty(username))
//                return Visibility.Collapsed;

//            // Получаем MainViewModel
//            var mainWindow = Application.Current.MainWindow;
//            if (mainWindow?.DataContext is ChatClient.MVVM.ViewModel.MainViewModel viewModel)
//            {
//                if (viewModel.UnreadFromUsers.Contains(username))
//                    return Visibility.Visible;
//            }

//            return Visibility.Collapsed;
//        }

//        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
//        {
//            throw new NotImplementedException();
//        }
//    }
//}
