using System;
using System.Net;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace 全自动网课核心
{
    /// <summary>
    /// Windows 剪贴板文本读取辅助类。
    /// </summary>
    public static class ClipboardHelper
    {
        [DllImport("user32.dll")]
        private static extern uint GetClipboardSequenceNumber();

        /// <summary>
        /// 获取剪贴板序列号。每次剪贴板内容发生变化时该值会递增，
        /// 可用于判断 Ctrl+C 是否真的把内容复制进了剪贴板。
        /// </summary>
        public static uint GetSequenceNumber()
        {
            return GetClipboardSequenceNumber();
        }

        /// <summary>
        /// 等待剪贴板序列号发生变化，用于确认复制操作已经生效。
        /// </summary>
        /// <param name="previousSequence">复制前的剪贴板序列号。</param>
        /// <param name="timeoutMilliseconds">最长等待时间（毫秒）。</param>
        /// <returns>剪贴板已更新返回 true；超时未更新返回 false。</returns>
        public static bool WaitForSequenceChange(uint previousSequence, int timeoutMilliseconds = 1000)
        {
            int waited = 0;
            while (waited <= timeoutMilliseconds)
            {
                if (GetClipboardSequenceNumber() != previousSequence)
                {
                    return true;
                }

                Thread.Sleep(20);
                waited += 20;
            }

            return GetClipboardSequenceNumber() != previousSequence;
        }

        /// <summary>
        /// 读取 Windows 剪贴板中的文本内容，统一返回纯文本字符串。
        /// 依次尝试的格式优先级为：UnicodeText → Text → RTF → HTML。
        /// </summary>
        /// <returns>
        /// 剪贴板中的纯文本内容；若剪贴板为空或不包含可识别的文本格式，则返回 <see cref="string.Empty"/>。
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// 当前线程不是 STA 线程时抛出。剪贴板操作要求调用线程为 STA。
        /// </exception>
        public static string GetClipboardPlainText()
        {
            Thread.Sleep(100);
            // 剪贴板操作要求 STA 线程
            if (Thread.CurrentThread.GetApartmentState() != ApartmentState.STA)
                throw new InvalidOperationException("剪贴板操作需要 STA 线程。");

            // 1. 优先读取纯文本，Unicode 优先
            if (Clipboard.ContainsText(TextDataFormat.UnicodeText))
                return Clipboard.GetText(TextDataFormat.UnicodeText);

            if (Clipboard.ContainsText(TextDataFormat.Text))
                return Clipboard.GetText(TextDataFormat.Text);

            // 2. 富文本 RTF
            if (Clipboard.ContainsData(DataFormats.Rtf))
            {
                string rtf = Clipboard.GetData(DataFormats.Rtf) as string;
                if (!string.IsNullOrEmpty(rtf))
                    return ExtractPlainTextFromRtf(rtf);
            }

            // 3. HTML 格式（来自网页、Word 等）
            if (Clipboard.ContainsData(DataFormats.Html))
            {
                string html = Clipboard.GetData(DataFormats.Html) as string;
                if (!string.IsNullOrEmpty(html))
                    return ExtractPlainTextFromHtml(html);
            }

            return string.Empty;
        }

        /// <summary>
        /// 将 RTF 富文本字符串转换为纯文本。
        /// </summary>
        /// <param name="rtf">RTF 格式字符串。</param>
        /// <returns>RTF 对应的纯文本内容。</returns>
        private static string ExtractPlainTextFromRtf(string rtf)
        {
            using (RichTextBox rtb = new RichTextBox())
            {
                rtb.Rtf = rtf;
                return rtb.Text;
            }
        }
        /// <summary>
        /// 将 Windows 剪贴板 HTML 格式（CF_HTML）转换为纯文本。
        /// </summary>
        /// <param name="clipboardHtml">
        /// 剪贴板中的 HTML 原始字符串，通常包含 CF_HTML 头部信息
        /// （如 Version、StartHTML、StartFragment、EndFragment 等）。
        /// </param>
        /// <returns>HTML 对应的纯文本内容。</returns>
        private static string ExtractPlainTextFromHtml(string clipboardHtml)
        {
            // 1. 根据 StartFragment / EndFragment 截取有效 HTML 片段
            string fragment = GetHtmlFragment(clipboardHtml);

            // 2. 移除 script / style 内容
            fragment = Regex.Replace(
                fragment,
                @"<(script|style)[^>]*>.*?</\1>",
                string.Empty,
                RegexOptions.IgnoreCase | RegexOptions.Singleline);

            // 3. 将块级标签的结束位置转换为换行，避免文字粘连
            fragment = Regex.Replace(
                fragment,
                @"<\s*(br|/p|/div|/li|/tr|/h[1-6])\s*/?\s*>",
                "\n",
                RegexOptions.IgnoreCase);

            // 4. 去掉所有剩余标签
            fragment = Regex.Replace(fragment, @"<[^>]+>", string.Empty);

            // 5. 解码 HTML 实体（&amp; &lt; &nbsp; 等）
            fragment = WebUtility.HtmlDecode(fragment);

            // 6. 规范化换行并去除首尾空白
            fragment = fragment.Replace("\r\n", "\n").Replace('\r', '\n');
            return fragment.Trim();
        }
        /// <summary>
        /// 从 CF_HTML 格式字符串中提取有效的 HTML 片段。
        /// 若无法解析 StartFragment / EndFragment 头部，则返回原始字符串。
        /// </summary>
        /// <param name="clipboardHtml">剪贴板中的 HTML 原始字符串。</param>
        /// <returns>去除 CF_HTML 头部后的 HTML 片段。</returns>
        private static string GetHtmlFragment(string clipboardHtml)
        {
            int start = GetHeaderValue(clipboardHtml, "StartFragment");
            int end = GetHeaderValue(clipboardHtml, "EndFragment");

            if (start >= 0 && end > start && end <= clipboardHtml.Length)
                return clipboardHtml.Substring(start, end - start);

            return clipboardHtml;
        }
        /// <summary>
        /// 从 CF_HTML 头部读取指定字段的整数值。
        /// </summary>
        /// <param name="header">CF_HTML 头部字符串。</param>
        /// <param name="name">字段名，例如 StartFragment、EndFragment。</param>
        /// <returns>字段对应的整数值；若未找到或解析失败，则返回 -1。</returns>
        private static int GetHeaderValue(string header, string name)
        {
            Match m = Regex.Match(header, name + @":(\d+)", RegexOptions.IgnoreCase);
            if (m.Success && int.TryParse(m.Groups[1].Value, out int value))
                return value;
            return -1;
        }
    }
}
