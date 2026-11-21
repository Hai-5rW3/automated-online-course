using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using 全自动网课核心;
using Forms = System.Windows.Forms;

namespace 全自动网课WPF.Views
{
    /// <summary>
    /// 屏幕取点提示窗口。窗口很小，并根据鼠标位置自动放到屏幕上方或下方，避免遮挡选点。
    /// </summary>
    public partial class CountdownWindow : Window
    {
        private const int HwndTopmost = -1;
        private const uint SwpNosize = 0x0001;
        private const uint SwpShowwindow = 0x0040;
        private const uint SwpNoactivate = 0x0010;
        private const int AvoidDistance = 72;
        private DispatcherTimer avoidTimer;

        /// <summary>
        /// 初始化 <see cref="CountdownWindow"/> 的新实例。
        /// </summary>
        public CountdownWindow()
        {
            InitializeComponent();
            if (!System.ComponentModel.DesignerProperties.GetIsInDesignMode(new DependencyObject()))
            {
                Opacity = 0;
            }
        }

        /// <summary>
        /// 是否已被用户取消。
        /// </summary>
        public bool IsCancelled { get; private set; }

        /// <summary>
        /// 是否已由用户按空格确认。
        /// </summary>
        public bool IsConfirmed { get; private set; }

        /// <summary>
        /// 更新倒计时数字。
        /// </summary>
        public void SetCountdown(int seconds)
        {
            CountdownText.Text = seconds.ToString();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            PlaceWindow(true);
            Activate();
            Focus();
            Keyboard.Focus(this);
            Opacity = 1;

            avoidTimer = new DispatcherTimer();
            avoidTimer.Interval = TimeSpan.FromMilliseconds(70);
            avoidTimer.Tick += AvoidTimer_Tick;
            avoidTimer.Start();
        }

        private void AvoidTimer_Tick(object sender, EventArgs e)
        {
            PlaceWindow(false);
        }

        protected override void OnClosed(EventArgs e)
        {
            if (avoidTimer != null)
            {
                avoidTimer.Stop();
                avoidTimer.Tick -= AvoidTimer_Tick;
                avoidTimer = null;
            }

            base.OnClosed(e);
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                IsCancelled = true;
                Close();
            }
            else if (e.Key == Key.Space)
            {
                e.Handled = true;
                IsConfirmed = true;
                Close();
            }
        }

        private void PlaceWindow(bool force)
        {
            IntPtr handle = new WindowInteropHelper(this).Handle;
            if (handle == IntPtr.Zero)
            {
                return;
            }

            RECT windowRect;
            if (!GetWindowRect(handle, out windowRect))
            {
                return;
            }

            int windowWidth = windowRect.Right - windowRect.Left;
            int windowHeight = windowRect.Bottom - windowRect.Top;
            System.Drawing.Point cursor = InputSimulator.GetMousePosition();
            Forms.Screen screen = Forms.Screen.FromPoint(cursor);
            Rectangle workArea = screen.WorkingArea;
            Rectangle current = new Rectangle(windowRect.Left, windowRect.Top, windowWidth, windowHeight);
            if (!force && !Inflate(current, AvoidDistance).Contains(cursor))
            {
                return;
            }

            Rectangle guard = new Rectangle(cursor.X - 40, cursor.Y - 40, 80, 80);
            Rectangle[] candidates =
            {
                new Rectangle(workArea.Left + 10, workArea.Top + 10, windowWidth, windowHeight),
                new Rectangle(workArea.Left + (workArea.Width - windowWidth) / 2, workArea.Top + 10, windowWidth, windowHeight),
                new Rectangle(workArea.Right - windowWidth - 10, workArea.Top + 10, windowWidth, windowHeight),
                new Rectangle(workArea.Left + (workArea.Width - windowWidth) / 2, workArea.Bottom - windowHeight - 10, windowWidth, windowHeight)
            };

            Rectangle chosen = candidates[0];
            foreach (Rectangle candidate in candidates)
            {
                if (!candidate.IntersectsWith(guard))
                {
                    chosen = candidate;
                    break;
                }
            }

            if (chosen.Left == current.Left && chosen.Top == current.Top)
            {
                return;
            }

            SetWindowPos(
                handle,
                new IntPtr(HwndTopmost),
                chosen.Left,
                chosen.Top,
                0,
                0,
                SwpNosize | SwpShowwindow | SwpNoactivate);
        }

        private static Rectangle Inflate(Rectangle rect, int amount)
        {
            return new Rectangle(
                rect.Left - amount,
                rect.Top - amount,
                rect.Width + amount * 2,
                rect.Height + amount * 2);
        }

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }
    }
}
