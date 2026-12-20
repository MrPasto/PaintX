using PaintX.Models;
using PaintX.ViewModels.Tools;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PaintX.ViewModels
{
    /// <summary>
    /// Главная ViewModel приложения PaintX.
    /// 
    /// Архитектурное назначение:
    /// Реализует паттерн MVVM (Model-View-ViewModel). ViewModel выступает посредником между
    /// View (UI) и Model (RasterImageModel), координируя все операции приложения.
    /// 
    /// Принцип разделения ответственности:
    /// - Model (RasterImageModel): хранит пиксели, предоставляет методы рисования.
    /// - ViewModel (MainViewModel): управляет состоянием приложения, обрабатывает команды.
    /// - View (MainWindow): отображает данные, пересылает события мыши в ViewModel.
    /// 
    /// ViewModel НЕ знает о конкретных UI-элементах (Button, Image). Она оперирует данными
    /// (Color, Thickness, ZoomIndex) и событиями (SelectionChanged, GhostUpdated).
    /// View подписывается на эти события и обновляет UI.
    /// 
    /// Реализует INotifyPropertyChanged для двусторонней привязки данных (data binding).
    /// При изменении свойства вызывается OnPropertyChanged, и WPF автоматически обновляет
    /// все привязанные элементы UI.
    /// </summary>
    public class MainViewModel : INotifyPropertyChanged
    {
        // ===== Зависимости =====
        private readonly ToolManager _toolManager;
        private readonly RasterImageModel _imageModel;
        private readonly SelectionState _selectionState = new SelectionState();
        private SelectionTool _selectionTool;
        private readonly HistoryManager _historyManager;
        public SelectionState SelectionState => _selectionState;

        // ===== Состояние приложения =====
        private Color _color1, _color2; // Основной и фоновый цвета
        private double _thickness;       // Толщина линии
        private string _currentToolName; // Название активного инструмента
        private readonly ObservableCollection<SolidColorBrush> _recentColors; // История цветов
        public ObservableCollection<SolidColorBrush> RecentColors => _recentColors;
        private bool _canUndo, _canRedo; // Состояние кнопок Undo/Redo
        private bool _isDirty;           // Флаг несохранённых изменений
        private string _selectedTab = "Home"; // Активная вкладка (Home/View)
        private bool _showStatusBar = true;   // Видимость строки состояния
        private string _lastSavedPath = null!; // Путь последнего сохранения

        // ===== Настройки масштаба =====
        public double[] ThicknessOptions { get; } = { 1, 3, 5, 8, 10 };
        private static readonly double[] ZoomLevels = { 12.5, 25, 50, 100, 200, 300, 400, 500, 600, 700, 800 };
        private int _zoomIndex = 3; // 100% по умолчанию

        // ===== События для View =====
        public event Action? SelectionChanged; // Изменение состояния выделения
        public event Action? GhostUpdated;     // Обновление призрака при перемещении
        public event Action? ZoomChanged;      // Изменение масштаба

        /// <summary>
        /// Конструктор: инициализирует все компоненты приложения.
        /// 
        /// Порядок инициализации:
        /// 1. Создаём модель (холст 1920×1080).
        /// 2. Инициализируем цвета и толщину по умолчанию.
        /// 3. Создаём менеджер инструментов и регистрируем все инструменты.
        /// 4. Создаём менеджер истории и сохраняем начальное состояние.
        /// 
        /// Принцип внедрения зависимостей:
        /// Все зависимости (ToolManager, HistoryManager) создаются внутри ViewModel,
        /// но могли бы быть переданы через конструктор для тестирования.
        /// </summary>
        public MainViewModel()
        {
            _imageModel = new RasterImageModel(1920, 1080);
            _color1 = Colors.Black; _color2 = Colors.White; _thickness = 5.0;

            // Инициализация истории цветов (9 белых ячеек)
            _recentColors = new ObservableCollection<SolidColorBrush>();
            for (int i = 0; i < 9; i++) _recentColors.Add(new SolidColorBrush(Colors.White));

            // Регистрация инструментов в ToolManager
            _toolManager = new ToolManager(_imageModel);
            _toolManager.AddTool(new PencilTool(_imageModel));
            _toolManager.AddTool(new EraserTool(_imageModel));
            _toolManager.AddTool(new FloodFillTool(_imageModel));
            _toolManager.AddTool(new EyedropperTool(_imageModel, c => { Color1 = c; SelectPencil(); }));
            _toolManager.AddTool(new BrushTool(_imageModel));
            _toolManager.AddTool(new CalligraphyBrushTool1(_imageModel));
            _toolManager.AddTool(new CalligraphyBrushTool2(_imageModel));
            _toolManager.AddTool(new SprayTool(_imageModel));
            _selectionTool = new SelectionTool(_selectionState, _imageModel, () => _color2);
            _toolManager.AddTool(_selectionTool);
            _toolManager.SelectTool("Карандаш");
            _currentToolName = "Карандаш";

            // Инициализация истории
            _historyManager = new HistoryManager(_imageModel);
            _historyManager.HistoryChanged += (s, e) => UpdateHistoryButtons();
            _historyManager.SaveState();
            _isDirty = false;
        }

        // ===== Свойства для привязки к UI =====

        /// <summary>Текущее изображение холста (привязывается к Image.Source).</summary>
        public WriteableBitmap CurrentImage => _imageModel.Bitmap;

        public int CanvasWidth => _imageModel.Width;
        public int CanvasHeight => _imageModel.Height;
        public string CanvasSize => $"{CanvasWidth} × {CanvasHeight} px";

        public string CurrentToolName { get => _currentToolName; private set { _currentToolName = value; OnPropertyChanged(); } }
        public Color Color1 { get => _color1; set { _color1 = value; OnPropertyChanged(); } }
        public Color Color2 { get => _color2; set { _color2 = value; OnPropertyChanged(); } }
        public double Thickness { get => _thickness; set { _thickness = value; OnPropertyChanged(); } }
        public string LastSavedPath => _lastSavedPath;

        public string SelectedTab { get => _selectedTab; set { _selectedTab = value; OnPropertyChanged(); } }
        public bool ShowStatusBar { get => _showStatusBar; set { _showStatusBar = value; OnPropertyChanged(); } }
        public bool CanUndo { get => _canUndo; private set { _canUndo = value; OnPropertyChanged(); } }
        public bool CanRedo { get => _canRedo; private set { _canRedo = value; OnPropertyChanged(); } }

        /// <summary>
        /// Индекс текущего масштаба в массиве ZoomLevels.
        /// Привязывается к Slider на панели.
        /// </summary>
        public int ZoomIndex
        {
            get => _zoomIndex;
            set
            {
                if (value < 0) value = 0;
                if (value >= ZoomLevels.Length) value = ZoomLevels.Length - 1;
                if (_zoomIndex == value) return;
                _zoomIndex = value;
                OnPropertyChanged(); OnPropertyChanged(nameof(ZoomPercent)); OnPropertyChanged(nameof(ZoomFactor));
                ZoomChanged?.Invoke();
            }
        }

        public string ZoomPercent => $"{ZoomLevels[_zoomIndex]:G}%";
        public double ZoomFactor => ZoomLevels[_zoomIndex] / 100.0;

        public void ZoomIn() => ZoomIndex = _zoomIndex + 1;
        public void ZoomOut() => ZoomIndex = _zoomIndex - 1;

        // ===== Операции с историей =====

        /// <summary>Откатить последнее действие (Ctrl+Z).</summary>
        public void Undo()
        {
            _historyManager.Undo();
            _selectionState.Reset(); // Сбрасываем выделение при Undo
            SelectionChanged?.Invoke();
            NotifyCanvasChanged();
        }

        /// <summary>Повторить отменённое действие (Ctrl+Y).</summary>
        public void Redo()
        {
            _historyManager.Redo();
            _selectionState.Reset();
            SelectionChanged?.Invoke();
            NotifyCanvasChanged();
        }

        private void UpdateHistoryButtons()
        {
            CanUndo = _historyManager.CanUndo;
            CanRedo = _historyManager.CanRedo;
        }

        private void NotifyCanvasChanged()
        {
            OnPropertyChanged(nameof(CurrentImage));
            OnPropertyChanged(nameof(CanvasWidth));
            OnPropertyChanged(nameof(CanvasHeight));
            OnPropertyChanged(nameof(CanvasSize));
        }

        // ===== Операции с файлами =====

        /// <summary>
        /// Изменяет размер холста.
        /// Вызывается из диалога ResizeDialog или маркеров изменения размера.
        /// </summary>
        public void ResizeCanvas(int newWidth, int newHeight, int offsetX = 0, int offsetY = 0)
        {
            _imageModel.Resize(newWidth, newHeight, offsetX, offsetY);
            NotifyCanvasChanged();
            _isDirty = true;
        }

        /// <summary>
        /// Создаёт новый пустой файл (1920×1080).
        /// Сбрасывает все настройки к значениям по умолчанию.
        /// </summary>
        public void NewFile()
        {
            _imageModel.Reset(1920, 1080);
            _historyManager.Clear();
            _historyManager.SaveState();
            _color1 = Colors.Black; _color2 = Colors.White; _thickness = 5.0; _zoomIndex = 3;
            _lastSavedPath = null!; _isDirty = false;
            OnPropertyChanged(nameof(Color1)); OnPropertyChanged(nameof(Color2));
            OnPropertyChanged(nameof(Thickness)); OnPropertyChanged(nameof(ZoomIndex));
            OnPropertyChanged(nameof(ZoomPercent)); OnPropertyChanged(nameof(ZoomFactor));
            NotifyCanvasChanged();
            _selectionState.Reset();
            SelectionChanged?.Invoke();
        }

        /// <summary>
        /// Открывает изображение из файла.
        /// Меняет размер холста под размер изображения.
        /// </summary>
        public void OpenFile(string filePath)
        {
            try
            {
                using var stream = System.IO.File.OpenRead(filePath);
                var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                if (decoder.Frames.Count > 0)
                {
                    _imageModel.ReplaceFromBitmapSource(decoder.Frames[0]);
                    _historyManager.Clear();
                    _historyManager.SaveState();
                    _lastSavedPath = filePath; _isDirty = false;
                    NotifyCanvasChanged();
                    _selectionState.Reset();
                    SelectionChanged?.Invoke();
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Ошибка открытия файла: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>Сохраняет изображение в файл (PNG или JPEG).</summary>
        public bool SaveFile(string filePath)
        {
            try
            {
                BitmapEncoder encoder = System.IO.Path.GetExtension(filePath).ToLower() is ".jpg" or ".jpeg"
                    ? new JpegBitmapEncoder() : new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(_imageModel.Bitmap));
                using var stream = System.IO.File.Create(filePath);
                encoder.Save(stream);
                _lastSavedPath = filePath; _isDirty = false;
                return true;
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Ошибка сохранения файла: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        public bool SaveToLastPath() => _lastSavedPath != null && SaveFile(_lastSavedPath);
        public bool HasUnsavedChanges() => _isDirty;
        public void ClearDirtyFlag() => _isDirty = false;

        /// <summary>
        /// Добавляет цвет в историю последних выбранных цветов.
        /// Новый цвет встаёт в начало; если его уже нет в списке — последний удаляется.
        /// Максимум 9 цветов (как в Paint).
        /// </summary>
        public void AddRecentColor(Color color)
        {
            var brush = new SolidColorBrush(color);
            var existing = _recentColors.FirstOrDefault(b => b.Color == color);
            if (existing != null) _recentColors.Remove(existing);
            _recentColors.Insert(0, brush);
            while (_recentColors.Count > 9) _recentColors.RemoveAt(_recentColors.Count - 1);
        }

        // ===== Выбор инструментов =====

        public void SelectPencil()
        {
            _toolManager.SelectTool("Карандаш");
            CurrentToolName = "Карандаш";
            ClearSelectionIfAny();
        }

        public void SelectEraser()
        {
            _toolManager.SelectTool("Ластик");
            CurrentToolName = "Ластик";
            ClearSelectionIfAny();
        }

        public void SelectFloodFill()
        {
            _toolManager.SelectTool("Заливка");
            CurrentToolName = "Заливка";
            ClearSelectionIfAny();
        }

        public void SelectEyedropper()
        {
            _toolManager.SelectTool("Пипетка");
            CurrentToolName = "Пипетка";
            ClearSelectionIfAny();
        }

        public void SelectBrush()
        {
            _toolManager.SelectTool("Кисть");
            CurrentToolName = "Кисть";
            ClearSelectionIfAny();
        }

        public void SelectCalligraphyBrush1()
        {
            _toolManager.SelectTool("Каллиграф. кисть 1");
            CurrentToolName = "Каллиграф. кисть 1";
            ClearSelectionIfAny();
        }

        public void SelectCalligraphyBrush2()
        {
            _toolManager.SelectTool("Каллиграф. кисть 2");
            CurrentToolName = "Каллиграф. кисть 2";
            ClearSelectionIfAny();
        }

        public void SelectSpray()
        {
            _toolManager.SelectTool("Распылитель");
            CurrentToolName = "Распылитель";
            ClearSelectionIfAny();
        }

        public void SelectRect()
        {
            _toolManager.SelectTool("Выделение");
            CurrentToolName = "Выделение";
        }

        /// <summary>Снимает активное выделение (если оно есть).</summary>
        private void ClearSelectionIfAny()
        {
            if (_selectionState.Mode != SelectionMode.None)
            {
                _selectionState.Reset();
                SelectionChanged?.Invoke();
            }
        }

        // ===== Обработка событий мыши =====

        /// <summary>
        /// Обработчик MouseDown на холсте.
        /// Делегирует событие активному инструменту через ToolManager.
        /// </summary>
        public void OnCanvasMouseDown(double x, double y)
        {
            var pos = new System.Windows.Point(x, y);
            Color activeColor = (_currentToolName == "Ластик") ? _color2 : _color1;
            _toolManager.HandleMouseDown(pos, activeColor, _thickness);
            if (_currentToolName == "Выделение")
                SelectionChanged?.Invoke();
        }

        public void OnCanvasMouseMove(double x, double y)
        {
            Color activeColor = (_currentToolName == "Ластик") ? _color2 : _color1;
            _toolManager.HandleMouseMove(new System.Windows.Point(x, y), activeColor, _thickness);
            if (_currentToolName == "Выделение")
            {
                SelectionChanged?.Invoke();
                if (_selectionState.Mode == SelectionMode.Moving)
                    GhostUpdated?.Invoke();
            }
        }

        public void OnCanvasMouseUp(double x, double y)
        {
            var pos = new System.Windows.Point(x, y);
            var wasMoving = _selectionState.Mode == SelectionMode.Moving;
            Color activeColor = (_currentToolName == "Ластик") ? _color2 : _color1;
            _toolManager.HandleMouseUp(pos, activeColor, _thickness);

            if (_currentToolName == "Выделение")
            {
                if (wasMoving) { _historyManager.SaveState(); _isDirty = true; }
                SelectionChanged?.Invoke();
            }
            else
            {
                _historyManager.SaveState();
                _isDirty = true;
            }
        }

        // ===== Операции с выделением =====

        public void SelectAll()
        {
            _toolManager.SelectTool("Выделение");
            CurrentToolName = "Выделение";
            _selectionTool.SelectAll(_imageModel.Width, _imageModel.Height);
            SelectionChanged?.Invoke();
        }

        /// <summary>
        /// Отменяет выделение. Если идёт перемещение — возвращает пиксели на исходное место.
        /// </summary>
        public void CancelSelection()
        {
            if (_selectionState.Mode == SelectionMode.Moving && _selectionState.PreservedPixels != null)
            {
                int w = (int)_selectionState.OriginalBounds.Width;
                int h = (int)_selectionState.OriginalBounds.Height;
                _imageModel.PasteRegion(_selectionState.PreservedPixels, w, h,
                    (int)_selectionState.OriginalBounds.X, (int)_selectionState.OriginalBounds.Y);
            }
            _selectionState.Reset();
            SelectionChanged?.Invoke();
        }

        public void DeleteSelection()
        {
            if (_selectionState.Mode != SelectionMode.Selected) return;
            _imageModel.FillRegion(_selectionState.Bounds, _color2);
            _selectionState.Reset();
            _historyManager.SaveState();
            _isDirty = true;
            SelectionChanged?.Invoke();
        }

        /// <summary>Создаёт BitmapSource из прямоугольной области холста.</summary>
        private WriteableBitmap? CreateBitmapFromRegion(Rect region)
        {
            int w = (int)region.Width, h = (int)region.Height;
            if (w <= 0 || h <= 0) return null;
            byte[] pixels = _imageModel.GetRegionPixels(region);
            if (pixels.Length == 0) return null;
            var bmp = new WriteableBitmap(w, h, 96, 96, PixelFormats.Bgr32, null);
            bmp.WritePixels(new Int32Rect(0, 0, w, h), pixels, w * 4, 0);
            return bmp;
        }

        /// <summary>
        /// Копирует выделенную область в системный буфер обмена Windows.
        /// Выделение НЕ сбрасывается (как в Paint).
        /// </summary>
        public void CopySelection()
        {
            if (_selectionState.Mode != SelectionMode.Selected) return;
            var bmp = CreateBitmapFromRegion(_selectionState.Bounds);
            if (bmp != null)
            {
                try { System.Windows.Clipboard.SetImage(bmp); }
                catch { /* буфер занят другим процессом — молча пропускаем */ }
            }
        }

        /// <summary>
        /// Вырезает выделенную область: копирует в буфер и заполняет область фоном.
        /// </summary>
        public void CutSelection()
        {
            if (_selectionState.Mode != SelectionMode.Selected) return;
            var bmp = CreateBitmapFromRegion(_selectionState.Bounds);
            if (bmp != null)
            {
                try { System.Windows.Clipboard.SetImage(bmp); }
                catch { }
            }
            _imageModel.FillRegion(_selectionState.Bounds, _color2);
            _selectionState.Reset();
            _historyManager.SaveState();
            _isDirty = true;
            SelectionChanged?.Invoke();
        }

        /// <summary>Возвращает ghost-битмап для отображения при перемещении.</summary>
        public WriteableBitmap? GetGhostBitmap()
        {
            if (_selectionState.Mode != SelectionMode.Moving) return null;
            if (_selectionState.PreservedPixels == null) return null;

            int w = (int)_selectionState.OriginalBounds.Width;
            int h = (int)_selectionState.OriginalBounds.Height;
            if (w <= 0 || h <= 0) return null;

            var bmp = new WriteableBitmap(w, h, 96, 96, PixelFormats.Bgr32, null);
            bmp.WritePixels(new Int32Rect(0, 0, w, h), _selectionState.PreservedPixels, w * 4, 0);
            return bmp;
        }

        // ===== Операции растяжения выделения =====

        public void StartSelectionResize(string handle, double x, double y)
        {
            _selectionTool.StartResize(handle, new Point(x, y));
            SelectionChanged?.Invoke();
        }

        public void ContinueSelectionResize(double x, double y)
        {
            _selectionTool.ContinueResize(new Point(x, y));
            SelectionChanged?.Invoke();
        }

        public void EndSelectionResize()
        {
            _selectionTool.EndResize();
            _historyManager.SaveState();
            _isDirty = true;
            SelectionChanged?.Invoke();
        }

        /// <summary>
        /// Вставляет внешнее изображение (из буфера обмена или файла) как плавающее выделение.
        /// Холст увеличивается, если изображение больше холста; никогда не уменьшается.
        /// 
        /// Архитектурное решение:
        /// Изображение не вставляется сразу на холст — оно показывается как "призрак" (ghost),
        /// который можно перемещать и растягивать до фиксации. Это предотвращает затирание
        /// содержимого холста до того, как пользователь решил, куда вставить изображение.
        /// </summary>
        public void InsertExternalImage(BitmapSource source)
        {
            if (source == null) return;

            var converted = new FormatConvertedBitmap(source, PixelFormats.Bgr32, null, 0);
            int imgW = converted.PixelWidth, imgH = converted.PixelHeight;
            if (imgW <= 0 || imgH <= 0) return;

            _historyManager.SaveState(); // ДО изменения размера

            int newW = Math.Max(_imageModel.Width, imgW);
            int newH = Math.Max(_imageModel.Height, imgH);
            if (newW != _imageModel.Width || newH != _imageModel.Height)
            {
                _imageModel.Resize(newW, newH, 0, 0);
                NotifyCanvasChanged();
            }

            int stride = imgW * 4;
            byte[] pixels = new byte[imgH * stride];
            converted.CopyPixels(pixels, stride, 0);

            int x = Math.Max(0, (_imageModel.Width - imgW) / 2);
            int y = Math.Max(0, (_imageModel.Height - imgH) / 2);

            var rect = new Rect(x, y, imgW, imgH);
            _selectionState.Bounds = rect;
            _selectionState.OriginalBounds = rect;
            _selectionState.Mode = SelectionMode.Moving;
            _selectionState.DragStartPoint = new Point(x, y);
            _selectionState.PreservedPixels = pixels;

            _toolManager.SelectTool("Выделение");
            CurrentToolName = "Выделение";

            _isDirty = true;
            SelectionChanged?.Invoke();
            GhostUpdated?.Invoke();
        }

        /// <summary>
        /// Фиксирует перемещение/вставку, если оно активно.
        /// Вызывается при клике в серое пространство вокруг холста.
        /// </summary>
        public void CommitSelectionIfMoving()
        {
            if (_selectionState.Mode == SelectionMode.Moving)
            {
                _selectionTool.CommitMove();
                _historyManager.SaveState();
                _isDirty = true;
                SelectionChanged?.Invoke();
            }
        }

        #region INotifyPropertyChanged
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        #endregion
    }
}
