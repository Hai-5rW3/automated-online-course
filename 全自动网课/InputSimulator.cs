using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace 全自动网课核心
{
    /// <summary>
    /// 按键/鼠标注入失败时引发的异常。调用方应把它作为“可向用户提示的输入错误”处理。
    /// </summary>
    public sealed class InputSimulationException : Exception
    {
        /// <summary>
        /// 初始化 <see cref="InputSimulationException"/> 的新实例。
        /// </summary>
        public InputSimulationException(string message)
            : base(message)
        {
        }

        /// <summary>
        /// 初始化 <see cref="InputSimulationException"/> 的新实例。
        /// </summary>
        public InputSimulationException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }

    /// <summary>
    /// 提供获取/设置鼠标位置、模拟鼠标左键单击、模拟 Ctrl 组合键的静态帮助类。
    /// 键盘和鼠标注入使用 <c>SendInput</c>，并通过返回值检测 UIPI/权限拦截，不再静默失败。
    /// </summary>
    public static class InputSimulator
    {
        private const int InputDelay = 30;
        private const uint INPUT_MOUSE = 0;
        private const uint INPUT_KEYBOARD = 1;
        private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        private const uint MOUSEEVENTF_LEFTUP = 0x0004;
        private const ushort VK_CONTROL = 0x11;
        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const int ERROR_ACCESS_DENIED = 5;
        private const int SW_RESTORE = 9;
        private const uint GW_HWNDNEXT = 2;

        private static readonly string[] BrowserProcessNames =
        {
            "msedge", "microsoftedge", "microsoftedgecp", "chrome", "firefox",
            "iexplore", "opera", "brave", "vivaldi"
        };

        private static readonly string[] ShellWindowClasses =
        {
            "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd",
            "Windows.UI.Core.CoreWindow", "ApplicationManager_DesktopShellWindow",
            "DV2ControlHost", "NotifyIconOverflowWindow"
        };

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct HARDWAREINPUT
        {
            public uint uMsg;
            public ushort wParamL;
            public ushort wParamH;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct INPUTUNION
        {
            [FieldOffset(0)]
            public MOUSEINPUT mi;
            [FieldOffset(0)]
            public KEYBDINPUT ki;
            [FieldOffset(0)]
            public HARDWAREINPUT hi;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public uint type;
            public INPUTUNION u;
        }

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetCursorPos(int x, int y);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint numberOfInputs, INPUT[] inputs, int sizeOfInputStructure);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern IntPtr GetTopWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool EnumChildWindows(IntPtr hWndParent, EnumChildProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, IntPtr lpdwProcessId);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

        [DllImport("user32.dll")]
        private static extern IntPtr SetFocus(IntPtr hWnd);

        private delegate bool EnumChildProc(IntPtr hWnd, IntPtr lParam);

        private static IntPtr foundRenderWidget;

        /// <summary>
        /// 获取当前鼠标在屏幕上的位置。
        /// </summary>
        /// <returns>鼠标当前位置的屏幕坐标。</returns>
        /// <exception cref="Win32Exception">调用 Win32 API 失败时引发。</exception>
        public static Point GetMousePosition()
        {
            POINT point;
            if (!GetCursorPos(out point))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }

            return new Point(point.X, point.Y);
        }

        /// <summary>
        /// 将鼠标移动到屏幕上的指定位置。
        /// </summary>
        /// <param name="x">目标位置的 X 坐标，屏幕坐标。</param>
        /// <param name="y">目标位置的 Y 坐标，屏幕坐标。</param>
        /// <exception cref="Win32Exception">调用 Win32 API 失败时引发。</exception>
        public static void SetMousePosition(int x, int y)
        {
            if (!SetCursorPos(x, y))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }
        }

        /// <summary>
        /// 将鼠标移动到屏幕上的指定位置。
        /// </summary>
        /// <param name="point">目标位置，屏幕坐标。</param>
        /// <exception cref="Win32Exception">调用 Win32 API 失败时引发。</exception>
        public static void SetMousePosition(Point point)
        {
            SetMousePosition(point.X, point.Y);
        }

        /// <summary>
        /// 在当前鼠标位置模拟一次鼠标左键单击。
        /// </summary>
        /// <exception cref="InputSimulationException">鼠标注入被系统拒绝时引发。</exception>
        public static void SimulateLeftClick()
        {
            bool leftDown = false;

            try
            {
                SendMouse(MOUSEEVENTF_LEFTDOWN);
                leftDown = true;
                Thread.Sleep(InputDelay);
                SendMouse(MOUSEEVENTF_LEFTUP);
                leftDown = false;
            }
            finally
            {
                if (leftDown)
                {
                    try
                    {
                        SendMouse(MOUSEEVENTF_LEFTUP);
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine("释放鼠标左键失败：" + ex.Message);
                    }
                }
            }
        }

        /// <summary>
        /// 模拟按下 Ctrl 键并同时按下指定虚拟键，然后依次释放。
        /// 使用 SendInput，并在 finally 中确保 Ctrl 与目标键都已抬起，避免按键卡住。
        /// </summary>
        /// <param name="virtualKey">目标键的虚拟键码，例如 0x43 表示 C 键。</param>
        /// <exception cref="InputSimulationException">按键注入被系统拒绝时引发。</exception>
        public static void SimulateCtrlKey(byte virtualKey)
        {
            bool ctrlDown = false;
            bool keyDown = false;

            try
            {
                SendKey(VK_CONTROL, false);
                ctrlDown = true;
                Thread.Sleep(InputDelay);

                SendKey(virtualKey, false);
                keyDown = true;
                Thread.Sleep(InputDelay);

                SendKey(virtualKey, true);
                keyDown = false;
                Thread.Sleep(InputDelay);

                SendKey(VK_CONTROL, true);
                ctrlDown = false;
            }
            finally
            {
                if (keyDown)
                {
                    SendKeyNoThrow(virtualKey, true);
                }

                if (ctrlDown)
                {
                    SendKeyNoThrow(VK_CONTROL, true);
                }
            }
        }

        /// <summary>
        /// 模拟 Ctrl 组合键。仅支持字母 A-Z 和数字 0-9。
        /// </summary>
        /// <param name="key">组合键中的字符，例如 'C' 表示 Ctrl+C。</param>
        /// <exception cref="ArgumentOutOfRangeException">当字符不是字母或数字时引发。</exception>
        /// <exception cref="InputSimulationException">按键注入被系统拒绝时引发。</exception>
        public static void SimulateCtrlKey(char key)
        {
            if (key >= 'a' && key <= 'z')
            {
                key = char.ToUpperInvariant(key);
            }

            if ((key >= 'A' && key <= 'Z') || (key >= '0' && key <= '9'))
            {
                SimulateCtrlKey((byte)key);
                return;
            }

            throw new ArgumentOutOfRangeException("key", "仅支持字母 A-Z 和数字 0-9。");
        }

        /// <summary>
        /// 获取当前前台窗口句柄。
        /// </summary>
        public static IntPtr GetForegroundWindowHandle()
        {
            return GetForegroundWindow();
        }

        /// <summary>
        /// 判断指定窗口是否仍然存在。
        /// </summary>
        public static bool IsWindowHandleValid(IntPtr hWnd)
        {
            return hWnd != IntPtr.Zero && IsWindow(hWnd);
        }

        /// <summary>
        /// 判断指定窗口是否是当前进程的窗口。
        /// </summary>
        public static bool IsOwnedByCurrentProcess(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero)
            {
                return false;
            }

            try
            {
                uint processId;
                GetWindowThreadProcessId(hWnd, out processId);
                return processId != 0 && processId == (uint)Process.GetCurrentProcess().Id;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// 判断指定窗口是否可以作为输入目标：可见、有标题、不是本进程窗口、不是桌面/任务栏。
        /// </summary>
        public static bool IsUsableWindow(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero || !IsWindow(hWnd) || !IsWindowVisible(hWnd))
            {
                return false;
            }

            if (IsOwnedByCurrentProcess(hWnd) || IsShellWindow(hWnd))
            {
                return false;
            }

            return GetWindowTextLength(hWnd) > 0;
        }

        /// <summary>
        /// 判断指定窗口是否是浏览器窗口（Edge、Chrome、Firefox 等）。
        /// </summary>
        public static bool IsBrowserWindow(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero || !IsWindow(hWnd))
            {
                return false;
            }

            string processName = GetProcessName(hWnd);
            for (int i = 0; i < BrowserProcessNames.Length; i++)
            {
                if (string.Equals(processName, BrowserProcessNames[i], StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            string className = GetWindowClassName(hWnd);
            return className.IndexOf("Chrome_WidgetWin", StringComparison.OrdinalIgnoreCase) >= 0
                || className.IndexOf("MozillaWindowClass", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// 获取窗口标题。
        /// </summary>
        public static string GetWindowTitle(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero)
            {
                return string.Empty;
            }

            int length = GetWindowTextLength(hWnd);
            if (length <= 0)
            {
                return string.Empty;
            }

            StringBuilder builder = new StringBuilder(length + 1);
            GetWindowText(hWnd, builder, builder.Capacity);
            return builder.ToString();
        }

        /// <summary>
        /// 获取用于日志描述的窗口信息。
        /// </summary>
        public static string DescribeWindow(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero)
            {
                return "(无窗口)";
            }

            return string.Format(
                "\"{0}\" [进程: {1}, 类名: {2}]",
                GetWindowTitle(hWnd),
                GetProcessName(hWnd),
                GetWindowClassName(hWnd));
        }

        /// <summary>
        /// 获取当前前台窗口的描述信息。
        /// </summary>
        public static string DescribeForegroundWindow()
        {
            return DescribeWindow(GetForegroundWindow());
        }

        /// <summary>
        /// 判断指定窗口是否是当前前台窗口。
        /// </summary>
        public static bool IsForegroundWindow(IntPtr hWnd)
        {
            return hWnd != IntPtr.Zero && GetForegroundWindow() == hWnd;
        }

        /// <summary>
        /// 按 Z 序查找最靠前的浏览器窗口。
        /// </summary>
        public static IntPtr FindLikelyTargetWindow()
        {
            IntPtr hWnd = GetTopWindow(IntPtr.Zero);
            while (hWnd != IntPtr.Zero)
            {
                if (IsUsableWindow(hWnd) && IsBrowserWindow(hWnd))
                {
                    return hWnd;
                }

                hWnd = GetWindow(hWnd, GW_HWNDNEXT);
            }

            return IntPtr.Zero;
        }

        /// <summary>
        /// 尝试把指定窗口切换到前台并获得焦点。
        /// </summary>
        /// <param name="hWnd">目标窗口句柄。</param>
        /// <param name="error">失败原因。</param>
        /// <returns>成功返回 true。</returns>
        public static bool TryActivateWindow(IntPtr hWnd, out string error)
        {
            error = null;

            if (hWnd == IntPtr.Zero || !IsWindow(hWnd))
            {
                error = "目标窗口不存在或已关闭。";
                return false;
            }

            if (GetForegroundWindow() == hWnd)
            {
                return true;
            }

            if (IsIconic(hWnd))
            {
                ShowWindow(hWnd, SW_RESTORE);
            }

            IntPtr foreground = GetForegroundWindow();
            uint currentThreadId = GetCurrentThreadId();
            uint foregroundThreadId = GetWindowThreadProcessId(foreground, IntPtr.Zero);
            uint targetThreadId = GetWindowThreadProcessId(hWnd, IntPtr.Zero);
            bool attachedForeground = false;
            bool attachedTarget = false;

            try
            {
                // 允许跨线程设置前台窗口；不这样做时，Windows 经常只让任务栏图标闪烁。
                if (foregroundThreadId != 0 && foregroundThreadId != currentThreadId)
                {
                    attachedForeground = AttachThreadInput(currentThreadId, foregroundThreadId, true);
                }

                if (targetThreadId != 0 && targetThreadId != currentThreadId)
                {
                    attachedTarget = AttachThreadInput(currentThreadId, targetThreadId, true);
                }

                SetForegroundWindow(hWnd);

                for (int i = 0; i < 20; i++)
                {
                    if (GetForegroundWindow() == hWnd)
                    {
                        // Chromium（Edge/Chrome）的网页内容在 Chrome_RenderWidgetHostHWND 子窗口中。
                        // 把焦点直接交给网页，避免焦点停留在地址栏导致 Ctrl+A/C 复制的是 URL。
                        IntPtr renderWidget = FindRenderWidget(hWnd);
                        SetFocus(renderWidget != IntPtr.Zero ? renderWidget : hWnd);
                        Thread.Sleep(50);
                        return true;
                    }

                    Thread.Sleep(25);
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
            finally
            {
                if (attachedTarget)
                {
                    AttachThreadInput(currentThreadId, targetThreadId, false);
                }

                if (attachedForeground)
                {
                    AttachThreadInput(currentThreadId, foregroundThreadId, false);
                }
            }

            error = "Windows 前台窗口锁定导致 SetForegroundWindow 未生效，请手动点击一次浏览器窗口后重试。";
            return false;
        }

        private static void SendKey(ushort virtualKey, bool keyUp)
        {
            INPUT input = new INPUT();
            input.type = INPUT_KEYBOARD;
            input.u.ki.wVk = virtualKey;
            input.u.ki.wScan = 0;
            input.u.ki.dwFlags = keyUp ? KEYEVENTF_KEYUP : 0;
            input.u.ki.time = 0;
            input.u.ki.dwExtraInfo = IntPtr.Zero;

            INPUT[] inputs = new INPUT[] { input };
            uint sent = SendInput(1, inputs, Marshal.SizeOf(typeof(INPUT)));

            if (sent != 1)
            {
                int errorCode = Marshal.GetLastWin32Error();
                string hint = string.Empty;

                if (errorCode == ERROR_ACCESS_DENIED)
                {
                    hint = "（错误 5：UIPI/完整性级别不匹配，调用方不能向更高权限窗口注入输入）";
                }
                else if (errorCode != 0)
                {
                    hint = string.Format("（Win32 错误 {0}：{1}）", errorCode, new Win32Exception(errorCode).Message);
                }

                throw new InputSimulationException(
                    string.Format(
                        "SendInput 发送按键 0x{0:X2} 失败{1}。当前前台窗口：{2}",
                        virtualKey,
                        hint,
                        DescribeForegroundWindow()),
                    new Win32Exception(errorCode));
            }
        }

        private static void SendKeyNoThrow(ushort virtualKey, bool keyUp)
        {
            try
            {
                SendKey(virtualKey, keyUp);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("释放按键失败：" + ex.Message);
            }
        }

        private static void SendMouse(uint flags)
        {
            INPUT input = new INPUT();
            input.type = INPUT_MOUSE;
            input.u.mi.dwFlags = flags;
            input.u.mi.dwExtraInfo = IntPtr.Zero;

            INPUT[] inputs = new INPUT[] { input };
            uint sent = SendInput(1, inputs, Marshal.SizeOf(typeof(INPUT)));

            if (sent != 1)
            {
                int errorCode = Marshal.GetLastWin32Error();
                throw new InputSimulationException(
                    string.Format(
                        "SendInput 发送鼠标事件失败（Win32 错误 {0}）。当前前台窗口：{1}",
                        errorCode,
                        DescribeForegroundWindow()),
                    new Win32Exception(errorCode));
            }
        }

        private static string GetProcessName(IntPtr hWnd)
        {
            try
            {
                uint processId;
                GetWindowThreadProcessId(hWnd, out processId);
                if (processId == 0)
                {
                    return string.Empty;
                }

                using (Process process = Process.GetProcessById((int)processId))
                {
                    return process.ProcessName;
                }
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        private static string GetWindowClassName(IntPtr hWnd)
        {
            StringBuilder builder = new StringBuilder(256);
            GetClassName(hWnd, builder, builder.Capacity);
            return builder.ToString();
        }

        private static IntPtr FindRenderWidget(IntPtr hWnd)
        {
            foundRenderWidget = IntPtr.Zero;
            try
            {
                EnumChildWindows(hWnd, EnumChildCallback, IntPtr.Zero);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("查找浏览器网页子窗口失败：" + ex.Message);
            }

            return foundRenderWidget;
        }

        private static bool EnumChildCallback(IntPtr hWnd, IntPtr lParam)
        {
            string className = GetWindowClassName(hWnd);
            if (string.Equals(className, "Chrome_RenderWidgetHostHWND", StringComparison.OrdinalIgnoreCase))
            {
                foundRenderWidget = hWnd;
                return false;
            }

            return true;
        }

        private static bool IsShellWindow(IntPtr hWnd)
        {
            string className = GetWindowClassName(hWnd);
            for (int i = 0; i < ShellWindowClasses.Length; i++)
            {
                if (string.Equals(className, ShellWindowClasses[i], StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
