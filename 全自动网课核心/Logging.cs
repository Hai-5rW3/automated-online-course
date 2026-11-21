using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace 全自动网课核心
{
    /// <summary>
    /// 日志级别。
    /// </summary>
    public enum LogLevel
    {
        /// <summary>
        /// 调试信息。
        /// </summary>
        Debug = 0,
        /// <summary>
        /// 普通信息。
        /// </summary>
        Info = 1,
        /// <summary>
        /// 警告信息。
        /// </summary>
        Warn = 2,
        /// <summary>
        /// 错误信息。
        /// </summary>
        Error = 3,
        /// <summary>
        /// 致命错误。
        /// </summary>
        Fatal = 4
    }

    /// <summary>
    /// 表示一条日志记录。
    /// </summary>
    public sealed class LogEntry
    {
        /// <summary>
        /// 初始化 <see cref="LogEntry"/> 类的新实例。
        /// </summary>
        /// <param name="level">日志级别。</param>
        /// <param name="message">日志消息。</param>
        /// <param name="category">日志分类。</param>
        /// <param name="exception">关联异常。</param>
        public LogEntry(LogLevel level, string message, string category = null, Exception exception = null)
        {
            Timestamp = DateTime.Now;
            Level = level;
            Message = message ?? string.Empty;
            Category = category ?? string.Empty;
            Exception = exception;
            ThreadId = Thread.CurrentThread.ManagedThreadId;
        }

        /// <summary>
        /// 获取日志时间。
        /// </summary>
        public DateTime Timestamp { get; private set; }
        /// <summary>
        /// 获取日志级别。
        /// </summary>
        public LogLevel Level { get; private set; }
        /// <summary>
        /// 获取日志消息。
        /// </summary>
        public string Message { get; private set; }
        /// <summary>
        /// 获取关联的异常，可能为 null。
        /// </summary>
        public Exception Exception { get; private set; }
        /// <summary>
        /// 获取日志分类。
        /// </summary>
        public string Category { get; private set; }
        /// <summary>
        /// 获取线程 ID。
        /// </summary>
        public int ThreadId { get; private set; }

        /// <summary>
        /// 返回格式化后的日志文本。
        /// </summary>
        /// <returns>格式化后的日志文本。</returns>
        public override string ToString()
        {
            StringBuilder sb = new StringBuilder();

            sb.Append(Timestamp.ToString("yyyy-MM-dd HH:mm:ss.fff"));
            sb.Append(" [");
            sb.Append(Level.ToString().ToUpperInvariant().PadRight(5));
            sb.Append("] [T");
            sb.Append(ThreadId);
            sb.Append("]");

            if (!string.IsNullOrEmpty(Category))
            {
                sb.Append(" [");
                sb.Append(Category);
                sb.Append("]");
            }

            sb.Append(' ');
            sb.Append(Message);

            if (Exception != null)
            {
                sb.AppendLine();
                sb.Append(Exception.ToString());
            }

            return sb.ToString();
        }
    }

    /// <summary>
    /// 日志输出目标的抽象类。所有日志输出实现都应继承此类。
    /// </summary>
    public abstract class LogOutput : IDisposable
    {
        /// <summary>
        /// 将指定的日志记录写入输出目标。
        /// </summary>
        /// <param name="entry">要写入的日志记录。</param>
        public abstract void Write(LogEntry entry);
        /// <summary>
        /// 刷新输出目标中的缓冲数据。
        /// </summary>
        public virtual void Flush()
        {
        }

        /// <summary>
        /// 释放由当前输出目标占用的资源。
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }
        /// <summary>
        /// 释放由当前输出目标占用的非托管资源，并可选释放托管资源。
        /// </summary>
        /// <param name="disposing">为 true 时释放托管资源；否则仅释放非托管资源。</param>
        protected virtual void Dispose(bool disposing)
        {
        }
    }

    /// <summary>
    /// 将日志输出到控制台的 <see cref="LogOutput"/> 实现。
    /// </summary>
    public sealed class ConsoleLogOutput : LogOutput
    {
        /// <summary>
        /// 初始化 <see cref="ConsoleLogOutput"/> 类的新实例。
        /// </summary>
        /// <param name="useColor">是否使用控制台颜色区分日志级别。</param>
        public ConsoleLogOutput(bool useColor = true)
        {
            _useColor = useColor;
        }

        private readonly object _syncRoot = new object();
        private readonly bool _useColor;
        private bool _disposed;

        /// <summary>
        /// 将日志记录写入控制台。
        /// </summary>
        /// <param name="entry">要写入的日志记录。</param>
        /// <exception cref="ArgumentNullException"><paramref name="entry"/> 为 null。</exception>
        /// <exception cref="ObjectDisposedException">当前输出目标已释放。</exception>
        public override void Write(LogEntry entry)
        {
            if (entry == null)
            {
                throw new ArgumentNullException("entry");
            }

            lock (_syncRoot)
            {
                ThrowIfDisposed();

                ConsoleColor originalColor = Console.ForegroundColor;

                try
                {
                    if (_useColor)
                    {
                        Console.ForegroundColor = GetColor(entry.Level);
                    }

                    Console.WriteLine(entry.ToString());
                }
                finally
                {
                    if (_useColor)
                    {
                        Console.ForegroundColor = originalColor;
                    }
                }
            }
        }

        /// <summary>
        /// 释放当前输出目标。
        /// </summary>
        /// <param name="disposing">为 true 时释放托管资源。</param>
        protected override void Dispose(bool disposing)
        {
            lock (_syncRoot)
            {
                _disposed = true;
            }

            base.Dispose(disposing);
        }

        private static ConsoleColor GetColor(LogLevel level)
        {
            switch (level)
            {
                case LogLevel.Debug:
                    return ConsoleColor.DarkGray;
                case LogLevel.Info:
                    return ConsoleColor.Gray;
                case LogLevel.Warn:
                    return ConsoleColor.Yellow;
                case LogLevel.Error:
                    return ConsoleColor.Red;
                case LogLevel.Fatal:
                    return ConsoleColor.DarkRed;
                default:
                    return ConsoleColor.Gray;
            }
        }
        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException("ConsoleLogOutput");
            }
        }
    }

    /// <summary>
    /// 将日志输出到文件的 <see cref="LogOutput"/> 实现。
    /// </summary>
    public sealed class FileLogOutput : LogOutput
    {
        private readonly object _syncRoot = new object();
        private readonly string _filePath;
        private StreamWriter _writer;
        private bool _disposed;

        /// <summary>
        /// 初始化 <see cref="FileLogOutput"/> 类的新实例。
        /// </summary>
        /// <param name="filePath">日志文件路径。相对路径将基于当前工作目录。</param>
        /// <param name="encoding">文件编码；为 null 时使用不带 BOM 的 UTF-8。</param>
        /// <param name="append">为 true 时追加到现有文件；否则覆盖现有文件。</param>
        /// <param name="autoFlush">为 true 时每次写入后自动刷新。</param>
        /// <exception cref="ArgumentException"><paramref name="filePath"/> 为 null、空或仅包含空白。</exception>
        public FileLogOutput(string filePath, Encoding encoding = null, bool append = true, bool autoFlush = true)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("日志文件路径不能为空。", "filePath");
            }

            _filePath = Path.GetFullPath(filePath);

            string directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            Encoding actualEncoding = encoding ?? new UTF8Encoding(false);
            FileMode fileMode = append ? FileMode.Append : FileMode.Create;

            FileStream stream = new FileStream(_filePath, fileMode, FileAccess.Write, FileShare.Read);
            _writer = new StreamWriter(stream, actualEncoding);
            _writer.AutoFlush = autoFlush;
        }

        /// <summary>
        /// 获取当前日志文件的完整路径。
        /// </summary>
        public string FilePath
        {
            get { return _filePath; }
        }

        /// <summary>
        /// 将日志记录写入文件。
        /// </summary>
        /// <param name="entry">要写入的日志记录。</param>
        /// <exception cref="ArgumentNullException"><paramref name="entry"/> 为 null。</exception>
        /// <exception cref="ObjectDisposedException">当前输出目标已释放。</exception>
        public override void Write(LogEntry entry)
        {
            if (entry == null)
            {
                throw new ArgumentNullException("entry");
            }

            lock (_syncRoot)
            {
                ThrowIfDisposed();
                _writer.WriteLine(entry.ToString());
            }
        }

        /// <summary>
        /// 刷新文件缓冲区。
        /// </summary>
        public override void Flush()
        {
            lock (_syncRoot)
            {
                if (_writer != null)
                {
                    _writer.Flush();
                }
            }
        }

        /// <summary>
        /// 释放当前输出目标使用的文件资源。
        /// </summary>
        /// <param name="disposing">为 true 时释放托管资源。</param>
        protected override void Dispose(bool disposing)
        {
            if (_disposed)
            {
                return;
            }

            if (disposing)
            {
                lock (_syncRoot)
                {
                    if (_writer != null)
                    {
                        try
                        {
                            _writer.Flush();
                        }
                        catch
                        {
                            // 释放时忽略刷新异常。
                        }

                        _writer.Dispose();
                        _writer = null;
                    }

                    _disposed = true;
                }
            }

            base.Dispose(disposing);
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException("FileLogOutput");
            }
        }
    }
    /// <summary>
    /// 向 <see cref="TextBox"/> 输出日志
    /// </summary>
    public sealed class TextBoxLogOutput : LogOutput
    {
        /// <summary>
        /// 初始化 <see cref="TextBoxLogOutput"/> 的新实例
        /// </summary>
        /// <param name="textBox">日志输出位置</param>
        public TextBoxLogOutput(TextBox textBox)
        {
            this.textBox = textBox;
        }

        private readonly TextBox textBox;

        /// <summary>
        /// 写入日志
        /// </summary>
        /// <param name="entry">一条日志信息</param>
        public override void Write(LogEntry entry)
        {
            if (textBox.InvokeRequired)
            {
                textBox.Invoke(new Action(() => { textBox.Text += entry.ToString() + "\r\n"; }));
            }
            else
            {
                textBox.Text += entry.ToString() + "\r\n";
            }
        }
    }

    /// <summary>
    /// 提供线程安全的日志记录功能，并将日志分派到多个 <see cref="LogOutput"/>。
    /// </summary>
    public sealed class Logger : IDisposable
    {
        private readonly object _syncRoot = new object();
        private readonly List<LogOutput> _outputs = new List<LogOutput>();
        private readonly string _category;
        private LogLevel _minLevel;
        private bool _disposed;

        /// <summary>
        /// 初始化 <see cref="Logger"/> 类的新实例。
        /// </summary>
        /// <param name="category">日志分类名称。</param>
        /// <param name="minLevel">最低日志级别。</param>
        public Logger(string category = null, LogLevel minLevel = LogLevel.Debug)
        {
            _category = category ?? string.Empty;
            _minLevel = minLevel;
        }

        /// <summary>
        /// 获取日志分类名称。
        /// </summary>
        public string Category
        {
            get { return _category; }
        }

        /// <summary>
        /// 获取或设置最低日志级别。低于该级别的日志将被忽略。
        /// </summary>
        public LogLevel MinLevel
        {
            get
            {
                lock (_syncRoot)
                {
                    return _minLevel;
                }
            }
            set
            {
                lock (_syncRoot)
                {
                    _minLevel = value;
                }
            }
        }

        /// <summary>
        /// 添加一个日志输出目标。
        /// </summary>
        /// <param name="output">要添加的日志输出目标。</param>
        /// <exception cref="ArgumentNullException"><paramref name="output"/> 为 null。</exception>
        /// <exception cref="ObjectDisposedException">当前日志记录器已释放。</exception>
        public void AddOutput(LogOutput output)
        {
            if (output == null)
            {
                throw new ArgumentNullException("output");
            }

            lock (_syncRoot)
            {
                ThrowIfDisposed();

                if (!_outputs.Contains(output))
                {
                    _outputs.Add(output);
                }
            }
        }

        /// <summary>
        /// 移除一个日志输出目标。
        /// </summary>
        /// <param name="output">要移除的日志输出目标。</param>
        /// <returns>如果成功移除，则为 true；否则为 false。</returns>
        public bool RemoveOutput(LogOutput output)
        {
            if (output == null)
            {
                return false;
            }

            lock (_syncRoot)
            {
                return _outputs.Remove(output);
            }
        }

        /// <summary>
        /// 移除所有日志输出目标。
        /// </summary>
        public void ClearOutputs()
        {
            lock (_syncRoot)
            {
                _outputs.Clear();
            }
        }

        /// <summary>
        /// 写入一条指定级别的日志。
        /// </summary>
        /// <param name="level">日志级别。</param>
        /// <param name="message">日志消息。</param>
        /// <param name="exception">关联异常，可为 null。</param>
        /// <exception cref="ObjectDisposedException">当前日志记录器已释放。</exception>
        public void Log(LogLevel level, string message, Exception exception = null)
        {
            LogEntry entry;
            LogOutput[] outputs;

            lock (_syncRoot)
            {
                ThrowIfDisposed();

                if (level < _minLevel)
                {
                    return;
                }

                entry = new LogEntry(level, message, _category, exception);
                outputs = _outputs.ToArray();
            }

            foreach (LogOutput output in outputs)
            {
                try
                {
                    output.Write(entry);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("日志输出失败：" + ex);
                }
            }
        }

        /// <summary>
        /// 写入调试级别日志。
        /// </summary>
        /// <param name="message">日志消息。</param>
        public void Debug(string message)
        {
            Log(LogLevel.Debug, message);
        }

        /// <summary>
        /// 写入信息级别日志。
        /// </summary>
        /// <param name="message">日志消息。</param>
        public void Info(string message)
        {
            Log(LogLevel.Info, message);
        }

        /// <summary>
        /// 写入警告级别日志。
        /// </summary>
        /// <param name="message">日志消息。</param>
        public void Warn(string message)
        {
            Log(LogLevel.Warn, message);
        }

        /// <summary>
        /// 写入错误级别日志。
        /// </summary>
        /// <param name="message">日志消息。</param>
        /// <param name="exception">关联异常，可为 null。</param>
        public void Error(string message, Exception exception = null)
        {
            Log(LogLevel.Error, message, exception);
        }

        /// <summary>
        /// 写入致命错误级别日志。
        /// </summary>
        /// <param name="message">日志消息。</param>
        /// <param name="exception">关联异常，可为 null。</param>
        public void Fatal(string message, Exception exception = null)
        {
            Log(LogLevel.Fatal, message, exception);
        }

        /// <summary>
        /// 刷新所有日志输出目标。
        /// </summary>
        public void Flush()
        {
            LogOutput[] outputs;

            lock (_syncRoot)
            {
                outputs = _outputs.ToArray();
            }

            foreach (LogOutput output in outputs)
            {
                try
                {
                    output.Flush();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("刷新日志输出失败：" + ex);
                }
            }
        }

        /// <summary>
        /// 释放当前日志记录器及其所有输出目标。
        /// </summary>
        public void Dispose()
        {
            LogOutput[] outputs;

            lock (_syncRoot)
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
                outputs = _outputs.ToArray();
                _outputs.Clear();
            }

            foreach (LogOutput output in outputs)
            {
                try
                {
                    output.Dispose();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("释放日志输出失败：" + ex);
                }
            }
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException("Logger");
            }
        }
    }

    /// <summary>
    /// 提供默认日志记录器的静态入口。
    /// </summary>
    public static class Log
    {
        private static readonly Logger DefaultLogger = new Logger("Default", LogLevel.Debug);

        /// <summary>
        /// 获取默认日志记录器。
        /// </summary>
        public static Logger Default
        {
            get { return DefaultLogger; }
        }

        /// <summary>
        /// 向默认日志记录器添加输出目标。
        /// </summary>
        /// <param name="output">日志输出目标。</param>
        public static void AddOutput(LogOutput output)
        {
            DefaultLogger.AddOutput(output);
        }

        /// <summary>
        /// 写入调试级别日志。
        /// </summary>
        /// <param name="message">日志消息。</param>
        public static void Debug(string message)
        {
            DefaultLogger.Debug(message);
        }

        /// <summary>
        /// 写入信息级别日志。
        /// </summary>
        /// <param name="message">日志消息。</param>
        public static void Info(string message)
        {
            DefaultLogger.Info(message);
        }

        /// <summary>
        /// 写入警告级别日志。
        /// </summary>
        /// <param name="message">日志消息。</param>
        public static void Warn(string message)
        {
            DefaultLogger.Warn(message);
        }

        /// <summary>
        /// 写入错误级别日志。
        /// </summary>
        /// <param name="message">日志消息。</param>
        /// <param name="exception">关联异常，可为 null。</param>
        public static void Error(string message, Exception exception = null)
        {
            DefaultLogger.Error(message, exception);
        }

        /// <summary>
        /// 写入致命错误级别日志。
        /// </summary>
        /// <param name="message">日志消息。</param>
        /// <param name="exception">关联异常，可为 null。</param>
        public static void Fatal(string message, Exception exception = null)
        {
            DefaultLogger.Fatal(message, exception);
        }

        /// <summary>
        /// 刷新默认日志记录器的所有输出目标。
        /// </summary>
        public static void Flush()
        {
            DefaultLogger.Flush();
        }

        /// <summary>
        /// 关闭默认日志记录器并释放其输出目标。
        /// </summary>
        public static void Shutdown()
        {
            DefaultLogger.Dispose();
        }
    }
}
