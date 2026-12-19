using System.Windows;
using System.Windows.Media;
using PaintX.Models;

namespace PaintX.ViewModels.Tools
{
    /// <summary>
    /// Инструмент "Пипетка": считывает цвет пикселя и передаёт его через callback.
    /// 
    /// Архитектурное решение:
    /// Инструмент не знает про ViewModel или Color1. Он принимает callback _onColorPicked,
    /// который вызывается при клике. Это реализует принцип инверсии зависимостей:
    /// инструмент не зависит от конкретного способа использования цвета.
    /// 
    /// В MainViewModel конструкторе callback установлен как:
    /// c => { Color1 = c; SelectPencil(); }
    /// То есть пипетка автоматически переключает на карандаш после выбора цвета.
    /// </summary>
    public class EyedropperTool : ITool
    {
        public string Name => "Пипетка";
        private readonly RasterImageModel _imageModel;
        private readonly System.Action<Color> _onColorPicked;

        public EyedropperTool(RasterImageModel imageModel, System.Action<Color> onColorPicked)
        {
            _imageModel = imageModel;
            _onColorPicked = onColorPicked;
        }

        public void OnMouseDown(Point position, Color color, double thickness)
        {
            int x = (int)position.X, y = (int)position.Y;
            Color picked = _imageModel.GetPixelColor(x, y);
            _onColorPicked?.Invoke(picked);
        }

        public void OnMouseMove(Point position, Color color, double thickness) { }
        public void OnMouseUp(Point position, Color color, double thickness) { }
    }
}