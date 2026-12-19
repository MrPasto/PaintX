using System.Windows;
using System.Windows.Media;

namespace PaintX.Views
{
    /// <summary>
    /// Модальное окно выбора цвета по значениям RGB.
    /// 
    /// Архитектурное назначение:
    /// Реализует паттерн "Модальное окно" — блокирует основное окно до завершения выбора цвета.
    /// Возвращает выбранный цвет через свойство SelectedColor и DialogResult.
    /// 
    /// Принцип слабой связности (п. 3.3):
    /// Окно не знает про холст, палитру или ViewModel. Оно только принимает начальный цвет
    /// и возвращает выбранный. Это позволяет переиспользовать окно в разных контекстах.
    /// 
    /// Валидация ввода:
    /// Метод OnColorComponentChanged проверяет, что все три поля — числа от 0 до 255.
    /// Если валидация проходит, обновляется SelectedColor и превью.
    /// </summary>
    public partial class ColorPickerWindow : Window
    {
        /// <summary>Цвет, который выбрал пользователь (или начальный, если отменил).</summary>
        public Color SelectedColor { get; private set; }

        public ColorPickerWindow(Color initialColor)
        {
            InitializeComponent();
            SelectedColor = initialColor;

            // Заполняем поля начальным цветом
            RedTextBox.Text = initialColor.R.ToString();
            GreenTextBox.Text = initialColor.G.ToString();
            BlueTextBox.Text = initialColor.B.ToString();
            UpdatePreview();
        }

        /// <summary>Пересчитывает SelectedColor и превью при вводе в любое поле.</summary>
        private void OnColorComponentChanged(object sender,
            System.Windows.Controls.TextChangedEventArgs e)
        {
            // Проверяем, что все три поля — числа от 0 до 255
            if (byte.TryParse(RedTextBox.Text, out byte r) &&
                byte.TryParse(GreenTextBox.Text, out byte g) &&
                byte.TryParse(BlueTextBox.Text, out byte b))
            {
                SelectedColor = Color.FromRgb(r, g, b);
                UpdatePreview();
            }
        }

        private void UpdatePreview()
        {
            PreviewBorder.Background = new SolidColorBrush(SelectedColor);
        }

        private void OnOkClick(object sender, RoutedEventArgs e)
        {
            // DialogResult = true закрывает модальное окно и возвращает true в ShowDialog()
            DialogResult = true;
        }

        private void OnCancelClick(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}