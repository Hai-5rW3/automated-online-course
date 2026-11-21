using System;
using System.Windows;
using System.Windows.Input;
using 全自动网课WPF.Services;
using 全自动网课WPF.ViewModels;

namespace 全自动网课WPF.Views
{
    /// <summary>
    /// 统一 WPF 风格的消息窗口。
    /// </summary>
    public partial class MessageDialogWindow : Window
    {
        private readonly MessageDialogViewModel viewModel;

        /// <summary>
        /// 设计器使用的无参构造函数。
        /// </summary>
        public MessageDialogWindow()
        {
            InitializeComponent();
            viewModel = new MessageDialogViewModel();
            DataContext = viewModel;
            Choice = WpfDialogChoice.Cancel;
        }

        /// <summary>
        /// 初始化 <see cref="MessageDialogWindow"/> 的新实例。
        /// </summary>
        public MessageDialogWindow(string title, string message, WpfDialogKind kind, WpfDialogButtons buttons)
        {
            InitializeComponent();
            viewModel = new MessageDialogViewModel(title, message, kind, buttons);
            DataContext = viewModel;
            Choice = WpfDialogChoice.Cancel;
        }

        /// <summary>
        /// 用户选择结果。
        /// </summary>
        public WpfDialogChoice Choice { get; private set; }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            if (viewModel.ShowOk && OkButton.IsVisible)
            {
                OkButton.Focus();
            }
            else if (viewModel.ShowYes && YesButton.IsVisible)
            {
                YesButton.Focus();
            }
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                CloseWith(WpfDialogChoice.Cancel);
            }
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                try
                {
                    DragMove();
                }
                catch (InvalidOperationException)
                {
                }
            }
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            CloseWith(WpfDialogChoice.Ok);
        }

        private void Yes_Click(object sender, RoutedEventArgs e)
        {
            CloseWith(WpfDialogChoice.Yes);
        }

        private void No_Click(object sender, RoutedEventArgs e)
        {
            CloseWith(WpfDialogChoice.No);
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            CloseWith(WpfDialogChoice.Cancel);
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            CloseWith(WpfDialogChoice.Cancel);
        }

        private void CloseWith(WpfDialogChoice choice)
        {
            Choice = choice;
            Close();
        }
    }
}
