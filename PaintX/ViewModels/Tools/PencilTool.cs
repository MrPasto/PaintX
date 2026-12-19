using System;
using System.Windows;
using System.Windows.Media;
using PaintX.Models;

namespace PaintX.ViewModels.Tools
{
    /// <summary>
    /// Инструмент "Карандаш": рисует толстую линию между точками.
    /// 
    /// Алгоритм:
    /// При каждом движении мыши рисуется линия от предыдущей точки к текущей через
    /// RasterImageModel.DrawThickLine (алгоритм Брезенхэма с толщиной).
    /// 
    /// Состояние:
    /// - _isDrawing: флаг активного рисования (между MouseDown и MouseUp).
    /// - _lastPoint: предыдущая точка для непрерывности линии.
    /// </summary>
    public class PencilTool : ITool
    {
        public string Name => "Карандаш";
        private readonly RasterImageModel _imageModel;
        private Point _lastPoint;
        private bool _isDrawing;

        public PencilTool(RasterImageModel imageModel) => _imageModel = imageModel;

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