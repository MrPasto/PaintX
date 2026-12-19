using System.Windows;
using System.Windows.Media;
using PaintX.Models;

namespace PaintX.ViewModels.Tools
{
    /// <summary>
    /// Инструмент "Заливка": заполняет связную область одного цвета новым цветом.
    /// 
    /// Делегирует всю логику методу RasterImageModel.FloodFill (BFS-алгоритм).
    /// Инструмент только преобразует координаты мыши в целочисленные и вызывает модель.
    /// 
    /// Принцип единственной ответственности (п. 3.2):
    /// Tool отвечает за обработку событий мыши, Model — за алгоритм заливки.
    /// </summary>
    public class FloodFillTool : ITool
    {
        public string Name => "Заливка";
        private readonly RasterImageModel _imageModel;

        public FloodFillTool(RasterImageModel imageModel) => _imageModel = imageModel;

        public void OnMouseDown(Point position, Color color, double thickness)
        {
            int x = (int)position.X, y = (int)position.Y;
            _imageModel.FloodFill(x, y, color);
        }

        public void OnMouseMove(Point position, Color color, double thickness) { }
        public void OnMouseUp(Point position, Color color, double thickness) { }
    }
}