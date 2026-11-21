using System;
using System.Windows;
using 全自动网课核心;

namespace 全自动网课WPF.Services
{
    /// <summary>
    /// 把核心日志输出到 WPF 界面。
    /// 核心的检查线程不是 UI 线程，因此这里统一调度回界面线程。
    /// </summary>
    public sealed class ObservableLogOutput : LogOutput
    {
        private readonly Action<string> append;

        /// <summary>
        /// 初始化 <see cref="ObservableLogOutput"/> 的新实例。
        /// </summary>
        public ObservableLogOutput(Action<string> append)
        {
            this.append = append;
        }

        /// <summary>
        /// 写入一条日志。
        /// </summary>
        public override void Write(LogEntry entry)
        {
            if (append == null || entry == null)
            {
                return;
            }

            try
            {
                Application application = Application.Current;
                if (application != null && application.Dispatcher != null && !application.Dispatcher.CheckAccess())
                {
                    application.Dispatcher.BeginInvoke(new Action(() => append(entry.ToString())));
                }
                else
                {
                    append(entry.ToString());
                }
            }
            catch (Exception)
            {
                // 日志输出失败不能影响自动化线程。
            }
        }

    }
}
