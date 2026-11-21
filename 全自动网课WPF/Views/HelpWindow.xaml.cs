using System.Windows;

namespace 全自动网课WPF.Views
{
    /// <summary>
    /// 使用说明窗口。
    /// </summary>
    public partial class HelpWindow : Window
    {
        /// <summary>
        /// 初始化 <see cref="HelpWindow"/> 的新实例。
        /// </summary>
        public HelpWindow()
        {
            InitializeComponent();
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
