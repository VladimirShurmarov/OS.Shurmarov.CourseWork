using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace ChatApp
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private bool _isProcessingEmojiButton = false;
        public MainWindow()
        {
            
            InitializeComponent();
        }

        private void TextBox_TextChanged(object sender, TextChangedEventArgs e)
        {

        }

        // Открытие/закрытие панели эмодзи
        private void EmojiButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isProcessingEmojiButton) return;

            _isProcessingEmojiButton = true;

            try
            {
                // Просто переключаем состояние панели
                EmojiPopup.IsOpen = !EmojiPopup.IsOpen;
            }
            finally
            {
                _isProcessingEmojiButton = false;
            }
        }

        // Выбор эмодзи из панели
        private void EmojiItem_Click(object sender, RoutedEventArgs e)
        {

            var button = sender as Button;
            if (button?.Content != null)
            {
                // Получаем ViewModel
                var viewModel = DataContext as ChatClient.MVVM.ViewModel.MainViewModel;
                if (viewModel != null)
                {
                    // Добавляем выбранный эмодзи в поле ввода
                    viewModel.Message += button.Content.ToString();

                    // Устанавливаем фокус обратно в поле ввода
                    var textBox = FindName("MessageTextBox") as TextBox;
                    textBox?.Focus();
                }
            }
        }
    }
}