using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using PaintX.Models;
using PaintX.ViewModels.Tools;

namespace PaintX.ViewModels.Tools
{
    /// <summary>
    /// Менеджер инструментов: хранит список инструментов и делегирует события активному.
    /// 
    /// Архитектурное назначение:
    /// Реализует паттерн "Стратегия" — ToolManager хранит коллекцию стратегий (ITool)
    /// и переключается между ними. Это позволяет добавлять новые инструменты без изменения
    /// кода обработки событий мыши.
    /// 
    /// Принцип внедрения зависимостей:
    /// ToolManager получает RasterImageModel через конструктор и передаёт её инструментам.
    /// Инструменты не создают модель сами — они получают готовую зависимость.
    /// </summary>
    public class ToolManager
    {
        private readonly List<ITool> _tools;
        private ITool? _currentTool;
        private readonly RasterImageModel _imageModel;

        public event Action<ITool>? ToolChanged;

        public ToolManager(RasterImageModel imageModel)
        {
            _imageModel = imageModel;
            _tools = new List<ITool>();
        }

        public void AddTool(ITool tool) => _tools.Add(tool);

        public void SelectTool(string toolName)
        {
            var tool = _tools.Find(t => t.Name == toolName);
            if (tool != null)
            {
                _currentTool = tool;
                ToolChanged?.Invoke(tool);
            }
        }

        public void HandleMouseDown(Point position, Color color, double thickness)
            => _currentTool?.OnMouseDown(position, color, thickness);

        public void HandleMouseMove(Point position, Color color, double thickness)
            => _currentTool?.OnMouseMove(position, color, thickness);

        public void HandleMouseUp(Point position, Color color, double thickness)
            => _currentTool?.OnMouseUp(position, color, thickness);

        public RasterImageModel GetImageModel() => _imageModel;
    }
}