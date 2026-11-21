using System;
using System.Windows;
using System.Windows.Threading;
using 全自动网课WPF.Services;
using 全自动网课WPF.ViewModels;

namespace 全自动网课WPF
{
    /// <summary>
    /// 应用程序入口。
    /// 启动时只创建视图模型与窗口；配置读取由视图模型在窗口显示后执行，
    /// 避免设计器或构造函数执行文件操作。
    /// </summary>
    public partial class App : Application
    {
        /// <summary>
        /// 启动应用。
        /// </summary>
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            DispatcherUnhandledException += App_DispatcherUnhandledException;

            try
            {
                string configPath = ParseConfigPath(e.Args);
                MainViewModel viewModel = MainViewModel.CreateRuntime(configPath);
                MainWindow window = new MainWindow();
                window.DataContext = viewModel;
                MainWindow = window;
                window.Show();

                viewModel.Initialize();
                viewModel.OnViewLoaded();
            }
            catch (Exception ex)
            {
                WpfDialogService.ShowError(
                    MainWindow,
                    "启动失败",
                    "程序启动时遇到问题。" + Environment.NewLine + Environment.NewLine + ex.Message);
                Shutdown(1);
            }
        }

        private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            try
            {
                WpfDialogService.ShowError(
                    MainWindow,
                    "程序遇到问题",
                    "程序遇到未处理的错误。" + Environment.NewLine + Environment.NewLine + e.Exception.Message);
            }
            catch (Exception)
            {
            }

            e.Handled = true;
        }

        private static string ParseConfigPath(string[] args)
        {
            if (args == null)
            {
                return null;
            }

            for (int index = 0; index < args.Length; index++)
            {
                string argument = args[index];
                if (string.IsNullOrWhiteSpace(argument))
                {
                    continue;
                }

                if (string.Equals(argument, "--config", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(argument, "/config", StringComparison.OrdinalIgnoreCase))
                {
                    if (index + 1 < args.Length)
                    {
                        return args[index + 1];
                    }
                }
                else if (argument.StartsWith("--config=", StringComparison.OrdinalIgnoreCase))
                {
                    return argument.Substring("--config=".Length);
                }
            }

            return null;
        }
    }
}
