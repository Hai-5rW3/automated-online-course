using System.Windows;
using 全自动网课WPF.Views;

namespace 全自动网课WPF.Services
{
    /// <summary>
    /// 消息窗口类型。
    /// </summary>
    public enum WpfDialogKind
    {
        /// <summary>信息。</summary>
        Info = 0,
        /// <summary>警告。</summary>
        Warning = 1,
        /// <summary>错误。</summary>
        Error = 2,
        /// <summary>询问。</summary>
        Question = 3
    }

    /// <summary>
    /// 消息窗口按钮组合。
    /// </summary>
    public enum WpfDialogButtons
    {
        /// <summary>只有“确定”。</summary>
        Ok = 0,
        /// <summary>“是”和“否”。</summary>
        YesNo = 1,
        /// <summary>“是”“否”“取消”。</summary>
        YesNoCancel = 2
    }

    /// <summary>
    /// 用户选择结果。
    /// </summary>
    public enum WpfDialogChoice
    {
        /// <summary>确定。</summary>
        Ok = 0,
        /// <summary>是。</summary>
        Yes = 1,
        /// <summary>否。</summary>
        No = 2,
        /// <summary>取消或关闭。</summary>
        Cancel = 3
    }

    /// <summary>
    /// 整个应用统一使用的 WPF 风格消息服务。
    /// 不再使用 WinForms 风格的 MessageBox。
    /// </summary>
    public static class WpfDialogService
    {
        /// <summary>
        /// 显示消息窗口并返回用户选择。
        /// </summary>
        public static WpfDialogChoice Show(Window owner, string title, string message, WpfDialogKind kind, WpfDialogButtons buttons)
        {
            MessageDialogWindow window = new MessageDialogWindow(title, message, kind, buttons);
            Window actualOwner = owner;
            if (actualOwner == null && Application.Current != null)
            {
                actualOwner = Application.Current.MainWindow;
            }

            if (actualOwner != null && actualOwner.IsVisible && !ReferenceEquals(actualOwner, window))
            {
                window.Owner = actualOwner;
            }
            else
            {
                window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }

            window.ShowDialog();
            return window.Choice;
        }

        /// <summary>
        /// 显示信息提示。
        /// </summary>
        public static void ShowInfo(Window owner, string title, string message)
        {
            Show(owner, title, message, WpfDialogKind.Info, WpfDialogButtons.Ok);
        }

        /// <summary>
        /// 显示警告。
        /// </summary>
        public static void ShowWarning(Window owner, string title, string message)
        {
            Show(owner, title, message, WpfDialogKind.Warning, WpfDialogButtons.Ok);
        }

        /// <summary>
        /// 显示错误。
        /// </summary>
        public static void ShowError(Window owner, string title, string message)
        {
            Show(owner, title, message, WpfDialogKind.Error, WpfDialogButtons.Ok);
        }

        /// <summary>
        /// 显示“是/否”确认。
        /// </summary>
        public static bool Confirm(Window owner, string title, string message)
        {
            return Show(owner, title, message, WpfDialogKind.Question, WpfDialogButtons.YesNo) == WpfDialogChoice.Yes;
        }

        /// <summary>
        /// 显示“是/否/取消”确认，并返回完整选择。
        /// </summary>
        public static WpfDialogChoice ConfirmWithCancel(Window owner, string title, string message)
        {
            return Show(owner, title, message, WpfDialogKind.Question, WpfDialogButtons.YesNoCancel);
        }
    }
}
