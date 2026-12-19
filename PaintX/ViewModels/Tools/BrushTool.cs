using System;
using System.Windows;
using System.Windows.Media;
using PaintX.Models;

namespace PaintX.ViewModels.Tools
{
    /// <summary>
    /// Инструмент "Кисть": рисует линию с динамической толщиной в зависимости от скорости.
    /// 
    /// Алгоритм:
    /// При каждом движении мыши вычисляется скорость (пикселей/мс).
    /// Чем быстрее движение, тем тоньше линия: dynamicThickness = thickness - speed * thickness.
    /// Минимальная толщина: thickness / 3, максимальная: thickness.
    /// 
    /// Это имитирует поведение реальной кисти: быстрое движение даёт тонкую линию,
    /// медленное — толстую (больше краски).
    /// 
    /// Использует DateTime.Now для замера времени между движениями.
    /// </summary>
    public class BrushTool : ITool
    {
        public string Name => "Кисть";
        private readonly RasterImageModel _imageModel;
        private Point _lastPoint;
        private DateTime _lastTime;
        private bool _isDrawing;

        public BrushTool(RasterImageModel imageModel) => _imageModel = imageModel;

        public void OnMouseDown(Point position, Color color, double thickness)
        {
            _isDrawing = true;
            _lastPoint = position;
            _lastTime = DateTime.Now;
            DrawLine(_lastPoint, position, color, thickness);
        }

        public void OnMouseMove(Point position, Color color, double thickness)
        {
            if (!_isDrawing) return;

            var now = DateTime.Now;
            double elapsed = (now - _lastTime).TotalMilliseconds;
            double distance = Math.Sqrt(Math.Pow(position.X - _lastPoint.X, 2) + Math.Pow(position.Y - _lastPoint.Y, 2));
            double speed = elapsed > 0 ? distance / elapsed : 0;

            double dynamicThickness = Math.Max(thickness / 3, thickness - speed * thickness);

            DrawLine(_lastPoint, position, color, dynamicThickness);
            _lastPoint = position;
            _lastTime = now;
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