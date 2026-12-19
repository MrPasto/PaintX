using System;
using System.Windows;
using System.Windows.Media;
using PaintX.Models;

namespace PaintX.ViewModels.Tools
{
    /// <summary>
    /// Инструмент "Распылитель": рисует случайные точки в радиусе вокруг курсора.
    /// 
    /// Алгоритм:
    /// При каждом движении мыши генерируется density случайных точек в круге радиуса radius.
    /// Каждая точка имеет случайный угол (0..2π) и радиус (0..radius).
    /// 
    /// Параметры:
    /// - radius = thickness * 3 (радиус распыления пропорционален толщине).
    /// - density = thickness * 10 (количество точек пропорционально толщине).
    /// 
    /// Использует RasterImageModel.DrawSpray для генерации точек.
    /// </summary>
    public class SprayTool : ITool
    {
        public string Name => "Распылитель";
        private readonly RasterImageModel _imageModel;
        private bool _isDrawing;

        public SprayTool(RasterImageModel imageModel) => _imageModel = imageModel;

        public void OnMouseDown(Point position, Color color, double thickness)
        {
            _isDrawing = true;
            DrawSpray(position, color, thickness);
        }

        public void OnMouseMove(Point position, Color color, double thickness)
        {
            if (!_isDrawing) return;
            DrawSpray(position, color, thickness);
        }

        public void OnMouseUp(Point position, Color color, double thickness)
        {
            _isDrawing = false;
        }

        private void DrawSpray(Point position, Color color, double thickness)
        {
            int cx = (int)position.X, cy = (int)position.Y;
            int radius = (int)(thickness * 3);
            int density = (int)(thickness * 10);
            _imageModel.DrawSpray(cx, cy, radius, density, color);
        }
    }
}