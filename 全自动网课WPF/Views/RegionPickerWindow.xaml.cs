using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace 全自动网课WPF.Views
{
    /// <summary>
    /// 全屏矩形选区窗口。覆盖主屏幕，拖拽后返回物理屏幕坐标。
    /// 遮罩中间按选区挖空，显示蓝色参考线、十字光标和实时坐标。
    /// </summary>
    public partial class RegionPickerWindow : Window
    {
        private System.Windows.Point startPoint;
        private bool isDragging;

        /// <summary>
        /// 初始化 <see cref="RegionPickerWindow"/> 的新实例。
        /// </summary>
        public RegionPickerWindow()
        {
            InitializeComponent();
            Left = 0;
            Top = 0;
            Width = SystemParameters.PrimaryScreenWidth;
            Height = SystemParameters.PrimaryScreenHeight;
        }

        /// <summary>
        /// 用户选择的矩形区域，使用屏幕物理像素。
        /// </summary>
        public Rectangle SelectedRegion { get; private set; }

        /// <summary>
        /// 设置选区背景截图。截图在窗口显示前完成，后续屏幕变化不会影响选区。
        /// </summary>
        public void SetSnapshot(Bitmap bitmap)
        {
            if (bitmap == null)
            {
                SnapshotImage.Source = null;
                return;
            }

            IntPtr hBitmap = bitmap.GetHbitmap();
            try
            {
                BitmapSource source = Imaging.CreateBitmapSourceFromHBitmap(
                    hBitmap,
                    IntPtr.Zero,
                    Int32Rect.Empty,
                    BitmapSizeOptions.FromEmptyOptions());
                source.Freeze();
                SnapshotImage.Source = source;
            }
            finally
            {
                DeleteObject(hBitmap);
            }
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            Canvas.SetLeft(Hint, Math.Max(0, (ActualWidth - Hint.ActualWidth) / 2));
            Canvas.SetTop(Hint, 12);

            CoordTip.Visibility = Visibility.Visible;
            UpdateMask(Rect.Empty);
            UpdatePointer(GetPointerPosition());

            IntPtr handle = new WindowInteropHelper(this).Handle;
            SetForegroundWindow(handle);
            SetFocus(handle);
            Activate();
            Focus();
            Keyboard.Focus(this);
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                CancelSelection();
            }
        }

        private void Window_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            CancelSelection();
        }

        private void Root_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left)
            {
                return;
            }

            startPoint = GetPointerPosition();
            isDragging = true;
            SelectionRect.Visibility = Visibility.Visible;
            RangeText.Visibility = Visibility.Visible;
            SizeText.Visibility = Visibility.Visible;
            CaptureMouse();
            UpdateSelection(startPoint, startPoint);
            UpdatePointer(startPoint);
        }

        private void Root_MouseMove(object sender, MouseEventArgs e)
        {
            System.Windows.Point point = GetPointerPosition();
            UpdatePointer(point);
            if (isDragging)
            {
                UpdateSelection(startPoint, point);
            }
        }

        private void Root_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!isDragging)
            {
                return;
            }

            isDragging = false;
            ReleaseMouseCapture();
            System.Windows.Point endPoint = GetPointerPosition();
            Rect localRect = Normalize(startPoint, endPoint);
            UpdateSelection(startPoint, endPoint);
            UpdatePointer(endPoint);

            if (localRect.Width < 8 || localRect.Height < 8)
            {
                SelectionRect.Visibility = Visibility.Collapsed;
                RangeText.Visibility = Visibility.Collapsed;
                SizeText.Visibility = Visibility.Collapsed;
                UpdateMask(Rect.Empty);
                return;
            }

            DpiScale dpi = VisualTreeHelper.GetDpi(this);
            int x = (int)Math.Round(localRect.X * dpi.DpiScaleX);
            int y = (int)Math.Round(localRect.Y * dpi.DpiScaleY);
            int width = (int)Math.Round(localRect.Width * dpi.DpiScaleX);
            int height = (int)Math.Round(localRect.Height * dpi.DpiScaleY);
            SelectedRegion = new Rectangle(x, y, Math.Max(1, width), Math.Max(1, height));
            DialogResult = true;
            Close();
        }

        private void UpdateSelection(System.Windows.Point first, System.Windows.Point second)
        {
            Rect rect = Normalize(first, second);
            Canvas.SetLeft(SelectionRect, rect.X);
            Canvas.SetTop(SelectionRect, rect.Y);
            SelectionRect.Width = rect.Width;
            SelectionRect.Height = rect.Height;
            UpdateMask(rect);

            DpiScale dpi = VisualTreeHelper.GetDpi(this);
            int startX = (int)Math.Round(first.X * dpi.DpiScaleX);
            int startY = (int)Math.Round(first.Y * dpi.DpiScaleY);
            int endX = (int)Math.Round(second.X * dpi.DpiScaleX);
            int endY = (int)Math.Round(second.Y * dpi.DpiScaleY);
            int width = (int)Math.Round(rect.Width * dpi.DpiScaleX);
            int height = (int)Math.Round(rect.Height * dpi.DpiScaleY);

            RangeText.Text = "(" + startX + ", " + startY + ") -> (" + endX + ", " + endY + ")";
            SizeText.Text = width + " × " + height;
            PositionCoordTip(second);
        }

        private void UpdateMask(Rect selection)
        {
            double width = Math.Max(0, ActualWidth);
            double height = Math.Max(0, ActualHeight);
            Rect screen = new Rect(0, 0, width, height);
            if (selection.Width <= 0 || selection.Height <= 0)
            {
                MaskPath.Data = new RectangleGeometry(screen);
                return;
            }

            MaskPath.Data = new CombinedGeometry(
                GeometryCombineMode.Exclude,
                new RectangleGeometry(screen),
                new RectangleGeometry(selection));
        }

        private void UpdatePointer(System.Windows.Point point)
        {
            System.Windows.Point local = ClampToScreen(point);
            DpiScale dpi = VisualTreeHelper.GetDpi(this);
            int x = (int)Math.Round(local.X * dpi.DpiScaleX);
            int y = (int)Math.Round(local.Y * dpi.DpiScaleY);

            GuideVertical.X1 = local.X;
            GuideVertical.X2 = local.X;
            GuideVertical.Y1 = 0;
            GuideVertical.Y2 = ActualHeight;
            GuideHorizontal.X1 = 0;
            GuideHorizontal.X2 = ActualWidth;
            GuideHorizontal.Y1 = local.Y;
            GuideHorizontal.Y2 = local.Y;

            CursorText.Text = "X " + x + "   Y " + y;
            PositionCoordTip(local);
        }

        private void PositionCoordTip(System.Windows.Point point)
        {
            CoordTip.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
            double tipWidth = Math.Max(120, CoordTip.DesiredSize.Width > 0 ? CoordTip.DesiredSize.Width : CoordTip.ActualWidth);
            double tipHeight = Math.Max(34, CoordTip.DesiredSize.Height > 0 ? CoordTip.DesiredSize.Height : CoordTip.ActualHeight);
            double offset = 18;
            double x = point.X + offset;
            double y = point.Y + offset;

            if (x + tipWidth > ActualWidth - 8)
            {
                x = point.X - tipWidth - offset;
            }

            if (y + tipHeight > ActualHeight - 8)
            {
                y = point.Y - tipHeight - offset;
            }

            x = Math.Max(8, Math.Min(x, Math.Max(8, ActualWidth - tipWidth - 8)));
            y = Math.Max(8, Math.Min(y, Math.Max(8, ActualHeight - tipHeight - 8)));
            Canvas.SetLeft(CoordTip, x);
            Canvas.SetTop(CoordTip, y);
        }

        private System.Windows.Point GetPointerPosition()
        {
            return ClampToScreen(Mouse.GetPosition(Root));
        }

        private System.Windows.Point ClampToScreen(System.Windows.Point point)
        {
            double x = Math.Max(0, Math.Min(ActualWidth, point.X));
            double y = Math.Max(0, Math.Min(ActualHeight, point.Y));
            return new System.Windows.Point(x, y);
        }

        private void CancelSelection()
        {
            isDragging = false;
            ReleaseMouseCapture();
            SelectionRect.Visibility = Visibility.Collapsed;
            RangeText.Visibility = Visibility.Collapsed;
            SizeText.Visibility = Visibility.Collapsed;
            CoordTip.Visibility = Visibility.Collapsed;
            MaskPath.Visibility = Visibility.Collapsed;
            GuideVertical.Visibility = Visibility.Collapsed;
            GuideHorizontal.Visibility = Visibility.Collapsed;
            Hint.Visibility = Visibility.Collapsed;
            Cursor = Cursors.Arrow;
            DialogResult = false;
            Close();
        }

        private static Rect Normalize(System.Windows.Point first, System.Windows.Point second)
        {
            double left = Math.Min(first.X, second.X);
            double top = Math.Min(first.Y, second.Y);
            double right = Math.Max(first.X, second.X);
            double bottom = Math.Max(first.Y, second.Y);
            return new Rect(left, top, right - left, bottom - top);
        }

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern IntPtr SetFocus(IntPtr hWnd);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);
    }
}
