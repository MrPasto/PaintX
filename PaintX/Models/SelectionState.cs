using System.Windows;

namespace PaintX.Models
{
    /// <summary>
    /// Состояние инструмента выделения.
    /// 
    /// Архитектурное назначение:
    /// Хранит текущее состояние операции выделения (режим, координаты, сохранённые пиксели).
    /// Вынесен в отдельный класс для разделения ответственности: SelectionTool управляет логикой,
    /// SelectionState хранит данные. Это позволяет легко сериализовать состояние или добавить
    /// новые поля без изменения логики инструмента.
    /// 
    /// Конечный автомат режимов:
    /// None → Selecting → Selected → Moving → Selected (цикл)
    /// None → Selecting → None (отмена при малой области)
    /// Selected → None (клик вне области)
    /// Moving → Selected (CommitMove при клике вне)
    /// </summary>
    public enum SelectionMode { None, Selecting, Selected, Moving }

    public class SelectionState
    {
        /// <summary>Текущий режим конечного автомата.</summary>
        public SelectionMode Mode { get; set; } = SelectionMode.None;

        /// <summary>
        /// При Selecting/Selected — рамка выделения.
        /// При Moving — текущая позиция призрака (обновляется при перетаскивании).
        /// </summary>
        public Rect Bounds { get; set; }

        /// <summary>Исходная позиция области (для возврата при отмене).</summary>
        public Rect OriginalBounds { get; set; }

        /// <summary>Точка последнего захвата при перемещении.</summary>
        public Point DragStartPoint { get; set; }

        public Point AnchorPoint { get; set; }

        /// <summary>
        /// Пиксели оригинала, сохранённые до заполнения исходной области фоном.
        /// Хранится в режиме Moving для восстановления при отмене или фиксации перемещения.
        /// </summary>
        public byte[]? PreservedPixels { get; set; }

        /// <summary>Проверяет, находится ли точка внутри выделенной области.</summary>
        public bool Contains(Point p) => Bounds.Contains(p);

        /// <summary>
        /// Режим растяжения: какой маркер тянем (null если не тянем).
        /// Значения: "TL", "TR", "BL", "BR", "T", "B", "L", "R"
        /// </summary>
        public string? ResizeHandle { get; set; }

        /// <summary>Исходные Bounds до начала растяжения (для расчёта дельты).</summary>
        public Rect ResizeStartBounds { get; set; }

        /// <summary>Сбрасывает состояние в начальное (None).</summary>
        public void Reset()
        {
            Mode = SelectionMode.None;
            Bounds = Rect.Empty;
            OriginalBounds = Rect.Empty;
            PreservedPixels = null;
            ResizeHandle = null;
            ResizeStartBounds = Rect.Empty;
        }
    }
}