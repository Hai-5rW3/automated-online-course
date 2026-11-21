using System;
using System.ComponentModel;
using System.Windows;
using 全自动网课WPF.ViewModels;

namespace 全自动网课WPF
{
    /// <summary>
    /// 主窗口。构造函数只初始化 XAML，不读取文件、不启动线程，
    /// 以保证 Visual Studio 设计器可以正常预览。
    /// </summary>
    public partial class MainWindow : Window
    {
        /// <summary>
        /// 初始化 <see cref="MainWindow"/> 的新实例。
        /// </summary>
        public MainWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // 高 DPI 或小屏幕下按工作区限制窗口尺寸，避免底部状态栏或按钮跑到屏幕外。
            Rect workArea = SystemParameters.WorkArea;
            double maxWidth = Math.Max(MinWidth, workArea.Width - 32);
            double maxHeight = Math.Max(MinHeight, workArea.Height - 32);
            bool resized = false;
            if (Width > maxWidth)
            {
                Width = maxWidth;
                resized = true;
            }

            if (Height > maxHeight)
            {
                Height = maxHeight;
                resized = true;
            }

            if (resized)
            {
                Left = workArea.Left + (workArea.Width - Width) / 2;
                Top = workArea.Top + (workArea.Height - Height) / 2;
            }

            MainViewModel viewModel = DataContext as MainViewModel;
            if (viewModel != null)
            {
                viewModel.OnViewLoaded();
            }
        }

        private void Window_Closing(object sender, CancelEventArgs e)
        {
            MainViewModel viewModel = DataContext as MainViewModel;
            if (viewModel != null && !viewModel.ConfirmClose())
            {
                e.Cancel = true;
            }
        }
    }
}
