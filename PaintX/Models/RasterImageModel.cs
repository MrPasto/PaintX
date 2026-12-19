using PaintX.Models;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

/// <summary>
/// Модель растрового изображения.
/// 
/// Архитектурное назначение:
/// Реализует уровень данных (Data Access Layer) в слоистой архитектуре приложения.
/// Инкапсулирует работу с пикселями через WriteableBitmap, предоставляя высокоуровневые методы
/// для рисования, чтения и модификации изображения.
/// 
/// Принцип инкапсуляции:
/// Внутреннее устройство битмапа (адресная арифметика, Lock/Unlock, BackBuffer) скрыто.
/// Наружу торчат только понятные методы: SetPixel, DrawThickLine, FloodFill и т.д.
/// 
/// Оптимизация производительности:
/// Все операции рисования используют Bitmap.Lock()/Unlock() для прямой работы с памятью,
/// минуя накладные расходы WPF. Метод AddDirtyRect уведомляет WPF только об изменённых областях,
/// минимизируя перерисовку.
/// 
/// Формат пикселей: Bgr32 (4 байта на пиксель: Blue, Green, Red, Alpha).
/// Выбор обусловлен совместимостью с PNG, JPEG форматами изображений и отсутствием необходимости
/// в альфа-канале для базового функционала Paint.
/// </summary>
public class RasterImageModel
{
    /// <summary>
    /// WPF-представление битмапа. Привязывается к Image.Source в XAML.
    /// Private set гарантирует, что внешний код не может заменить битмап напрямую —
    /// только через методы Reset, Resize, ReplaceFromBitmapSource.
    /// </summary>
    public WriteableBitmap Bitmap { get; private set; }

    private int _width;
    private int _height;
    private int _stride; // Количество байт в одной строке пикселей (_width * 4 для Bgr32)

    public int Width => _width;
    public int Height => _height;

    /// <summary>
    /// Создаёт пустой холст заданного размера, заполненный белым цветом.
    /// </summary>
    public RasterImageModel(int width, int height)
    {
        _width = width;
        _height = height;
        _stride = _width * 4;
        Bitmap = new WriteableBitmap(_width, _height, 96, 96, PixelFormats.Bgr32, null);
        Clear(Colors.White);
    }

    /// <summary>
    /// Устанавливает цвет конкретного пикселя.
    /// 
    /// Алгоритм:
    /// 1. Проверка границ (выход за пределы холста игнорируется).
    /// 2. Блокировка памяти битмапа для безопасной записи.
    /// 3. Вычисление адреса пикселя: (y * stride) + (x * 4).
    /// 4. Запись байт B, G, R через Marshal.WriteByte.
    /// 5. Уведомление WPF об изменении области 1x1 через AddDirtyRect.
    /// 6. Разблокировка памяти в блоке finally (гарантия даже при исключении).
    /// 
    /// Используется инструментом "Пипетка" для чтения цвета (через GetPixelColor).
    /// </summary>
    public void SetPixel(int x, int y, Color color)
    {
        if (x < 0 || x >= _width || y < 0 || y >= _height) return;
        Bitmap.Lock();
        try
        {
            int pixelAddress = (y * _stride) + (x * 4);
            IntPtr backBuffer = Bitmap.BackBuffer;
            System.Runtime.InteropServices.Marshal.WriteByte(backBuffer, pixelAddress, color.B);
            System.Runtime.InteropServices.Marshal.WriteByte(backBuffer, pixelAddress + 1, color.G);
            System.Runtime.InteropServices.Marshal.WriteByte(backBuffer, pixelAddress + 2, color.R);
            Bitmap.AddDirtyRect(new Int32Rect(x, y, 1, 1));
        }
        finally { Bitmap.Unlock(); }
    }

    /// <summary>
    /// Рисует толстую линию между двумя точками.
    /// 
    /// Алгоритм:
    /// Использует алгоритм Брезенхэма для непрерывности линии без пропусков пикселей.
    /// Для каждой точки на линии рисуется квадрат thickness×thickness, создавая эффект "толстой линии".
    /// 
    /// Оптимизация:
    /// Вся линия рисуется за одну блокировку памяти (один вызов Lock/Unlock).
    /// AddDirtyRect вызывается один раз для bounding box всей линии, а не для каждого пикселя.
    /// 
    /// Используется инструментами: Карандаш, Ластик, Кисть.
    /// </summary>
    public void DrawThickLine(Point p0, Point p1, Color color, double thickness)
    {
        int x0 = (int)Math.Round(p0.X);
        int y0 = (int)Math.Round(p0.Y);
        int x1 = (int)Math.Round(p1.X);
        int y1 = (int)Math.Round(p1.Y);
        int origX0 = x0, origY0 = y0;

        int dx = Math.Abs(x1 - x0);
        int dy = Math.Abs(y1 - y0);
        int sx = (x0 < x1) ? 1 : -1;
        int sy = (y0 < y1) ? 1 : -1;
        int err = dx - dy;

        int thicknessInt = Math.Max(1, (int)Math.Round(thickness));
        int halfThickness = thicknessInt / 2;

        Bitmap.Lock();
        try
        {
            IntPtr backBuffer = Bitmap.BackBuffer;
            while (true)
            {
                // Рисуем квадрат thickness×thickness вокруг текущей точки
                for (int oy = -halfThickness; oy <= halfThickness; oy++)
                    for (int ox = -halfThickness; ox <= halfThickness; ox++)
                    {
                        int px = x0 + ox, py = y0 + oy;
                        if (px >= 0 && px < _width && py >= 0 && py < _height)
                        {
                            int a = (py * _stride) + (px * 4);
                            System.Runtime.InteropServices.Marshal.WriteByte(backBuffer, a, color.B);
                            System.Runtime.InteropServices.Marshal.WriteByte(backBuffer, a + 1, color.G);
                            System.Runtime.InteropServices.Marshal.WriteByte(backBuffer, a + 2, color.R);
                        }
                    }
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 > -dy) { err -= dy; x0 += sx; }
                if (e2 < dx) { err += dx; y0 += sy; }
            }
            // Уведомляем WPF о перерисовке bounding box всей линии
            int minX = Math.Min(origX0, x1) - halfThickness;
            int minY = Math.Min(origY0, y1) - halfThickness;
            int maxX = Math.Max(origX0, x1) + halfThickness;
            int maxY = Math.Max(origY0, y1) + halfThickness;
            int rx = Math.Max(0, minX), ry = Math.Max(0, minY);
            int rw = Math.Min(_width, maxX + 1) - rx;
            int rh = Math.Min(_height, maxY + 1) - ry;
            if (rw > 0 && rh > 0) Bitmap.AddDirtyRect(new Int32Rect(rx, ry, rw, rh));
        }
        finally { Bitmap.Unlock(); }
    }

    /// <summary>
    /// Заполняет весь холст указанным цветом.
    /// Используется при создании нового файла и очистке.
    /// </summary>
    public void Clear(Color color)
    {
        byte[] pixels = new byte[_height * _stride];
        for (int i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = color.B; pixels[i + 1] = color.G;
            pixels[i + 2] = color.R; pixels[i + 3] = 255;
        }
        Bitmap.WritePixels(new Int32Rect(0, 0, _width, _height), pixels, _stride, 0);
    }

    public void ClearWhite() => Clear(Colors.White);

    /// <summary>
    /// Полностью пересоздаёт холст заданного размера, заполненный белым.
    /// Используется при создании нового файла (Ctrl+N).
    /// </summary>
    public void Reset(int width, int height)
    {
        Bitmap = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgr32, null);
        _width = width; _height = height; _stride = width * 4;
        Clear(Colors.White);
    }

    /// <summary>
    /// Меняет размер холста. Содержимое сохраняется в позиции (offsetX, offsetY),
    /// новая область заполняется белым.
    /// 
    /// Алгоритм:
    /// 1. Создаём новый битмап нужного размера.
    /// 2. Заполняем его белым (иначе пустые области будут чёрными из-за нулевых байт).
    /// 3. Копируем старое содержимое со сдвигом (offsetX, offsetY).
    /// 4. Заменяем старый битмап новым.
    /// 
    /// Используется при изменении размера через диалог или маркеры.
    /// </summary>
    public void Resize(int newWidth, int newHeight, int offsetX = 0, int offsetY = 0)
    {
        if (newWidth <= 0 || newHeight <= 0) return;

        var newBitmap = new WriteableBitmap(newWidth, newHeight, 96, 96, PixelFormats.Bgr32, null);
        int newStride = newWidth * 4;

        // Заполняем ВЕСЬ новый массив белым
        byte[] newPixels = new byte[newHeight * newStride];
        for (int i = 0; i < newPixels.Length; i += 4)
        {
            newPixels[i] = 255; newPixels[i + 1] = 255;
            newPixels[i + 2] = 255; newPixels[i + 3] = 255;
        }

        // Копируем старое содержимое со сдвигом
        int oldStride = _width * 4;
        byte[] oldPixels = new byte[_height * oldStride];
        Bitmap.CopyPixels(oldPixels, oldStride, 0);
        for (int y = 0; y < _height; y++)
        {
            int destY = y + offsetY;
            if (destY < 0 || destY >= newHeight) continue;
            for (int x = 0; x < _width; x++)
            {
                int destX = x + offsetX;
                if (destX < 0 || destX >= newWidth) continue;
                int src = y * oldStride + x * 4;
                int dst = destY * newStride + destX * 4;
                newPixels[dst] = oldPixels[src];
                newPixels[dst + 1] = oldPixels[src + 1];
                newPixels[dst + 2] = oldPixels[src + 2];
                newPixels[dst + 3] = oldPixels[src + 3];
            }
        }
        newBitmap.WritePixels(new Int32Rect(0, 0, newWidth, newHeight), newPixels, newStride, 0);
        Bitmap = newBitmap;
        _width = newWidth; _height = newHeight; _stride = newStride;
    }

    /// <summary>
    /// Создаёт снимок текущего состояния битмапа (массив байт пикселей).
    /// Используется HistoryManager для сохранения состояния перед изменениями.
    /// </summary>
    public byte[] GetSnapshot()
    {
        byte[] pixels = new byte[_height * _stride];
        Bitmap.CopyPixels(pixels, _stride, 0);
        return pixels;
    }

    /// <summary>
    /// Заменяет содержимое битмапа на изображение из файла (меняет размер холста).
    /// Используется при открытии файла.
    /// </summary>
    public void ReplaceFromBitmapSource(BitmapSource source)
    {
        var converted = new FormatConvertedBitmap(source, PixelFormats.Bgr32, null, 0);
        int w = converted.PixelWidth, h = converted.PixelHeight;
        int stride = w * 4;
        byte[] pixels = new byte[h * stride];
        converted.CopyPixels(pixels, stride, 0);
        Bitmap = new WriteableBitmap(w, h, 96, 96, PixelFormats.Bgr32, null);
        Bitmap.WritePixels(new Int32Rect(0, 0, w, h), pixels, stride, 0);
        _width = w; _height = h; _stride = stride;
    }

    /// <summary>
    /// Восстанавливает холст из снимка. Пересоздаёт Bitmap, если размеры не совпадают.
    /// Используется HistoryManager для Undo/Redo.
    /// </summary>
    public void RestoreSnapshot(Snapshot snapshot)
    {
        if (snapshot.Width != _width || snapshot.Height != _height)
        {
            Bitmap = new WriteableBitmap(snapshot.Width, snapshot.Height, 96, 96, PixelFormats.Bgr32, null);
            _width = snapshot.Width; _height = snapshot.Height; _stride = snapshot.Width * 4;
        }
        Bitmap.WritePixels(new Int32Rect(0, 0, _width, _height), snapshot.Pixels, _stride, 0);
    }

    /// <summary>
    /// Читает пиксели прямоугольной области холста.
    /// Возвращает массив полного размера, заполняя области за пределами холста белым.
    /// 
    /// Используется инструментом "Выделение" для сохранения содержимого перед перемещением.
    /// </summary>
    public byte[] GetRegionPixels(Rect region)
    {
        int x = (int)region.X;
        int y = (int)region.Y;
        int w = (int)region.Width;
        int h = (int)region.Height;

        if (w <= 0 || h <= 0) return Array.Empty<byte>();

        // Создаём массив полного размера
        byte[] result = new byte[h * w * 4];
        int resultStride = w * 4;

        // Заполняем белым по умолчанию
        for (int i = 0; i < result.Length; i += 4)
        {
            result[i] = 255;     // B
            result[i + 1] = 255; // G
            result[i + 2] = 255; // R
            result[i + 3] = 255; // A
        }

        // Вычисляем пересечение с холстом
        int srcX = Math.Max(0, x);
        int srcY = Math.Max(0, y);
        int endX = Math.Min(_width, x + w);
        int endY = Math.Min(_height, y + h);

        if (endX <= srcX || endY <= srcY) return result; // полностью за пределами

        Bitmap.Lock();
        try
        {
            IntPtr backBuffer = Bitmap.BackBuffer;
            for (int row = srcY; row < endY; row++)
            {
                int srcOffset = row * _stride + srcX * 4;
                int dstRow = row - y;
                int dstCol = srcX - x;
                int dstOffset = dstRow * resultStride + dstCol * 4;
                int copyWidth = (endX - srcX) * 4;

                for (int i = 0; i < copyWidth; i++)
                    result[dstOffset + i] = System.Runtime.InteropServices.Marshal.ReadByte(backBuffer, srcOffset + i);
            }
        }
        finally { Bitmap.Unlock(); }

        return result;
    }

    /// <summary>
    /// Заполняет прямоугольную область указанным цветом.
    /// Используется для очистки области после перемещения выделения.
    /// </summary>
    public void FillRegion(Rect region, Color color)
    {
        int x = (int)region.X;
        int y = (int)region.Y;
        int w = (int)region.Width;
        int h = (int)region.Height;

        x = Math.Max(0, x); y = Math.Max(0, y);
        w = Math.Min(w, _width - x); h = Math.Min(h, _height - y);
        if (w <= 0 || h <= 0) return;

        int stride = w * 4;
        byte[] pixels = new byte[h * stride];
        for (int i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = color.B; pixels[i + 1] = color.G;
            pixels[i + 2] = color.R; pixels[i + 3] = 255;
        }
        Bitmap.WritePixels(new Int32Rect(x, y, w, h), pixels, stride, 0);
    }

    /// <summary>
    /// Вставляет пиксели из буфера в холст в позицию (x, y) с обрезкой по границам.
    /// Используется для фиксации перемещения выделения и вставки из буфера обмена.
    /// </summary>
    public void PasteRegion(byte[]? pixels, int width, int height, int x, int y)
    {
        if (pixels == null || width <= 0 || height <= 0) return;

        int srcStride = width * 4;
        int dstX = x, dstY = y;
        int srcStartX = 0, srcStartY = 0;
        int copyW = width, copyH = height;

        // Обрезаем по левому/верхнему краю
        if (dstX < 0) { srcStartX = -dstX; copyW -= srcStartX; dstX = 0; }
        if (dstY < 0) { srcStartY = -dstY; copyH -= srcStartY; dstY = 0; }
        // Обрезаем по правому/нижнему краю
        if (dstX + copyW > _width) copyW = _width - dstX;
        if (dstY + copyH > _height) copyH = _height - dstY;
        if (copyW <= 0 || copyH <= 0) return;

        int dstStride = copyW * 4;
        byte[] region = new byte[copyH * dstStride];
        for (int row = 0; row < copyH; row++)
        {
            int srcOffset = (srcStartY + row) * srcStride + srcStartX * 4;
            int dstOffset = row * dstStride;
            Array.Copy(pixels, srcOffset, region, dstOffset, dstStride);
        }
        Bitmap.WritePixels(new Int32Rect(dstX, dstY, copyW, copyH), region, dstStride, 0);
    }

    /// <summary>
    /// Масштабирует массив пикселей из исходного размера в целевой (алгоритм nearest neighbor).
    /// 
    /// Алгоритм:
    /// Для каждого пикселя в целевом изображении находим ближайший пиксель в источнике
    /// по формуле: srcX = dstX * srcWidth / dstWidth.
    /// 
    /// Преимущества:
    /// - Быстрый (O(dstWidth * dstHeight)).
    /// - Даёт чёткие пиксели без размытия (хорошо для пиксель-арта).
    /// 
    /// Используется при растяжении выделения маркерами.
    /// </summary>
    public static byte[] ScalePixels(byte[] sourcePixels, int srcWidth, int srcHeight, int dstWidth, int dstHeight)
    {
        if (sourcePixels == null || srcWidth <= 0 || srcHeight <= 0 || dstWidth <= 0 || dstHeight <= 0)
            return Array.Empty<byte>();

        int srcStride = srcWidth * 4;
        int dstStride = dstWidth * 4;
        byte[] result = new byte[dstHeight * dstStride];

        for (int dstY = 0; dstY < dstHeight; dstY++)
        {
            int srcY = (int)((double)dstY * srcHeight / dstHeight);
            if (srcY >= srcHeight) srcY = srcHeight - 1;

            for (int dstX = 0; dstX < dstWidth; dstX++)
            {
                int srcX = (int)((double)dstX * srcWidth / dstWidth);
                if (srcX >= srcWidth) srcX = srcWidth - 1;

                int srcOffset = srcY * srcStride + srcX * 4;
                int dstOffset = dstY * dstStride + dstX * 4;

                result[dstOffset] = sourcePixels[srcOffset];
                result[dstOffset + 1] = sourcePixels[srcOffset + 1];
                result[dstOffset + 2] = sourcePixels[srcOffset + 2];
                result[dstOffset + 3] = sourcePixels[srcOffset + 3];
            }
        }

        return result;
    }

    /// <summary>
    /// Возвращает цвет пикселя в координатах (x, y).
    /// Используется инструментом "Пипетка".
    /// </summary>
    public Color GetPixelColor(int x, int y)
    {
        if (x < 0 || x >= _width || y < 0 || y >= _height)
            return Colors.Transparent;

        Bitmap.Lock();
        try
        {
            int pixelAddress = (y * _stride) + (x * 4);
            IntPtr backBuffer = Bitmap.BackBuffer;
            byte b = System.Runtime.InteropServices.Marshal.ReadByte(backBuffer, pixelAddress);
            byte g = System.Runtime.InteropServices.Marshal.ReadByte(backBuffer, pixelAddress + 1);
            byte r = System.Runtime.InteropServices.Marshal.ReadByte(backBuffer, pixelAddress + 2);
            return Color.FromRgb(r, g, b);
        }
        finally { Bitmap.Unlock(); }
    }

    /// <summary>
    /// Заливка области (Flood Fill) алгоритмом BFS (поиск в ширину).
    /// Заполняет связную область цвета targetColor новым цветом fillColor.
    /// 
    /// Алгоритм:
    /// 1. Начинаем с точки (startX, startY), запоминаем её цвет (targetColor).
    /// 2. Если targetColor == fillColor, выходим (уже нужный цвет).
    /// 3. Используем очередь для BFS: добавляем начальную точку.
    /// 4. Для каждой точки из очереди:
    ///    a. Записываем fillColor.
    ///    b. Проверяем 4 соседа (вверх, вниз, влево, вправо).
    ///    c. Если сосед имеет targetColor и не посещён — добавляем в очередь.
    /// 5. Повторяем до опустошения очереди.
    /// 
    /// Преимущества BFS перед DFS (рекурсия):
    /// - Не переполняет стек на больших областях.
    /// - Гарантированно завершается.
    /// 
    /// Используется инструментом "Заливка".
    /// </summary>
    public void FloodFill(int startX, int startY, Color fillColor)
    {
        if (startX < 0 || startX >= _width || startY < 0 || startY >= _height) return;

        Color targetColor = GetPixelColor(startX, startY);
        if (targetColor == fillColor) return;

        Bitmap.Lock();
        try
        {
            var queue = new Queue<(int x, int y)>();
            var visited = new bool[_width * _height];
            queue.Enqueue((startX, startY));
            visited[startY * _width + startX] = true;

            IntPtr backBuffer = Bitmap.BackBuffer;

            while (queue.Count > 0)
            {
                var (x, y) = queue.Dequeue();
                int pixelAddress = (y * _stride) + (x * 4);

                System.Runtime.InteropServices.Marshal.WriteByte(backBuffer, pixelAddress, fillColor.B);
                System.Runtime.InteropServices.Marshal.WriteByte(backBuffer, pixelAddress + 1, fillColor.G);
                System.Runtime.InteropServices.Marshal.WriteByte(backBuffer, pixelAddress + 2, fillColor.R);

                int[] dx = { -1, 1, 0, 0 };
                int[] dy = { 0, 0, -1, 1 };
                for (int i = 0; i < 4; i++)
                {
                    int nx = x + dx[i], ny = y + dy[i];
                    if (nx < 0 || nx >= _width || ny < 0 || ny >= _height) continue;
                    int idx = ny * _width + nx;
                    if (visited[idx]) continue;

                    int neighborAddr = (ny * _stride) + (nx * 4);
                    byte nb = System.Runtime.InteropServices.Marshal.ReadByte(backBuffer, neighborAddr);
                    byte ng = System.Runtime.InteropServices.Marshal.ReadByte(backBuffer, neighborAddr + 1);
                    byte nr = System.Runtime.InteropServices.Marshal.ReadByte(backBuffer, neighborAddr + 2);

                    if (nb == targetColor.B && ng == targetColor.G && nr == targetColor.R)
                    {
                        visited[idx] = true;
                        queue.Enqueue((nx, ny));
                    }
                }
            }

            Bitmap.AddDirtyRect(new Int32Rect(0, 0, _width, _height));
        }
        finally { Bitmap.Unlock(); }
    }

    /// <summary>
    /// Рисует повёрнутый прямоугольник (штамп) вокруг центра (cx, cy).
    /// Используется для каллиграфических кистей.
    /// 
    /// Алгоритм:
    /// Для каждой точки (x, y) в прямоугольнике width×height:
    /// 1. Поворачиваем на угол angleRadians: rx = x*cos - y*sin, ry = x*sin + y*cos.
    /// 2. Смещаем к центру: px = cx + rx, py = cy + ry.
    /// 3. Если точка в пределах холста — записываем цвет.
    /// 
    /// Используется инструментами "Каллиграф. кисть 1" (45°) и "Каллиграф. кисть 2" (-45°).
    /// </summary>
    public void DrawRotatedStamp(int cx, int cy, int width, int height, double angleRadians, Color color)
    {
        double cos = Math.Cos(angleRadians);
        double sin = Math.Sin(angleRadians);

        Bitmap.Lock();
        try
        {
            IntPtr backBuffer = Bitmap.BackBuffer;

            for (int y = -height / 2; y <= height / 2; y++)
            {
                for (int x = -width / 2; x <= width / 2; x++)
                {
                    int rx = (int)(x * cos - y * sin);
                    int ry = (int)(x * sin + y * cos);

                    int px = cx + rx, py = cy + ry;
                    if (px >= 0 && px < _width && py >= 0 && py < _height)
                    {
                        int pixelAddress = (py * _stride) + (px * 4);
                        System.Runtime.InteropServices.Marshal.WriteByte(backBuffer, pixelAddress, color.B);
                        System.Runtime.InteropServices.Marshal.WriteByte(backBuffer, pixelAddress + 1, color.G);
                        System.Runtime.InteropServices.Marshal.WriteByte(backBuffer, pixelAddress + 2, color.R);
                    }
                }
            }

            int minX = Math.Max(0, cx - Math.Max(width, height));
            int minY = Math.Max(0, cy - Math.Max(width, height));
            int maxX = Math.Min(_width, cx + Math.Max(width, height) + 1);
            int maxY = Math.Min(_height, cy + Math.Max(width, height) + 1);
            if (maxX > minX && maxY > minY)
                Bitmap.AddDirtyRect(new Int32Rect(minX, minY, maxX - minX, maxY - minY));
        }
        finally { Bitmap.Unlock(); }
    }

    /// <summary>
    /// Рисует случайные точки в радиусе вокруг центра (распылитель).
    /// 
    /// Алгоритм:
    /// Для каждой из density точек:
    /// 1. Генерируем случайный угол (0..2π) и радиус (0..radius).
    /// 2. Вычисляем координаты: px = cx + r*cos(angle), py = cy + r*sin(angle).
    /// 3. Если точка в пределах холста — записываем цвет.
    /// 
    /// Параметры:
    /// - radius: радиус распыления (пропорционален thickness).
    /// - density: количество точек за один вызов (пропорционально thickness).
    /// 
    /// Используется инструментом "Распылитель".
    /// </summary>
    public void DrawSpray(int cx, int cy, int radius, int density, Color color)
    {
        var random = new Random();

        Bitmap.Lock();
        try
        {
            IntPtr backBuffer = Bitmap.BackBuffer;

            for (int i = 0; i < density; i++)
            {
                double angle = random.NextDouble() * 2 * Math.PI;
                double r = random.NextDouble() * radius;
                int px = cx + (int)(r * Math.Cos(angle));
                int py = cy + (int)(r * Math.Sin(angle));

                if (px >= 0 && px < _width && py >= 0 && py < _height)
                {
                    int pixelAddress = (py * _stride) + (px * 4);
                    System.Runtime.InteropServices.Marshal.WriteByte(backBuffer, pixelAddress, color.B);
                    System.Runtime.InteropServices.Marshal.WriteByte(backBuffer, pixelAddress + 1, color.G);
                    System.Runtime.InteropServices.Marshal.WriteByte(backBuffer, pixelAddress + 2, color.R);
                }
            }

            int minX = Math.Max(0, cx - radius);
            int minY = Math.Max(0, cy - radius);
            int maxX = Math.Min(_width, cx + radius + 1);
            int maxY = Math.Min(_height, cy + radius + 1);
            if (maxX > minX && maxY > minY)
                Bitmap.AddDirtyRect(new Int32Rect(minX, minY, maxX - minX, maxY - minY));
        }
        finally { Bitmap.Unlock(); }
    }
}