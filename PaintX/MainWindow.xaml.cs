using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PaintX.ViewModels;
using PaintX.Views;
using System.Windows.Media.Imaging;
using SelectionMode = PaintX.Models.SelectionMode;

namespace PaintX
{
    /// <summary>
    /// Code-behind главного окна PaintX.
    /// 
    /// Архитектурное назначение:
    /// Реализует паттерн MVVM — View пересылает события мыши в ViewModel и обновляет UI
    /// в ответ на изменения ViewModel.
    /// 
    /// Принцип разделения ответственности (п. 3.2):
    /// - View (MainWindow.xaml.cs): обработка событий мыши, обновление overlay.
    /// - ViewModel (MainViewModel): бизнес-логика, управление состоянием.
    /// - Model (RasterImageModel): работа с пикселями.
    /// 
    /// Обработка событий мыши:
    /// OnCanvasMouseDown/Move/Up получают координаты мыши через e.GetPosition(sender)
    /// и передают их в ViewModel. ViewModel делегирует события активному инструменту.
    /// 
    /// Overlay-элементы:
    /// UpdateSelectionOverlay позиционирует рамку выделения и маркеры в координатах холста.
    /// Маркеры имеют RenderTransform = 1/zoom для компенсации LayoutTransform.
    /// 
    /// Горячие клавиши:
    /// OnKeyDown обрабатывает Ctrl+N/O/S/Z/Y/A/X/C/V, Delete, Escape.
    /// OnPreviewMouseWheel обрабатывает Ctrl+колесо для изменения масштаба.
    /// 
    /// Вставка изображений:
    /// DoPaste проверяет системный буфер обмена Windows. Если там есть изображение —
    /// вставляет его через InsertExternalImage. Иначе — ничего не делает.
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _viewModel;
        private string? _resizeHandle;
        private Point _resizeStartPoint;
        private int _resizeStartWidth, _resizeStartHeight;

        public MainWindow()
        {
            InitializeComponent();
            _viewModel = new MainViewModel();
            DataContext = _viewModel;

            // Подписка на события ViewModel
            _viewModel.SelectionChanged += UpdateSelectionOverlay;
            _viewModel.GhostUpdated += UpdateGhostImage;
            _viewModel.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(MainViewModel.CurrentToolName))
                    UpdateToolButtonAppearance();
                else if (e.PropertyName == nameof(MainViewModel.ZoomFactor))
                    UpdateSelectionOverlay(); // пересчитать обратный масштаб маркеров
            };
            UpdateToolButtonAppearance(); // начальное состояние
        }

        // ===== Мышь на холсте =====
        private void OnCanvasMouseDown(object sender, MouseButtonEventArgs e)
        { var p = e.GetPosition((UIElement)sender); _viewModel.OnCanvasMouseDown(p.X, p.Y); }
        private void OnCanvasMouseMove(object sender, MouseEventArgs e)
        { if (e.LeftButton == MouseButtonState.Pressed) { var p = e.GetPosition((UIElement)sender); _viewModel.OnCanvasMouseMove(p.X, p.Y); } }
        private void OnCanvasMouseUp(object sender, MouseButtonEventArgs e)
        { var p = e.GetPosition((UIElement)sender); _viewModel.OnCanvasMouseUp(p.X, p.Y); }

        // ===== Инструменты / Undo-Redo =====
        private void OnPencilClick(object sender, RoutedEventArgs e) { _viewModel.SelectPencil(); }
        private void OnEraserClick(object sender, RoutedEventArgs e) { _viewModel.SelectEraser(); }
        private void OnSelectRectClick(object sender, RoutedEventArgs e) { _viewModel.SelectRect(); }
        private void OnFloodFillClick(object sender, RoutedEventArgs e) { _viewModel.SelectFloodFill(); }
        private void OnEyedropperClick(object sender, RoutedEventArgs e) { _viewModel.SelectEyedropper(); }
        private void OnBrushClick(object sender, RoutedEventArgs e) { _viewModel.SelectBrush(); }

        private void OnBrushComboChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_viewModel == null) return;
            if (BrushComboBox.SelectedItem is ComboBoxItem item && item.Tag is string tag)
            {
                switch (tag)
                {
                    case "Calligraphy1": _viewModel.SelectCalligraphyBrush1(); break;
                    case "Calligraphy2": _viewModel.SelectCalligraphyBrush2(); break;
                    case "Spray": _viewModel.SelectSpray(); break;
                    default: _viewModel.SelectBrush(); break;
                }
                BrushComboBox.SelectedIndex = 0;
            }
        }

        private void OnUndoClick(object sender, RoutedEventArgs e) => _viewModel.Undo();
        private void OnRedoClick(object sender, RoutedEventArgs e) => _viewModel.Redo();

        /// <summary>
        /// Обновляет подсветку кнопок инструментов.
        /// Вызывается при изменении CurrentToolName через PropertyChanged.
        /// </summary>
        private void UpdateToolButtonAppearance()
        {
            var highlightColor = new SolidColorBrush(Color.FromRgb(120, 190, 240));
            var defaultColor = null as Brush;

            PencilButton.Background = _viewModel.CurrentToolName == "Карандаш" ? highlightColor : defaultColor;
            EraserButton.Background = _viewModel.CurrentToolName == "Ластик" ? highlightColor : defaultColor;
            SelectionButton.Background = _viewModel.CurrentToolName == "Выделение" ? highlightColor : defaultColor;
            FloodFillButton.Background = _viewModel.CurrentToolName == "Заливка" ? highlightColor : defaultColor;
            EyedropperButton.Background = _viewModel.CurrentToolName == "Пипетка" ? highlightColor : defaultColor;
            BrushButton.Background = _viewModel.CurrentToolName == "Кисть" ||
                                     _viewModel.CurrentToolName == "Каллиграф. кисть 1" ||
                                     _viewModel.CurrentToolName == "Каллиграф. кисть 2" ||
                                     _viewModel.CurrentToolName == "Распылитель"
                ? highlightColor : defaultColor;
        }

        // ===== Цвета =====
        private void OnColorClick(object sender, RoutedEventArgs e)
        { if (sender is Button b && b.Tag is string n) _viewModel.Color1 = (Color)ColorConverter.ConvertFromString(n); }
        private void OnColorRightClick(object sender, MouseButtonEventArgs e)
        { if (sender is Button b && b.Tag is string n) { _viewModel.Color2 = (Color)ColorConverter.ConvertFromString(n); e.Handled = true; } }
        private void OnRecentColorClick(object sender, RoutedEventArgs e)
        { if (sender is Button b && b.Tag is SolidColorBrush br) _viewModel.Color1 = br.Color; }
        private void OnRecentColorRightClick(object sender, MouseButtonEventArgs e)
        { if (sender is Button b && b.Tag is SolidColorBrush br) { _viewModel.Color2 = br.Color; e.Handled = true; } }
        private void OnChangeColorsClick(object sender, RoutedEventArgs e)
        {
            var dialog = new ColorPickerWindow(_viewModel.Color1) { Owner = this };
            if (dialog.ShowDialog() == true) { _viewModel.Color1 = dialog.SelectedColor; _viewModel.AddRecentColor(dialog.SelectedColor); }
        }

        // ===== Изменение размера =====
        private void OnResizeClick(object sender, RoutedEventArgs e)
        {
            var dialog = new ResizeDialog(_viewModel.CanvasWidth, _viewModel.CanvasHeight) { Owner = this };
            if (dialog.ShowDialog() == true) _viewModel.ResizeCanvas(dialog.NewWidth, dialog.NewHeight);
        }

        private void OnResizeHandleMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border b)
            {
                _resizeHandle = b.Tag as string;
                _resizeStartPoint = e.GetPosition(this);
                _resizeStartWidth = _viewModel.CanvasWidth;
                _resizeStartHeight = _viewModel.CanvasHeight;
                b.CaptureMouse(); e.Handled = true;
            }
        }

        private void OnResizeHandleMouseMove(object sender, MouseEventArgs e)
        {
            if (_resizeHandle == null) return;
            var cur = e.GetPosition(this);
            double dx = (cur.X - _resizeStartPoint.X) / _viewModel.ZoomFactor;
            double dy = (cur.Y - _resizeStartPoint.Y) / _viewModel.ZoomFactor;
            int nw = _resizeStartWidth, nh = _resizeStartHeight;
            switch (_resizeHandle)
            {
                case "R": nw = (int)(_resizeStartWidth + dx); break;
                case "B": nh = (int)(_resizeStartHeight + dy); break;
                case "BR": nw = (int)(_resizeStartWidth + dx); nh = (int)(_resizeStartHeight + dy); break;
            }
            if (nw < 10 || nh < 10) return;
            _viewModel.ResizeCanvas(nw, nh);
        }

        private void OnResizeHandleMouseUp(object sender, MouseButtonEventArgs e)
        { _resizeHandle = null; (sender as Border)?.ReleaseMouseCapture(); }

        // ===== Масштаб =====
        private void OnZoomInClick(object sender, RoutedEventArgs e) => _viewModel.ZoomIn();
        private void OnZoomOutClick(object sender, RoutedEventArgs e) => _viewModel.ZoomOut();

        // ===== Вкладки =====
        private void OnHomeTabChecked(object sender, RoutedEventArgs e) { if (_viewModel != null) _viewModel.SelectedTab = "Home"; }
        private void OnViewTabChecked(object sender, RoutedEventArgs e) { if (_viewModel != null) _viewModel.SelectedTab = "View"; }
        private void OnFileMenuClick(object sender, RoutedEventArgs e)
        {
            if (FileButton.ContextMenu != null)
            { FileButton.ContextMenu.PlacementTarget = FileButton; FileButton.ContextMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom; FileButton.ContextMenu.IsOpen = true; }
        }

        // ===== Файл =====
        private void OnNewFileClick(object sender, RoutedEventArgs e)
        {
            if (_viewModel.HasUnsavedChanges())
            {
                string fn = _viewModel.LastSavedPath != null ? System.IO.Path.GetFileName(_viewModel.LastSavedPath) : "Безымянный";
                var r = MessageBox.Show($"Вы хотите сохранить изменения в файле {fn}?", "PaintX", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
                if (r == MessageBoxResult.Yes) { if (!_viewModel.SaveToLastPath()) { OnSaveFileAsClick(sender, e); if (_viewModel.LastSavedPath == null) return; } }
                else if (r == MessageBoxResult.Cancel) return;
            }
            _viewModel.NewFile(); Title = "PaintX";
        }

        private void OnOpenFileClick(object sender, RoutedEventArgs e)
        {
            if (_viewModel.HasUnsavedChanges())
            {
                string fn = _viewModel.LastSavedPath != null ? System.IO.Path.GetFileName(_viewModel.LastSavedPath) : "Безымянный";
                var r = MessageBox.Show($"Вы хотите сохранить изменения в файле {fn}?", "PaintX", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
                if (r == MessageBoxResult.Yes) { if (!_viewModel.SaveToLastPath()) { OnSaveFileAsClick(sender, e); if (_viewModel.LastSavedPath == null) return; } }
                else if (r == MessageBoxResult.Cancel) return;
            }
            var dialog = new Microsoft.Win32.OpenFileDialog { Title = "Открыть изображение", Filter = "PNG файлы|*.png|JPEG файлы|*.jpg;*.jpeg|Все файлы|*.*", DefaultExt = ".png" };
            if (dialog.ShowDialog() == true) { _viewModel.OpenFile(dialog.FileName); Title = $"PaintX - {System.IO.Path.GetFileName(dialog.FileName)}"; }
        }

        private void OnSaveFileClick(object sender, RoutedEventArgs e) { if (!_viewModel.SaveToLastPath()) OnSaveFileAsClick(sender, e); }
        private void OnSaveFileAsClick(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.SaveFileDialog { Title = "Сохранить изображение", Filter = "PNG файлы|*.png|JPEG файлы|*.jpg;*.jpeg", DefaultExt = ".png", FileName = "Безымянный" };
            if (dialog.ShowDialog() == true && _viewModel.SaveFile(dialog.FileName)) Title = $"PaintX - {System.IO.Path.GetFileName(dialog.FileName)}";
        }

        private void OnExitClick(object sender, RoutedEventArgs e) => Close();
        private void OnAboutClick(object sender, RoutedEventArgs e) => MessageBox.Show("PaintX\nРедактор растровых изображений\nКурсовая работа\nВыполнен на C# / WPF", "О программе", MessageBoxButton.OK, MessageBoxImage.Information);

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (_viewModel.HasUnsavedChanges())
            {
                string fn = _viewModel.LastSavedPath != null ? System.IO.Path.GetFileName(_viewModel.LastSavedPath) : "Безымянный";
                var r = MessageBox.Show($"Вы хотите сохранить изменения в файле {fn}?", "PaintX", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
                if (r == MessageBoxResult.Yes) { if (!_viewModel.SaveToLastPath()) { OnSaveFileAsClick(this, new RoutedEventArgs()); if (_viewModel.LastSavedPath == null) { e.Cancel = true; return; } } }
                else if (r == MessageBoxResult.Cancel) { e.Cancel = true; return; }
            }
            base.OnClosing(e);
        }

        private void OnSelectionComboChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_viewModel == null) return;
            if (SelectionComboBox.SelectedItem is ComboBoxItem item && item.Tag is string tag)
            {
                switch (tag)
                {
                    case "Rect": _viewModel.SelectRect(); break;
                    case "All": _viewModel.SelectAll(); break;
                    case "Cancel": _viewModel.CancelSelection(); break;
                    case "Delete": _viewModel.DeleteSelection(); break;
                }
                SelectionComboBox.SelectedIndex = 0;
            }
        }

        /// <summary>
        /// Обновляет overlay-элементы (рамка выделения, призрак, маркеры).
        /// Вызывается при изменении состояния выделения или масштаба.
        /// </summary>
        private void UpdateSelectionOverlay()
        {
            var state = _viewModel.SelectionState;
            if (state.Mode == SelectionMode.None)
            {
                SelectionRect.Visibility = Visibility.Collapsed;
                GhostImage.Visibility = Visibility.Collapsed;
                SelectionHandlesCanvas.Visibility = Visibility.Collapsed;
                return;
            }

            var rect = state.Bounds;

            // Рамка — координаты холста (SelectionOverlay имеет LayoutTransform)
            Canvas.SetLeft(SelectionRect, rect.X);
            Canvas.SetTop(SelectionRect, rect.Y);
            SelectionRect.Width = rect.Width;
            SelectionRect.Height = rect.Height;
            SelectionRect.Visibility = Visibility.Visible;

            bool showHandles = state.Mode == SelectionMode.Selected ||
                               (state.Mode == SelectionMode.Moving && state.PreservedPixels != null);
            if (showHandles)
            {
                // SelectionHandlesCanvas имеет тот же LayoutTransform, что и рамка,
                // поэтому координаты задаём в системе холста (без умножения на zoom)
                Canvas.SetLeft(SelectionHandles, rect.X);
                Canvas.SetTop(SelectionHandles, rect.Y);
                SelectionHandles.Width = rect.Width;
                SelectionHandles.Height = rect.Height;
                SelectionHandlesCanvas.Visibility = Visibility.Visible;

                // Каждый маркер компенсирует масштаб, чтобы остаться 9x9 экранных пикселей
                double inv = 1.0 / _viewModel.ZoomFactor;
                foreach (var child in SelectionHandles.Children)
                {
                    if (child is Border b)
                    {
                        b.RenderTransformOrigin = new Point(0.5, 0.5);
                        b.RenderTransform = new ScaleTransform(inv, inv);
                    }
                }
            }
            else
            {
                SelectionHandlesCanvas.Visibility = Visibility.Collapsed;
            }

            if (state.Mode == SelectionMode.Moving)
                UpdateGhostImage();
            else
                GhostImage.Visibility = Visibility.Collapsed;
        }

        private void UpdateGhostImage()
        {
            var state = _viewModel.SelectionState;
            if (state.Mode != SelectionMode.Moving)
            {
                GhostImage.Visibility = Visibility.Collapsed;
                return;
            }

            var bmp = _viewModel.GetGhostBitmap();
            if (bmp == null)
            {
                GhostImage.Visibility = Visibility.Collapsed;
                return;
            }

            GhostImage.Source = bmp;
            Canvas.SetLeft(GhostImage, state.Bounds.X);
            Canvas.SetTop(GhostImage, state.Bounds.Y);
            GhostImage.Width = state.OriginalBounds.Width;
            GhostImage.Height = state.OriginalBounds.Height;
            GhostImage.Visibility = Visibility.Visible;
        }

        private string? _selectionResizeHandle;

        private void OnSelectionHandleMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border b && b.Tag is string handle)
            {
                _selectionResizeHandle = handle;
                var pos = e.GetPosition(DrawingImage); // координаты холста
                _viewModel.StartSelectionResize(handle, pos.X, pos.Y);
                b.CaptureMouse();
                e.Handled = true;
            }
        }

        private void OnSelectionHandleMouseMove(object sender, MouseEventArgs e)
        {
            if (_selectionResizeHandle != null)
            {
                var pos = e.GetPosition(DrawingImage); // координаты холста
                _viewModel.ContinueSelectionResize(pos.X, pos.Y);
            }
        }

        private void OnSelectionHandleMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (_selectionResizeHandle != null)
            {
                _viewModel.EndSelectionResize();
                _selectionResizeHandle = null;
                (sender as Border)?.ReleaseMouseCapture();
            }
        }

        // ===== Вставка изображений =====
        private void OnPasteClick(object sender, RoutedEventArgs e) => DoPaste();

        private void OnPasteComboChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_viewModel == null) return;
            if (PasteComboBox.SelectedItem is ComboBoxItem item && item.Tag is string tag)
            {
                if (tag == "PasteFrom") OnPasteFromFileClick();
                else DoPaste();
                PasteComboBox.SelectedIndex = 0;
            }
        }

        /// <summary>Вставка: сначала системный буфер (скриншот/картинка), иначе — ничего.</summary>
        private void DoPaste()
        {
            if (Clipboard.ContainsImage())
            {
                var img = Clipboard.GetImage();
                if (img != null) { _viewModel.InsertExternalImage(img); return; }
            }
        }

        private void OnPasteFromFileClick()
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Вставить изображение",
                Filter = "PNG файлы|*.png|JPEG файлы|*.jpg;*.jpeg|Все файлы|*.*",
                DefaultExt = ".png"
            };
            if (dialog.ShowDialog() == true)
            {
                try
                {
                    using var stream = System.IO.File.OpenRead(dialog.FileName);
                    var decoder = BitmapDecoder.Create(stream,
                        BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                    if (decoder.Frames.Count > 0)
                        _viewModel.InsertExternalImage(decoder.Frames[0]);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка вставки файла: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        /// <summary>
        /// Обработчик клика по серому пространству вокруг холста.
        /// Фиксирует вставку/перемещение и снимает выделение.
        /// </summary>
        private void OnWorkspaceMouseDown(object sender, MouseButtonEventArgs e)
        {
            var source = e.OriginalSource as DependencyObject;

            if (IsDescendantOf(source, DrawingImage)) return;
            if (IsDescendantOf(source, SelectionHandlesCanvas)) return;
            if (source is Border border && border.Tag is string) return;

            // Фиксируем вставку/перемещение
            _viewModel.CommitSelectionIfMoving();

            // Снимаем выделение полностью
            _viewModel.CancelSelection();

            UpdateSelectionOverlay();
            e.Handled = true;
        }

        /// <summary>Проверяет, является ли элемент потомком родителя в визуальном дереве.</summary>
        private bool IsDescendantOf(DependencyObject? child, DependencyObject parent)
        {
            if (child == null) return false;
            if (child == parent) return true;

            var current = VisualTreeHelper.GetParent(child);
            while (current != null)
            {
                if (current == parent) return true;
                current = VisualTreeHelper.GetParent(current);
            }
            return false;
        }

        // ===== Горячие клавиши =====
        protected override void OnKeyDown(KeyEventArgs e)
        {
            bool ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
            bool shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;

            // Ctrl+A - Выделить всё
            if (ctrl && !shift && e.Key == Key.A) { _viewModel.SelectAll(); e.Handled = true; return; }
            // Ctrl+X — Вырезать
            if (ctrl && !shift && e.Key == Key.X) { _viewModel.CutSelection(); e.Handled = true; return; }
            // Ctrl+C — Копировать
            if (ctrl && !shift && e.Key == Key.C) { _viewModel.CopySelection(); e.Handled = true; return; }
            // Ctrl+V — Вставить
            if (ctrl && !shift && e.Key == Key.V) { DoPaste(); e.Handled = true; return; }
            // Delete — удалить выделение
            if (e.Key == Key.Delete) { _viewModel.DeleteSelection(); e.Handled = true; return; }
            // Escape — отменить выделение
            if (e.Key == Key.Escape) { _viewModel.CancelSelection(); e.Handled = true; return; }

            if (ctrl && !shift && e.Key == Key.N) { OnNewFileClick(this, new RoutedEventArgs()); e.Handled = true; return; }
            if (ctrl && !shift && e.Key == Key.O) { OnOpenFileClick(this, new RoutedEventArgs()); e.Handled = true; return; }
            if (ctrl && shift && e.Key == Key.S) { OnSaveFileAsClick(this, new RoutedEventArgs()); e.Handled = true; return; }
            if (ctrl && !shift && e.Key == Key.S) { OnSaveFileClick(this, new RoutedEventArgs()); e.Handled = true; return; }
            if (ctrl && !shift && e.Key == Key.Z) { _viewModel.Undo(); e.Handled = true; return; }
            if (ctrl && !shift && e.Key == Key.Y) { _viewModel.Redo(); e.Handled = true; return; }

            base.OnKeyDown(e);
        }

        protected override void OnPreviewMouseWheel(MouseWheelEventArgs e)
        {
            if ((Keyboard.Modifiers & ModifierKeys.Control) != 0)
            { if (e.Delta > 0) _viewModel.ZoomIn(); else if (e.Delta < 0) _viewModel.ZoomOut(); e.Handled = true; return; }
            base.OnPreviewMouseWheel(e);
        }
    }
}