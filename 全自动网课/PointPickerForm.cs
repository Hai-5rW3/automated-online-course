using System;
using System.Drawing;
using System.Windows.Forms;

namespace 全自动网课核心
{
    /// <summary>
    /// 鼠标坐标拾取窗口。
    /// 打开后显示 3 秒倒计时，倒计时结束时读取当前鼠标的屏幕坐标；
    /// 也可按空格立即记录，按 Esc 或“取消”放弃。
    /// </summary>
    public partial class PointPickerForm : Form
    {
        private const int CountdownSeconds = 3;
        private int remainingSeconds;

        /// <summary>
        /// 初始化 <see cref="PointPickerForm"/> 的新实例。
        /// </summary>
        public PointPickerForm()
        {
            InitializeComponent();
            remainingSeconds = CountdownSeconds;
        }

        /// <summary>
        /// 获取记录的屏幕坐标；取消时为 <see cref="Point.Empty"/>。
        /// </summary>
        public Point SelectedPoint { get; private set; }

        /// <summary>
        /// 显示在屏幕顶部中央并开始倒计时。
        /// </summary>
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            Rectangle workingArea = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(
                workingArea.Left + Math.Max(0, (workingArea.Width - Width) / 2),
                workingArea.Top + 48);

            remainingSeconds = CountdownSeconds;
            UpdateCountdownText();
            timerCountdown.Start();

            Activate();
            BringToFront();
        }

        /// <summary>
        /// 停止计时器。
        /// </summary>
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            timerCountdown.Stop();
            base.OnFormClosed(e);
        }

        private void TimerCountdown_Tick(object sender, EventArgs e)
        {
            remainingSeconds--;

            if (remainingSeconds <= 0)
            {
                CaptureCurrentPoint();
                return;
            }

            UpdateCountdownText();
        }

        private void UpdateCountdownText()
        {
            labelCountdown.Text = remainingSeconds.ToString();
            labelSubHint.Text = string.Format("{0} 秒后自动记录屏幕坐标", remainingSeconds);
        }

        private void CaptureCurrentPoint()
        {
            timerCountdown.Stop();

            try
            {
                SelectedPoint = Cursor.Position;
                DialogResult = DialogResult.OK;
            }
            catch (Exception)
            {
                DialogResult = DialogResult.Cancel;
            }

            Close();
        }

        private void ButtonCancel_Click(object sender, EventArgs e)
        {
            timerCountdown.Stop();
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void PointPickerForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                timerCountdown.Stop();
                DialogResult = DialogResult.Cancel;
                Close();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Space)
            {
                CaptureCurrentPoint();
                e.Handled = true;
            }
        }

        private void PointPickerForm_Paint(object sender, PaintEventArgs e)
        {
            using (Pen border = new Pen(Color.FromArgb(0, 200, 100), 2F))
            {
                e.Graphics.DrawRectangle(border, 1, 1, Width - 3, Height - 3);
            }
        }
    }
}
