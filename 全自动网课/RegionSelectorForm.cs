using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace 全自动网课核心
{
    /// <summary>
    /// 全屏截图式区域选择窗口。
    /// <para>
    /// 打开时先截取整个虚拟屏幕作为背景，再由用户拖拽绘制矩形选区；
    /// 选区之外覆盖半透明深色遮罩，鼠标指针为绿色十字，并绘制延伸至屏幕边缘的十字参考线。
    /// 该窗口使用物理像素坐标，不参与 DPI 自动缩放，以保证回填的屏幕坐标与截图一致。
    /// </para>
    /// </summary>
    public partial class RegionSelectorForm : Form
    {
        private readonly Rectangle virtualScreen;
        private Bitmap screenshot;
        private readonly Font hintFont;
        private readonly Font infoFont;

        private Point dragStart;
        private Point dragCurrent;
        private bool dragging;

        /// <summary>
        /// 初始化 <see cref="RegionSelectorForm"/> 的新实例。
        /// </summary>
        public RegionSelectorForm()
        {
            InitializeComponent();

            virtualScreen = SystemInformation.VirtualScreen;
            Bounds = virtualScreen;

            hintFont = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold, GraphicsUnit.Point);
            infoFont = new Font("Consolas", 10F, FontStyle.Regular, GraphicsUnit.Point);

            Cursor = GreenCrossCursor.Get();

            Point cursor = PointToClient(Cursor.Position);
            dragCurrent = ClampToClient(cursor);
            dragStart = dragCurrent;

            CaptureDesktop();
        }

        /// <summary>
        /// 获取用户选择的屏幕区域（物理像素坐标）；取消时为 <see cref="Rectangle.Empty"/>。
        /// </summary>
        public Rectangle SelectedRegion { get; private set; }

        /// <summary>
        /// 打开窗口时重新定位到整个虚拟屏幕并激活。
        /// </summary>
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            Bounds = virtualScreen;
            Activate();
            BringToFront();
        }

        /// <summary>
        /// 释放截图与字体资源。
        /// </summary>
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (screenshot != null)
            {
                screenshot.Dispose();
                screenshot = null;
            }

            hintFont.Dispose();
            infoFont.Dispose();

            base.OnFormClosed(e);
        }

        private void CaptureDesktop()
        {
            try
            {
                screenshot = new Bitmap(
                    virtualScreen.Width,
                    virtualScreen.Height,
                    PixelFormat.Format32bppArgb);

                using (Graphics graphics = Graphics.FromImage(screenshot))
                {
                    graphics.CopyFromScreen(
                        virtualScreen.Left,
                        virtualScreen.Top,
                        0,
                        0,
                        virtualScreen.Size,
                        CopyPixelOperation.SourceCopy);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("截取屏幕失败：" + ex);
                if (screenshot != null)
                {
                    screenshot.Dispose();
                    screenshot = null;
                }
            }
        }

        private void RegionSelectorForm_Paint(object sender, PaintEventArgs e)
        {
            e.Graphics.CompositingMode = CompositingMode.SourceOver;
            e.Graphics.SmoothingMode = SmoothingMode.None;

            if (screenshot != null)
            {
                e.Graphics.DrawImageUnscaled(screenshot, 0, 0);
            }
            else
            {
                e.Graphics.Clear(Color.FromArgb(32, 32, 32));
            }

            // 只有在按住左键拖拽时才绘制选区；鼠标移动本身不能产生任何“默认选区”。
            Rectangle selection = dragging ? GetSelection() : Rectangle.Empty;

            if (selection.Width > 0 && selection.Height > 0)
            {
                DrawDimOutsideSelection(e.Graphics, selection);
                DrawSelectionBorder(e.Graphics, selection);
                DrawSizeInfo(e.Graphics, selection);
            }
            else
            {
                // 初始状态：全屏统一显示半透明深色遮罩，不显示任何亮色矩形。
                using (SolidBrush dark = new SolidBrush(Color.FromArgb(150, 0, 0, 0)))
                {
                    e.Graphics.FillRectangle(dark, ClientRectangle);
                }
            }

            DrawCrosshair(e.Graphics);
            DrawHint(e.Graphics);
        }

        private void DrawDimOutsideSelection(Graphics graphics, Rectangle selection)
        {
            using (SolidBrush dim = new SolidBrush(Color.FromArgb(150, 0, 0, 0)))
            {
                graphics.FillRectangle(dim, 0, 0, Width, selection.Top);
                graphics.FillRectangle(dim, 0, selection.Bottom, Width, Height - selection.Bottom);
                graphics.FillRectangle(dim, 0, selection.Top, selection.Left, selection.Height);
                graphics.FillRectangle(dim, selection.Right, selection.Top, Width - selection.Right, selection.Height);
            }
        }

        private static void DrawSelectionBorder(Graphics graphics, Rectangle selection)
        {
            using (Pen border = new Pen(Color.FromArgb(0, 255, 100), 2F))
            {
                graphics.DrawRectangle(
                    border,
                    selection.X,
                    selection.Y,
                    Math.Max(0, selection.Width - 1),
                    Math.Max(0, selection.Height - 1));
            }

            using (SolidBrush handleBrush = new SolidBrush(Color.FromArgb(0, 255, 100)))
            {
                int size = 6;
                int half = size / 2;
                Point[] handles =
                {
                    new Point(selection.Left, selection.Top),
                    new Point(selection.Right, selection.Top),
                    new Point(selection.Left, selection.Bottom),
                    new Point(selection.Right, selection.Bottom),
                    new Point(selection.Left + selection.Width / 2, selection.Top),
                    new Point(selection.Left + selection.Width / 2, selection.Bottom),
                    new Point(selection.Left, selection.Top + selection.Height / 2),
                    new Point(selection.Right, selection.Top + selection.Height / 2)
                };

                foreach (Point handle in handles)
                {
                    graphics.FillRectangle(handleBrush, handle.X - half, handle.Y - half, size, size);
                }
            }
        }

        private void DrawCrosshair(Graphics graphics)
        {
            using (Pen shadow = new Pen(Color.FromArgb(160, 0, 0, 0), 3F))
            using (Pen green = new Pen(Color.FromArgb(0, 255, 80), 1F))
            {
                graphics.DrawLine(shadow, dragCurrent.X, 0, dragCurrent.X, Height);
                graphics.DrawLine(shadow, 0, dragCurrent.Y, Width, dragCurrent.Y);
                graphics.DrawLine(green, dragCurrent.X, 0, dragCurrent.X, Height);
                graphics.DrawLine(green, 0, dragCurrent.Y, Width, dragCurrent.Y);
            }
        }

        private void DrawSizeInfo(Graphics graphics, Rectangle selection)
        {
            Point screenPoint = new Point(
                virtualScreen.Left + selection.Left,
                virtualScreen.Top + selection.Top);
            Point screenEnd = new Point(
                virtualScreen.Left + selection.Right,
                virtualScreen.Top + selection.Bottom);

            string text = string.Format(
                "{0} × {1}    ({2}, {3}) → ({4}, {5})",
                selection.Width,
                selection.Height,
                screenPoint.X,
                screenPoint.Y,
                screenEnd.X,
                screenEnd.Y);

            DrawFloatingText(graphics, text, new Point(dragCurrent.X + 18, dragCurrent.Y + 18));
        }

        private void DrawHint(Graphics graphics)
        {
            string text = dragging
                ? "松开鼠标确认区域    Esc / 右键取消"
                : "按住鼠标左键拖拽选择区域    Esc / 右键取消";

            Size textSize = TextRenderer.MeasureText(text, hintFont);
            int width = textSize.Width + 32;
            int height = textSize.Height + 16;
            Rectangle box = new Rectangle(
                Math.Max(0, (Width - width) / 2),
                22,
                width,
                height);

            using (SolidBrush background = new SolidBrush(Color.FromArgb(220, 17, 24, 39)))
            using (Pen border = new Pen(Color.FromArgb(0, 255, 100), 1F))
            {
                graphics.FillRectangle(background, box);
                graphics.DrawRectangle(border, box);
            }

            TextRenderer.DrawText(
                graphics,
                text,
                hintFont,
                box,
                Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        private void DrawFloatingText(Graphics graphics, string text, Point location)
        {
            Size textSize = TextRenderer.MeasureText(text, infoFont);
            int width = textSize.Width + 16;
            int height = textSize.Height + 10;
            int x = Math.Max(0, Math.Min(location.X, Width - width));
            int y = Math.Max(0, Math.Min(location.Y, Height - height));
            Rectangle box = new Rectangle(x, y, width, height);

            using (SolidBrush background = new SolidBrush(Color.FromArgb(220, 17, 24, 39)))
            {
                graphics.FillRectangle(background, box);
            }

            TextRenderer.DrawText(
                graphics,
                text,
                infoFont,
                box,
                Color.FromArgb(190, 255, 200),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        private void RegionSelectorForm_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                DialogResult = DialogResult.Cancel;
                Close();
                return;
            }

            if (e.Button == MouseButtons.Left)
            {
                dragging = true;
                dragStart = ClampToClient(e.Location);
                dragCurrent = dragStart;
                Invalidate();
            }
        }

        private void RegionSelectorForm_MouseMove(object sender, MouseEventArgs e)
        {
            dragCurrent = ClampToClient(e.Location);

            if (dragging)
            {
                // 拖拽过程中即使光标移出窗口，也把终点限制在屏幕内。
                if (e.X < 0 || e.Y < 0 || e.X >= Width || e.Y >= Height)
                {
                    dragCurrent = ClampToClient(PointToClient(Cursor.Position));
                }
            }

            Invalidate();
        }

        private void RegionSelectorForm_MouseUp(object sender, MouseEventArgs e)
        {
            if (!dragging || e.Button != MouseButtons.Left)
            {
                return;
            }

            dragging = false;
            dragCurrent = ClampToClient(e.Location);
            Rectangle selection = GetSelection();

            if (selection.Width >= 5 && selection.Height >= 5)
            {
                SelectedRegion = new Rectangle(
                    virtualScreen.Left + selection.X,
                    virtualScreen.Top + selection.Y,
                    selection.Width,
                    selection.Height);
                DialogResult = DialogResult.OK;
                Close();
                return;
            }

            // 选区过小视为误操作，保持选择模式，允许重新拖拽。
            dragStart = dragCurrent;
            Invalidate();
        }

        private void RegionSelectorForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
                e.Handled = true;
            }
        }

        private Rectangle GetSelection()
        {
            int left = Math.Min(dragStart.X, dragCurrent.X);
            int top = Math.Min(dragStart.Y, dragCurrent.Y);
            int right = Math.Max(dragStart.X, dragCurrent.X);
            int bottom = Math.Max(dragStart.Y, dragCurrent.Y);

            if (right - left < 1 || bottom - top < 1)
            {
                return Rectangle.Empty;
            }

            return Rectangle.FromLTRB(left, top, right, bottom);
        }

        private Point ClampToClient(Point point)
        {
            return new Point(
                Math.Max(0, Math.Min(point.X, Math.Max(0, Width - 1))),
                Math.Max(0, Math.Min(point.Y, Math.Max(0, Height - 1))));
        }
    }

    /// <summary>
    /// 创建绿色十字光标。
    /// </summary>
    internal static class GreenCrossCursor
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct IconInfo
        {
            [MarshalAs(UnmanagedType.Bool)]
            public bool IsIcon;
            public int HotspotX;
            public int HotspotY;
            public IntPtr MaskBitmap;
            public IntPtr ColorBitmap;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr CreateIconIndirect(ref IconInfo iconInfo);

        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern IntPtr CreateBitmap(int width, int height, uint planes, uint bitsPerPixel, IntPtr bits);

        [DllImport("gdi32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DeleteObject(IntPtr handle);

        private static Cursor cachedCursor;

        /// <summary>
        /// 获取绿色十字光标；创建失败时退回系统十字光标。
        /// </summary>
        public static Cursor Get()
        {
            if (cachedCursor != null)
            {
                return cachedCursor;
            }

            const int size = 32;
            const int center = size / 2;

            try
            {
                using (Bitmap bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb))
                {
                    using (Graphics graphics = Graphics.FromImage(bitmap))
                    {
                        graphics.SmoothingMode = SmoothingMode.None;

                        using (Pen outline = new Pen(Color.FromArgb(230, 0, 0, 0), 5F))
                        using (Pen green = new Pen(Color.FromArgb(0, 255, 80), 2F))
                        {
                            graphics.DrawLine(outline, center, 0, center, size - 1);
                            graphics.DrawLine(outline, 0, center, size - 1, center);
                            graphics.DrawLine(green, center, 0, center, size - 1);
                            graphics.DrawLine(green, 0, center, size - 1, center);
                        }
                    }

                    IntPtr colorBitmap = bitmap.GetHbitmap(Color.FromArgb(0, 0, 0, 0));
                    IntPtr maskBitmap = CreateBitmap(size, size, 1, 1, IntPtr.Zero);

                    IconInfo iconInfo = new IconInfo
                    {
                        IsIcon = false,
                        HotspotX = center,
                        HotspotY = center,
                        MaskBitmap = maskBitmap,
                        ColorBitmap = colorBitmap
                    };

                    IntPtr iconHandle = CreateIconIndirect(ref iconInfo);

                    if (maskBitmap != IntPtr.Zero)
                    {
                        DeleteObject(maskBitmap);
                    }

                    if (colorBitmap != IntPtr.Zero)
                    {
                        DeleteObject(colorBitmap);
                    }

                    if (iconHandle != IntPtr.Zero)
                    {
                        // 光标在程序生命周期内复用，句柄随进程结束释放。
                        cachedCursor = new Cursor(iconHandle);
                        return cachedCursor;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("创建绿色十字光标失败：" + ex);
            }

            cachedCursor = Cursors.Cross;
            return cachedCursor;
        }
    }
}
