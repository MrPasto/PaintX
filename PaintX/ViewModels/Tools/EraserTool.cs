using System;
using System.Windows;
using System.Windows.Media;
using PaintX.Models;

namespace PaintX.ViewModels.Tools
{
    /// <summary>
    /// Инструмент "Ластик": рисует толстую линию цветом фона (Color2).
    /// 
    /// Архитектурное решение:
    /// Ластик не требует отдельной логики рисования — он использует тот же DrawThickLine,
    /// что и Карандаш, но с другим цветом (белый по умолчанию). Это демонстрирует
    /// принцип DRY (Don't Repeat Yourself): код рисования переиспользуется.
    /// 
    /// В MainViewModel.OnCanvasMouseDown цвет выбирается динамически:
    /// Color activeColor = (_currentToolName == "Ластик") ? _color2 : _color1;
    /// </summary>
    public class EraserTool : ITool
    {
        public string Name => "Ластик";
        private readonly RasterImageModel _imageModel;
        private Point _lastPoint;
        private bool _isDrawing;

        public EraserTool(RasterImageModel imageModel) => _imageModel = imageModel;

        public void OnMouseDown(Point position, Color color, double thickness)
        {
            _isDrawing = true;
            _lastPoint = position;
            DrawLine(_lastPoint, position, color, thickness);
        }

        public void OnMouseMove(Point position, Color color, double thickness)
        {
            if (_isDrawing)
            {
                DrawLine(_lastPoint, position, color, thickness);
                _lastPoint = position;
            }
        }

        public void OnMouseUp(Point position, Color color, double thickness)
        {
            if (_isDrawing)
            {
                DrawLine(_lastPoint, position, color, thickness);
                _isDrawing = false;
            }
        }

        private void DrawLine(Point p0, Point p1, Color color, double thickness)
            => _imageModel.DrawThickLine(p0, p1, color, thickness);
    }
}