using System;
using System.Windows;
using System.Windows.Media;
using PaintX.Models;

namespace PaintX.ViewModels.Tools
{
    /// <summary>
    /// Инструмент "Выделение": управляет состоянием выделения через SelectionState.
    /// 
    /// Архитектурное назначение:
    /// Реализует сложную логику выделения с несколькими режимами (Selecting, Selected, Moving).
    /// Сам не рисует на холсте — только меняет состояние. Визуализация (рамка, призрак, маркеры)
    /// осуществляется через события SelectionChanged/GhostUpdated, на которые подписан View.
    /// 
    /// Конечный автомат:
    /// - None → Selecting (MouseDown): начало рисования рамки.
    /// - Selecting → Selected (MouseUp): рамка нарисована.
    /// - Selecting → None (MouseUp при малой области): отмена.
    /// - Selected → Moving (MouseDown внутри): начало перемещения.
    /// - Selected → None (MouseDown снаружи): сброс выделения.
    /// - Moving → Selected (CommitMove): фиксация перемещения.
    /// - Moving → None (Reset): отмена перемещения.
    /// 
    /// Принцип разделения ответственности:
    /// Tool управляет состоянием, Model хранит пиксели, View рисует overlay.
    /// </summary>
    public class SelectionTool : ITool
    {
        public string Name => "Выделение";
        private readonly SelectionState _state;
        private readonly RasterImageModel _imageModel;
        private readonly Func<Color> _getBackgroundColor;

        public SelectionTool(SelectionState state, RasterImageModel imageModel, Func<Color> getBackgroundColor)
        {
            _state = state;
            _imageModel = imageModel;
            _getBackgroundColor = getBackgroundColor;
        }

        public void OnMouseDown(Point position, Color color, double thickness)
        {
            if (_state.Mode == SelectionMode.Selected)
            {
                if (_state.Bounds.Contains(position))
                {
                    // Переход в перемещение: сохраняем пиксели ДО заполнения фоном
                    _state.Mode = SelectionMode.Moving;
                    _state.OriginalBounds = _state.Bounds;
                    _state.DragStartPoint = position;
                    _state.PreservedPixels = _imageModel.GetRegionPixels(_state.Bounds);
                    _imageModel.FillRegion(_state.Bounds, _getBackgroundColor());
                }
                else
                {
                    _state.Reset();
                }
                return;
            }

            if (_state.Mode == SelectionMode.Moving)
            {
                if (_state.Bounds.Contains(position))
                {
                    // Продолжаем тащить — просто обновляем точку захвата
                    _state.DragStartPoint = position;
                }
                else
                {
                    // Клик вне — фиксируем вставку/перемещение и сбрасываем
                    CommitMove();
                    _state.Reset();
                }
                return;
            }

            // Selecting / None — начинаем новую рамку
            _state.Mode = SelectionMode.Selecting;
            _state.AnchorPoint = position;
            _state.Bounds = new Rect(position, new Size(0, 0));
        }

        public void OnMouseMove(Point position, Color color, double thickness)
        {
            if (_state.Mode == SelectionMode.Selecting)
            {
                double x = Math.Min(_state.AnchorPoint.X, position.X);
                double y = Math.Min(_state.AnchorPoint.Y, position.Y);
                double w = Math.Abs(position.X - _state.AnchorPoint.X);
                double h = Math.Abs(position.Y - _state.AnchorPoint.Y);
                _state.Bounds = new Rect(x, y, w, h);
            }
            else if (_state.Mode == SelectionMode.Moving)
            {
                double dx = position.X - _state.DragStartPoint.X;
                double dy = position.Y - _state.DragStartPoint.Y;
                _state.Bounds = new Rect(_state.Bounds.X + dx, _state.Bounds.Y + dy,
                                         _state.Bounds.Width, _state.Bounds.Height);
                _state.DragStartPoint = position;
            }
        }

        public void OnMouseUp(Point position, Color color, double thickness)
        {
            if (_state.Mode == SelectionMode.Selecting)
            {
                if (_state.Bounds.Width < 3 || _state.Bounds.Height < 3)
                    _state.Reset();
                else
                    _state.Mode = SelectionMode.Selected;
            }
            // Для Moving — НЕ фиксируем перемещение при отпускании мыши.
            // Перемещение продолжается до клика вне области.
        }

        /// <summary>Фиксирует перемещение/вставку: вставляет пиксели в текущую позицию.</summary>
        public void CommitMove()
        {
            byte[]? pixels = _state.PreservedPixels;
            if (pixels == null) return;

            int w = (int)_state.OriginalBounds.Width;
            int h = (int)_state.OriginalBounds.Height;

            _imageModel.PasteRegion(pixels, w, h, (int)_state.Bounds.X, (int)_state.Bounds.Y);

            _state.Mode = SelectionMode.Selected;
            _state.PreservedPixels = null;
        }

        public void SelectAll(int canvasWidth, int canvasHeight)
        {
            _state.Bounds = new Rect(0, 0, canvasWidth, canvasHeight);
            _state.Mode = SelectionMode.Selected;
        }

        public void Cancel() => _state.Reset();

        public SelectionState State => _state;

        /// <summary>Начинает растяжение — работает и для Selected, и для Moving (вставка).</summary>
        public void StartResize(string handle, Point position)
        {
            if (_state.Mode != SelectionMode.Selected && _state.Mode != SelectionMode.Moving) return;
            if (_state.PreservedPixels == null && _state.Mode == SelectionMode.Moving) return;

            _state.ResizeHandle = handle;
            _state.ResizeStartBounds = _state.Bounds;
            _state.DragStartPoint = position;

            if (_state.PreservedPixels == null)
                _state.PreservedPixels = _imageModel.GetRegionPixels(_state.Bounds);
        }

        public void ContinueResize(Point position)
        {
            if (_state.ResizeHandle == null) return;

            double dx = position.X - _state.DragStartPoint.X;
            double dy = position.Y - _state.DragStartPoint.Y;
            var start = _state.ResizeStartBounds;

            double x = start.X, y = start.Y;
            double w = start.Width, h = start.Height;

            switch (_state.ResizeHandle)
            {
                case "R": w = start.Width + dx; break;
                case "L": x = start.X + dx; w = start.Width - dx; break;
                case "B": h = start.Height + dy; break;
                case "T": y = start.Y + dy; h = start.Height - dy; break;
                case "BR": w = start.Width + dx; h = start.Height + dy; break;
                case "BL": x = start.X + dx; w = start.Width - dx; h = start.Height + dy; break;
                case "TR": w = start.Width + dx; y = start.Y + dy; h = start.Height - dy; break;
                case "TL": x = start.X + dx; w = start.Width - dx; y = start.Y + dy; h = start.Height - dy; break;
            }

            if (w < 10) w = 10;
            if (h < 10) h = 10;

            _state.Bounds = new Rect(x, y, w, h);
        }

        public void EndResize()
        {
            if (_state.ResizeHandle == null) return;

            int srcW = (int)_state.ResizeStartBounds.Width;
            int srcH = (int)_state.ResizeStartBounds.Height;
            int dstW = (int)_state.Bounds.Width;
            int dstH = (int)_state.Bounds.Height;

            if (_state.PreservedPixels != null && srcW > 0 && srcH > 0 && dstW > 0 && dstH > 0)
            {
                byte[] scaledPixels = RasterImageModel.ScalePixels(_state.PreservedPixels, srcW, srcH, dstW, dstH);

                if (_state.Mode == SelectionMode.Selected)
                {
                    _imageModel.FillRegion(_state.ResizeStartBounds, _getBackgroundColor());
                }

                _imageModel.PasteRegion(scaledPixels, dstW, dstH, (int)_state.Bounds.X, (int)_state.Bounds.Y);
                _state.Mode = SelectionMode.Selected;
            }

            _state.ResizeHandle = null;
            _state.PreservedPixels = null;
        }
    }
}