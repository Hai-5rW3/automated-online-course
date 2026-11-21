using 全自动网课WPF.Models;

namespace 全自动网课WPF.ViewModels
{
    /// <summary>
    /// 统一 WPF 消息窗口的视图模型。
    /// 无参构造函数只提供设计时示例，不执行任何业务操作。
    /// </summary>
    public sealed class MessageDialogViewModel : ObservableObject
    {
        private string title = string.Empty;
        private string message = string.Empty;

        /// <summary>
        /// 设计器使用的无参构造函数。
        /// </summary>
        public MessageDialogViewModel()
        {
            title = "提示";
            message = "这是一条示例提示。";
            Kind = Services.WpfDialogKind.Info;
            Buttons = Services.WpfDialogButtons.Ok;
        }

        /// <summary>
        /// 初始化 <see cref="MessageDialogViewModel"/> 的新实例。
        /// </summary>
        public MessageDialogViewModel(string dialogTitle, string dialogMessage, Services.WpfDialogKind kind, Services.WpfDialogButtons buttons)
        {
            title = dialogTitle ?? string.Empty;
            message = dialogMessage ?? string.Empty;
            Kind = kind;
            Buttons = buttons;
        }

        /// <summary>
        /// 窗口标题。
        /// </summary>
        public string Title
        {
            get { return title; }
            private set { SetField(ref title, value); }
        }

        /// <summary>
        /// 提示正文。
        /// </summary>
        public string Message
        {
            get { return message; }
            private set { SetField(ref message, value); }
        }

        /// <summary>
        /// 提示类型。
        /// </summary>
        public Services.WpfDialogKind Kind { get; private set; }

        /// <summary>
        /// 按钮组合。
        /// </summary>
        public Services.WpfDialogButtons Buttons { get; private set; }

        /// <summary>
        /// 是否显示“确定”。
        /// </summary>
        public bool ShowOk
        {
            get { return Buttons == Services.WpfDialogButtons.Ok; }
        }

        /// <summary>
        /// 是否显示“是”。
        /// </summary>
        public bool ShowYes
        {
            get { return Buttons == Services.WpfDialogButtons.YesNo || Buttons == Services.WpfDialogButtons.YesNoCancel; }
        }

        /// <summary>
        /// 是否显示“否”。
        /// </summary>
        public bool ShowNo
        {
            get { return ShowYes; }
        }

        /// <summary>
        /// 是否显示“取消”。
        /// </summary>
        public bool ShowCancel
        {
            get { return Buttons == Services.WpfDialogButtons.YesNoCancel; }
        }

        /// <summary>
        /// 图标字形。
        /// </summary>
        public string IconGlyph
        {
            get
            {
                switch (Kind)
                {
                    case Services.WpfDialogKind.Warning: return "\uE7BA";
                    case Services.WpfDialogKind.Error: return "\uE783";
                    case Services.WpfDialogKind.Question: return "\uE9CE";
                    default: return "\uE946";
                }
            }
        }
    }
}
