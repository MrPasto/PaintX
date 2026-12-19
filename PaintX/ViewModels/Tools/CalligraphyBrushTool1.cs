using System;
using System.Windows;
using System.Windows.Media;
using PaintX.Models;

namespace PaintX.ViewModels.Tools
{
    /// <summary>
    /// Каллиграфическая кисть 1: рисует мазки, повёрнутые на 45° (побочная диагональ /).
    /// 
    /// Алгоритм:
    /// При каждом движении мыши рисуется повёрнутый прямоугольник (штамп) через
    /// RasterImageModel.DrawRotatedStamp. Между точками интерполируются промежуточные
    /// позиции для непрерывности линии (шаг 2 пикселя).
    /// 
    /// Параметры штампа:
    /// - width = thickness, height = thickness * 2 (вытянутый прямоугольник).
    /// - angle = 45° (π/4) для CalligraphyBrushTool1, -45° (-π/4) для CalligraphyBrushTool2.
    /// 
    /// Это имитирует каллиграфическое перо: мазок толще в одном направлении, тоньше в другом.
    /// </summary>
    public class CalligraphyBrushTool1 : ITool
    {
        public string Name => "Каллиграф. кисть 1";
        private readonly RasterImageModel _imageModel;
        private Point _lastPoint;
        private bool _isDrawing;

        public CalligraphyBrushTool1(RasterImageModel imageModel) => _imageModel = imageModel;

        public void OnMouseDown(Point position, Color color, double thickness)
        {
            _isDrawing = true;
            _lastPoint = position;
            DrawStamp(position, color, thickness);
        }

        public void OnMouseMove(Point position, Color color, double thickness)
        {
            if (!_isDrawing) return;

            double distance = Math.Sqrt(Math.Pow(position.X - _lastPoint.X, 2) + Math.Pow(position.Y - _lastPoint.Y, 2));
            int steps = Math.Max(1, (int)(distance / 2));

            for (int i = 1; i <= steps; i++)
            {
                double t = (double)i / steps;
                double x = _lastPoint.X + (position.X - _lastPoint.X) * t;
                double y = _lastPoint.Y + (position.Y - _lastPoint.Y) * t;
                DrawStamp(new Point(x, y), color, thickness);
            }

            _lastPoint = position;
        }

        public void OnMouseUp(Point position, Color color, double thickness)
        {
            if (_isDrawing)
            {
                DrawStamp(position, color, thickness);
                _isDrawing = false;
            }
        }

        private void DrawStamp(Point position, Color color, double thickness)
        {
            int cx = (int)position.X, cy = (int)position.Y;
            int width = (int)thickness;
            int height = (int)(thickness * 2);
            double angle = Math.PI / 4; // 45° — побочная диагональ /
            _imageModel.DrawRotatedStamp(cx, cy, width, height, angle, color);
        }
    }
}