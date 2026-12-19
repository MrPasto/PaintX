using System.Windows;

namespace PaintX.Views
{
    /// <summary>
    /// Модальное окно изменения размера холста.
    /// 
    /// Архитектурное назначение:
    /// Принимает текущие размеры холста, позволяет пользователю ввести новые размеры,
    /// возвращает их через свойства NewWidth и NewHeight.
    /// 
    /// Валидация:
    /// Метод OnOkClick проверяет, что введены корректные положительные числа.
    /// Если валидация не проходит — показывает сообщение об ошибке и не закрывает окно.
    /// 
    /// Принцип единой ответственности (п. 3.2):
    /// Диалог отвечает только за ввод размеров. Логика изменения размера холста
    /// находится в MainViewModel.ResizeCanvas.
    /// </summary>
    public partial class ResizeDialog : Window
    {
        public int NewWidth { get; private set; }
        public int NewHeight { get; private set; }

        public ResizeDialog(int currentWidth, int currentHeight)
        {
            InitializeComponent();
            WidthTextBox.Text = currentWidth.ToString();
            HeightTextBox.Text = currentHeight.ToString();
        }

        private void OnOkClick(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(WidthTextBox.Text, out int w) && int.TryParse(HeightTextBox.Text, out int h) && w > 0 && h > 0)
            {
                NewWidth = w; NewHeight = h; DialogResult = true;
            }
            else MessageBox.Show("Введите корректные размеры (больше 0)", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        private void OnCancelClick(object sender, RoutedEventArgs e) => DialogResult = false;
    }
}