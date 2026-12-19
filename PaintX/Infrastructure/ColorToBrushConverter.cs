using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace PaintX.Infrastructure
{
    /// <summary>
    /// Конвертер значений для привязки Color (из ViewModel) к Brush (Background в XAML).
    /// 
    /// Архитектурное назначение:
    /// Реализует паттерн "Адаптер" между слоями ViewModel и View.
    /// ViewModel оперирует типом Color (структура данных), а XAML требует Brush (визуальный объект).
    /// Конвертер устраняет это несоответствие типов без нарушения разделения ответственности.
    /// 
    /// Принцип MVVM:
    /// View не должен знать о внутренней структуре ViewModel. Конвертер позволяет ViewModel
    /// хранить только данные (Color), а View самостоятельно преобразует их в визуальное представление.
    /// 
    /// Использование:
    /// Background="{Binding Color1, Converter={StaticResource ColorToBrush}}"
    /// </summary>
    public class ColorToBrushConverter : IValueConverter
    {
        /// <summary>
        /// Преобразует Color в SolidColorBrush для отображения в UI.
        /// Если значение не является Color, возвращает прозрачную кисть.
        /// </summary>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => value is Color c ? new SolidColorBrush(c) : Brushes.Transparent;

        /// <summary>
        /// Обратное преобразование не поддерживается (односторонняя привязка).
        /// Brush → Color не требуется, так как пользователь выбирает цвет через палитру, а не через Background.
        /// </summary>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}