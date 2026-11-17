using System;
using System.Runtime.InteropServices;

namespace 全自动网课核心
{
    /// <summary>
    /// 鼠标指针类型。
    /// </summary>
    public enum CursorType
    {
        /// <summary>未知或自定义光标。</summary>
        Unknown = 0,

        /// <summary>正常选择。</summary>
        Normal,

        /// <summary>文本选择（I 形）。</summary>
        IBeam,

        /// <summary>链接选择（手形）。</summary>
        Hand,

        /// <summary>等待（忙）。</summary>
        Wait,

        /// <summary>后台等待。</summary>
        AppStarting,

        /// <summary>十字。</summary>
        Cross,

        /// <summary>禁止。</summary>
        No,

        /// <summary>移动（全部调整）。</summary>
        SizeAll,

        /// <summary>垂直调整。</summary>
        SizeNS,

        /// <summary>水平调整。</summary>
        SizeWE,

        /// <summary>对角线调整（西北-东南）。</summary>
        SizeNWSE,

        /// <summary>对角线调整（东北-西南）。</summary>
        SizeNESW,

        /// <summary>向上箭头。</summary>
        Up,

        /// <summary>帮助。</summary>
        Help,

        /// <summary>光标隐藏。</summary>
        Hidden,

        /// <summary>无光标句柄。</summary>
        None
    }

    /// <summary>
    /// 鼠标指针辅助类。
    /// </summary>
    public static class CursorHelper
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct CURSORINFO
        {
            public int cbSize;
            public int flags;
            public IntPtr hCursor;
            public POINT ptScreenPos;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool GetCursorInfo(ref CURSORINFO pci);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern IntPtr LoadCursor(IntPtr hInstance, IntPtr lpCursorName);

        private const int CURSOR_SHOWING = 0x00000001;

        private const int OCR_NORMAL = 32512;
        private const int OCR_IBEAM = 32513;
        private const int OCR_WAIT = 32514;
        private const int OCR_CROSS = 32515;
        private const int OCR_UP = 32516;
        private const int OCR_SIZENWSE = 32642;
        private const int OCR_SIZENESW = 32643;
        private const int OCR_SIZEWE = 32644;
        private const int OCR_SIZENS = 32645;
        private const int OCR_SIZEALL = 32646;
        private const int OCR_NO = 32648;
        private const int OCR_HAND = 32649;
        private const int OCR_APPSTARTING = 32650;
        private const int OCR_HELP = 32651;

        /// <summary>
        /// 获取当前系统鼠标指针类型。该操作不依赖调用方窗体，鼠标位于其他程序上时也可获取。
        /// </summary>
        /// <returns>当前鼠标指针类型；若无法识别则返回 <see cref="CursorType.Unknown"/>。</returns>
        public static CursorType GetCurrentCursorType()
        {
            CURSORINFO ci = new CURSORINFO();
            ci.cbSize = Marshal.SizeOf(typeof(CURSORINFO));

            if (!GetCursorInfo(ref ci))
                return CursorType.Unknown;

            if ((ci.flags & CURSOR_SHOWING) == 0)
                return CursorType.Hidden;

            IntPtr h = ci.hCursor;
            if (h == IntPtr.Zero)
                return CursorType.None;

            if (h == LoadCursor(IntPtr.Zero, (IntPtr)OCR_NORMAL)) return CursorType.Normal;
            if (h == LoadCursor(IntPtr.Zero, (IntPtr)OCR_IBEAM)) return CursorType.IBeam;
            if (h == LoadCursor(IntPtr.Zero, (IntPtr)OCR_HAND)) return CursorType.Hand;
            if (h == LoadCursor(IntPtr.Zero, (IntPtr)OCR_WAIT)) return CursorType.Wait;
            if (h == LoadCursor(IntPtr.Zero, (IntPtr)OCR_APPSTARTING)) return CursorType.AppStarting;
            if (h == LoadCursor(IntPtr.Zero, (IntPtr)OCR_CROSS)) return CursorType.Cross;
            if (h == LoadCursor(IntPtr.Zero, (IntPtr)OCR_NO)) return CursorType.No;
            if (h == LoadCursor(IntPtr.Zero, (IntPtr)OCR_SIZEALL)) return CursorType.SizeAll;
            if (h == LoadCursor(IntPtr.Zero, (IntPtr)OCR_SIZENS)) return CursorType.SizeNS;
            if (h == LoadCursor(IntPtr.Zero, (IntPtr)OCR_SIZEWE)) return CursorType.SizeWE;
            if (h == LoadCursor(IntPtr.Zero, (IntPtr)OCR_SIZENWSE)) return CursorType.SizeNWSE;
            if (h == LoadCursor(IntPtr.Zero, (IntPtr)OCR_SIZENESW)) return CursorType.SizeNESW;
            if (h == LoadCursor(IntPtr.Zero, (IntPtr)OCR_UP)) return CursorType.Up;
            if (h == LoadCursor(IntPtr.Zero, (IntPtr)OCR_HELP)) return CursorType.Help;

            return CursorType.Unknown;
        }

        /// <summary>
        /// 获取鼠标指针类型对应的中文显示名称。
        /// </summary>
        /// <param name="cursorType">鼠标指针类型。</param>
        /// <returns>中文显示名称。</returns>
        public static string GetDisplayName(CursorType cursorType)
        {
            switch (cursorType)
            {
                case CursorType.Normal: return "正常选择";
                case CursorType.IBeam: return "文本选择";
                case CursorType.Hand: return "链接选择";
                case CursorType.Wait: return "等待";
                case CursorType.AppStarting: return "后台等待";
                case CursorType.Cross: return "十字";
                case CursorType.No: return "禁止";
                case CursorType.SizeAll: return "移动";
                case CursorType.SizeNS: return "垂直调整";
                case CursorType.SizeWE: return "水平调整";
                case CursorType.SizeNWSE: return "对角线调整 NWSE";
                case CursorType.SizeNESW: return "对角线调整 NESW";
                case CursorType.Up: return "向上箭头";
                case CursorType.Help: return "帮助";
                case CursorType.Hidden: return "光标隐藏";
                case CursorType.None: return "无光标";
                default: return "未知/自定义";
            }
        }
    }
}
