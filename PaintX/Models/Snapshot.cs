namespace PaintX.Models
{
    /// <summary>
    /// Снимок состояния холста: размеры + пиксели.
    /// 
    /// Архитектурное назначение:
    /// Value Object для хранения состояния холста в HistoryManager.
    /// Хранит размеры отдельно от пикселей, чтобы корректно восстанавливать холст
    /// при изменении размера (Undo после Resize).
    /// 
    /// Принцип надёжности:
    /// Если размеры снимка не совпадают с текущим холстом, RestoreSnapshot пересоздаёт Bitmap,
    /// предотвращая падение при WritePixels с несовпадающими размерами.
    /// </summary>
    public class Snapshot
    {
        public int Width { get; set; }
        public int Height { get; set; }
        public byte[] Pixels { get; set; } = System.Array.Empty<byte>();
    }
}