using System.Windows;
using System.Windows.Media;

namespace PaintX.ViewModels.Tools
{
    /// <summary>
    /// Интерфейс для всех инструментов рисования.
    /// 
    /// Архитектурное назначение:
    /// Реализует паттерн "Стратегия" — каждый инструмент это отдельная стратегия обработки
    /// событий мыши. ToolManager хранит список инструментов и делегирует события активному.
    /// 
    /// Принцип открытости-закрытости:
    /// Для добавления нового инструмента достаточно создать класс, реализующий ITool,
    /// и добавить его в ToolManager. Существующий код не меняется.
    /// 
    /// Контракт:
    /// - OnMouseDown: начало действия (начать рисовать, начать выделение, взять цвет).
    /// - OnMouseMove: продолжение действия (рисовать линию, двигать выделение).
    /// - OnMouseUp: завершение действия (закончить рисовать, зафиксировать выделение).
    /// </summary>
    public interface ITool
    {
        /// <summary>Название инструмента (для отображения в UI и выбора через ToolManager).</summary>
        string Name { get; }

        /// <summary>Вызывается при нажатии кнопки мыши.</summary>
        void OnMouseDown(Point position, Color color, double thickness);

        /// <summary>Вызывается при движении мыши с зажатой кнопкой.</summary>
        void OnMouseMove(Point position, Color color, double thickness);

        /// <summary>Вызывается при отпускании кнопки мыши.</summary>
        void OnMouseUp(Point position, Color color, double thickness);
    }
}