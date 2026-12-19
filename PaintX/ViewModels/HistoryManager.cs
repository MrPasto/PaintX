using System;
using System.Collections.Generic;
using PaintX.Models;

namespace PaintX.ViewModels
{
    /// <summary>
    /// Менеджер истории изменений для Undo/Redo.
    /// 
    /// Архитектурное назначение:
    /// Хранит снимки состояния холста (Snapshot) и позволяет откатывать/повторять действия.
    /// Реализует паттерн "Команда" через снимки состояния (Memento).
    /// 
    /// Принцип надёжности (п. 3.7):
    /// Snapshot хранит размеры вместе с пикселями, поэтому RestoreSnapshot корректно
    /// восстанавливает холст даже после изменения размера.
    /// 
    /// Ограничение истории:
    /// MaxHistorySize = 20 снимков. При превышении oldest удаляется.
    /// Это предотвращает неограниченный рост памяти.
    /// </summary>
    public class HistoryManager
    {
        private readonly RasterImageModel _imageModel;
        private readonly List<Snapshot> _history;
        private int _currentIndex;
        private const int MaxHistorySize = 20;

        public event EventHandler? HistoryChanged;

        public HistoryManager(RasterImageModel imageModel)
        {
            _imageModel = imageModel;
            _history = new List<Snapshot>();
            _currentIndex = -1;
        }

        /// <summary>
        /// Сохраняет текущее состояние холста в историю.
        /// Вызывается после завершения действия рисования.
        /// </summary>
        public void SaveState()
        {
            // Удаляем всё после текущего индекса (redo-история становится невалидной)
            if (_currentIndex < _history.Count - 1)
                _history.RemoveRange(_currentIndex + 1, _history.Count - _currentIndex - 1);

            _history.Add(new Snapshot
            {
                Width = _imageModel.Width,
                Height = _imageModel.Height,
                Pixels = _imageModel.GetSnapshot()
            });
            _currentIndex++;

            // Ограничиваем размер истории
            while (_history.Count > MaxHistorySize) { _history.RemoveAt(0); _currentIndex--; }
            OnHistoryChanged();
        }

        /// <summary>Откатывает последнее действие (Undo).</summary>
        public void Undo()
        {
            if (_currentIndex > 0)
            {
                _currentIndex--;
                _imageModel.RestoreSnapshot(_history[_currentIndex]);
                OnHistoryChanged();
            }
        }

        /// <summary>Повторяет отменённое действие (Redo).</summary>
        public void Redo()
        {
            if (_currentIndex < _history.Count - 1)
            {
                _currentIndex++;
                _imageModel.RestoreSnapshot(_history[_currentIndex]);
                OnHistoryChanged();
            }
        }

        /// <summary>Очищает всю историю (используется при создании нового файла или открытии).</summary>
        public void Clear()
        {
            _history.Clear();
            _currentIndex = -1;
            OnHistoryChanged();
        }

        public bool CanUndo => _currentIndex > 0;
        public bool CanRedo => _currentIndex < _history.Count - 1;

        private void OnHistoryChanged() => HistoryChanged?.Invoke(this, EventArgs.Empty);
    }
}