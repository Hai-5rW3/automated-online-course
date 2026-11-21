using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

namespace 全自动网课核心
{
    /// <summary>
    /// 截取屏幕内容并OCR识别
    /// </summary>
    public interface IOcrScreen
    {
        /// <summary>
        /// 截取屏幕内容并OCR识别（不可并发）
        /// </summary>
        /// <param name="rectangle_OcrScreen">要识别的屏幕区域</param>
        /// <returns>识别结果</returns>
        OcrScreenResult OcrScreen(Rectangle rectangle_OcrScreen);
        /// <summary>
        /// 截取屏幕内容并OCR识别（可等待，可并发）
        /// </summary>
        /// <param name="rectangle_OcrScreen">要识别的屏幕区域</param>
        /// <returns>识别结果</returns>
        Task<OcrScreenResult> OcrScreenAsync(Rectangle rectangle_OcrScreen);
        /// <summary>
        /// 日志
        /// </summary>
        Logger Logger { get; }
    }

    /// <summary>
    /// 对屏幕进行OCR识别后的结果
    /// </summary>
    public class OcrScreenResult
    {
        /// <summary>
        /// 初始化 <see cref="OcrScreenResult"/> 的新实例
        /// </summary>
        /// <param name="rectangle_OcrScreen">被识别的屏幕区域</param>
        /// <param name="text">处理后的带行与段落信息的文本</param>
        /// <param name="ocrWords">识别出的单词（矩形位置与单词文本）</param>
        /// <exception cref="ArgumentNullException"></exception>
        public OcrScreenResult(Rectangle rectangle_OcrScreen, string text, (Rectangle rect, string word)[] ocrWords)
        {
            if (text is null)
                throw new ArgumentNullException(nameof(text));
            if (ocrWords is null)
                throw new ArgumentNullException(nameof(ocrWords));
            Rectangle_OcrScreen = rectangle_OcrScreen;
            Text = text;
            OcrWords = ocrWords;
        }

        /// <summary>
        /// 被识别的屏幕区域
        /// </summary>
        public Rectangle Rectangle_OcrScreen { get; }
        /// <summary>
        /// 处理后的带行与段落信息的文本
        /// </summary>
        public string Text { get; }
        /// <summary>
        /// 识别出的单词（单词的矩形位置与单词文本）
        /// </summary>
        public (Rectangle rect, string text)[] OcrWords { get; }
    }

    /// <summary>
    /// 单例的使用WindowsOCR服务对屏幕区域OCR方法
    /// </summary>
    public class WinOcrScreen : IOcrScreen
    {
        private WinOcrScreen(Logger logger)
        {
            if (logger is null)
                throw new ArgumentNullException(nameof(logger));

            this.logger = logger;

            if (ocrEngine is null)
            {
                // 优先使用简体中文
                try
                {
                    Language lang = new Language("zh-Hans-CN");
                    if (OcrEngine.IsLanguageSupported(lang))
                    {
                        ocrEngine = OcrEngine.TryCreateFromLanguage(lang);
                    }
                }
                catch (Exception ex)
                {
                    logger.Error("Windows OCR API 初始化错误", ex);
                }
            }
            // 如果中文不可用，使用用户配置语言
            if (ocrEngine is null)
            {
                ocrEngine = OcrEngine.TryCreateFromUserProfileLanguages();
            }
            if (ocrEngine is null)
            {
                string available = string.Join(", ", OcrEngine.AvailableRecognizerLanguages.Select(l => l.LanguageTag));

                logger.Error(
                    "没有可用的 OCR 语言包。\n" +
                    "已安装的 OCR 语言：" + available + "\n\n" +
                    "请在 Windows 设置 -> 时间和语言 -> 语言和区域 中安装语言及“光学字符识别”功能。");
            }
            logger.Info($"当前 Windows OCR 语言包为 {ocrEngine?.RecognizerLanguage.DisplayName ?? "无"}");
        }

        private static readonly object singletonLock = new object();
        private static WinOcrScreen winOcrScreen;
        private Logger logger;
        private OcrEngine ocrEngine;
        private readonly object lockValue = new object();

        /// <summary>
        /// 日志
        /// </summary>
        public Logger Logger { get { return logger; } }

        /// <summary>
        /// 获取 <see cref="WinOcrScreen"/> 的单一实例
        /// </summary>
        /// <param name="logger">日志</param>
        /// <returns><see cref="WinOcrScreen"/> 的单一实例</returns>
        public static WinOcrScreen GetWinOcrScreen(Logger logger)
        {
            if (winOcrScreen is null)
            {
                lock (singletonLock)
                {
                    if (winOcrScreen is null)
                    {
                        winOcrScreen = new WinOcrScreen(logger);
                    }
                }
            }
            return winOcrScreen;
        }
        /// <summary>
        /// 截取屏幕内容并OCR识别（不可并发）
        /// </summary>
        /// <param name="rectangle_OcrScreen">要识别的屏幕区域</param>
        /// <returns>识别结果</returns>
        public OcrScreenResult OcrScreen(Rectangle rectangle_OcrScreen)
        {
            lock (lockValue)
            {
                return Task.Run(new Func<OcrScreenResult>(() => OcrScreenAsync(rectangle_OcrScreen).GetAwaiter().GetResult())).GetAwaiter().GetResult();
            }
        }
        /// <summary>
        /// 截取屏幕内容并OCR识别（可等待，可并发）
        /// </summary>
        /// <param name="rectangle_OcrScreen">要识别的屏幕区域</param>
        /// <returns>识别结果</returns>
        public async Task<OcrScreenResult> OcrScreenAsync(Rectangle rectangle_OcrScreen)
        {
            OcrResult ocrResult = await OcrScreenPrivateAsync(rectangle_OcrScreen);
            if (ocrResult is null)
                throw new InvalidOperationException("OCR 识别失败：OCR 引擎不可用或图像尺寸过大");
            List<(Rectangle rect, string word)> ocrWords = new List<(Rectangle rect, string word)>();
            foreach (OcrLine ocrLine in ocrResult.Lines)
            {
                foreach (OcrWord ocrWord in ocrLine.Words)
                {
                    Rectangle rectangle = new Rectangle
                        (rectangle_OcrScreen.X + (int)Math.Round(ocrWord.BoundingRect.X),
                        rectangle_OcrScreen.Y + (int)Math.Round(ocrWord.BoundingRect.Y),
                        (int)Math.Round(ocrWord.BoundingRect.Width),
                        (int)Math.Round(ocrWord.BoundingRect.Height));
                    ocrWords.Add((rectangle, ocrWord.Text));
                }
            }
            OcrScreenResult ocrScreenResult = new OcrScreenResult(rectangle_OcrScreen, ocrResult.Text, ocrWords.ToArray());
            logger.Info($"WinOCR对区域 ({ocrScreenResult.Rectangle_OcrScreen.X},{ocrScreenResult.Rectangle_OcrScreen.Y}) -> ({ocrScreenResult.Rectangle_OcrScreen.Right},{ocrScreenResult.Rectangle_OcrScreen.Bottom}) 的识别结果为结果为：{string.Join(" ", ocrScreenResult.Text.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))}");
            return ocrScreenResult;
        }

        /// <summary>
        /// 截取屏幕指定区域。rect 为屏幕坐标。
        /// </summary>
        private Bitmap CaptureScreen(Rectangle rect)
        {
            Bitmap bmp = new Bitmap(rect.Width, rect.Height, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.CopyFromScreen(rect.Left, rect.Top, 0, 0, rect.Size, CopyPixelOperation.SourceCopy);
            }
            return bmp;
        }
        /// <summary>
        /// 将 System.Drawing.Bitmap 转换为 WinRT SoftwareBitmap。
        /// </summary>
        private async Task<SoftwareBitmap> BitmapToSoftwareBitmapAsync(Bitmap bitmap)
        {
            // 1. 先拿到独立字节数组
            byte[] bytes;
            using (MemoryStream ms = new MemoryStream())
            {
                bitmap.Save(ms, ImageFormat.Png);
                bytes = ms.ToArray();
            }

            // 2. 用一个新的 MemoryStream，生命周期覆盖整个 async 过程
            MemoryStream ms2 = new MemoryStream(bytes);
            Windows.Storage.Streams.IRandomAccessStream ras = ms2.AsRandomAccessStream();

            try
            {
                BitmapDecoder decoder = await BitmapDecoder.CreateAsync(ras);

                SoftwareBitmap sb = await decoder.GetSoftwareBitmapAsync(
                    BitmapPixelFormat.Bgra8,
                    BitmapAlphaMode.Premultiplied,
                    new BitmapTransform(),
                    ExifOrientationMode.IgnoreExifOrientation,
                    ColorManagementMode.DoNotColorManage);

                return sb;
            }
            finally
            {
                // SoftwareBitmap 已经独立于流，这时释放是安全的
                ras.Dispose();
                ms2.Dispose();
            }
        }
        /// <summary>
        /// 对 Bitmap 进行 OCR。
        /// </summary>
        private async Task<OcrResult> OcrBitmapAsync(Bitmap bitmap, OcrEngine engine)
        {
            if (engine == null)
                throw new ArgumentNullException(nameof(engine));

            // 如果图像超过 OCR 引擎最大尺寸，按比例缩小（这里简单处理，未还原坐标）
            uint maxDim = OcrEngine.MaxImageDimension;
            if (bitmap.Width > maxDim || bitmap.Height > maxDim)
            {
                logger.Error($"图像尺寸过大，最大尺寸：{maxDim}*{maxDim}");
                return null;
                //double scale = Math.Min((double)maxDim / bitmap.Width, (double)maxDim / bitmap.Height);
                //Size newSize = new Size((int)(bitmap.Width * scale), (int)(bitmap.Height * scale));
                //using (Bitmap resized = new Bitmap(bitmap, newSize))
                //using (SoftwareBitmap sb = await BitmapToSoftwareBitmapAsync(resized))
                //{
                //    return await engine.RecognizeAsync(sb);
                //}
            }

            using (SoftwareBitmap softwareBitmap = await BitmapToSoftwareBitmapAsync(bitmap))
            {
                return await engine.RecognizeAsync(softwareBitmap);
            }
        }
        /// <summary>
        /// 截取屏幕并 OCR
        /// </summary>
        private async Task<OcrResult> OcrScreenPrivateAsync(Rectangle rect)
        {
            if (ocrEngine == null)
            {
                logger.Error("没有可用的 OCR 引擎，请安装 OCR 语言包");
                return null;
            }
            using (Bitmap bmp = CaptureScreen(rect))
            {
                Task<OcrResult> ocrResult = OcrBitmapAsync(bmp, ocrEngine);
                //ocrResult.Wait();
                return await ocrResult;
            }
        }
    }

    /// <summary>
    /// 单例的使用 Umi-OCR HTTP 服务对屏幕区域 OCR 的方法
    /// </summary>
    public class UmiOcrScreen : IOcrScreen
    {
        private UmiOcrScreen(Logger logger, ushort port, string exePath)
        {
            if (logger is null)
                throw new ArgumentNullException(nameof(logger));

            this.logger = logger;
            this.baseUrl = $"http://127.0.0.1:{port}";
            this.httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(60)
            };
            this.port = port;

            // 若目标端口无服务，则尝试以 --hide 启动 Umi-OCR
            EnsureServerRunning(exePath);
        }

        /// <summary>
        /// 启动 Umi-OCR 时使用的隐藏参数
        /// </summary>
        private const string HideArgument = "--hide";

        private static UmiOcrScreen umiOcrScreen;
        private static readonly object singletonLock = new object();

        private readonly Logger logger;
        private readonly object lockValue = new object();
        private readonly object baseUrlLock = new object();
        private readonly HttpClient httpClient;
        private string baseUrl;
        private ushort port;

        /// <summary>
        /// 日志
        /// </summary>
        public Logger Logger { get { return logger; } }
        /// <summary>
        /// Umi-OCR HTTP 服务端口
        /// </summary>
        public ushort Port
        {
            get => port;
            set
            {
                lock (baseUrlLock)
                {
                    port = value;
                    baseUrl = $"http://127.0.0.1:{port}";
                }
            }
        }

        /// <summary>
        /// 获取 <see cref="UmiOcrScreen"/> 的单一实例
        /// </summary>
        /// <param name="logger">日志</param>
        /// <param name="port">Umi-OCR HTTP 服务端口</param>
        /// <param name="exePath">Umi-OCR 可执行文件路径，可为 <see langword="null"/></param>
        public static UmiOcrScreen GetUmiOcrScreen(Logger logger, ushort port, string exePath)
        {
            if (umiOcrScreen is null)
            {
                lock (singletonLock)
                {
                    if (umiOcrScreen is null)
                    {
                        umiOcrScreen = new UmiOcrScreen(logger, port, exePath);
                    }
                    //else if (umiOcrScreen.logger != logger || umiOcrScreen.port != port || umiOcrScreen.exePath != exePath)
                    //{
                    //    lock (umiOcrScreen.lockValue)
                    //    {
                    //        umiOcrScreen = new UmiOcrScreen(logger, port, exePath);
                    //    }
                    //}
                }
            }
            return umiOcrScreen;
        }
        /// <summary>
        /// 截取屏幕内容并OCR识别（不可并发）
        /// </summary>
        public OcrScreenResult OcrScreen(Rectangle rectangle_OcrScreen)
        {
            lock (lockValue)
            {
                return Task.Run(new Func<OcrScreenResult>(
                    () => OcrScreenAsync(rectangle_OcrScreen).GetAwaiter().GetResult()))
                    .GetAwaiter().GetResult();
            }
        }
        /// <summary>
        /// 截取屏幕内容并OCR识别（可等待，可并发）
        /// </summary>
        public async Task<OcrScreenResult> OcrScreenAsync(Rectangle rectangle_OcrScreen)
        {
            string baseUrl;
            lock (baseUrlLock)
            {
                baseUrl = this.baseUrl;
            }
            string base64 = CaptureScreenAsBase64(rectangle_OcrScreen);

            // 手动拼接 JSON：base64 字符集为 ASCII，直接内联最省事
            string requestJson = "{\"base64\":\"" + base64 + "\",\"options\":{\"data.format\":\"dict\"}}";

            using (StringContent content = new StringContent(requestJson, Encoding.UTF8, "application/json"))
            using (HttpResponseMessage response = await httpClient.PostAsync($"{baseUrl}/api/ocr", content).ConfigureAwait(false))
            {
                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception(
                        $"Umi-OCR 接口 HTTP 错误：{(int)response.StatusCode} {response.ReasonPhrase}");
                }

                string respJson = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                OcrScreenResult ocrScreenResult = ParseResponse(rectangle_OcrScreen, respJson);
                logger.Info($"UmiOCR对区域 ({ocrScreenResult.Rectangle_OcrScreen.X},{ocrScreenResult.Rectangle_OcrScreen.Y}) -> ({ocrScreenResult.Rectangle_OcrScreen.Right},{ocrScreenResult.Rectangle_OcrScreen.Bottom}) 的识别结果为结果为：{string.Join(" ", ocrScreenResult.Text.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))}");
                return ocrScreenResult;
            }
        }

        /// <summary>
        /// 确保 Umi-OCR HTTP 服务可用；不可用时尝试以 --hide 参数启动，仅被构造函数调用
        /// </summary>
        private void EnsureServerRunning(string path)
        {
            if (IsServerAvailable(baseUrl))
            {
                logger.Info($"Umi-OCR HTTP 服务已就绪：{baseUrl}");
                return;
            }

            logger.Warn($"Umi-OCR HTTP 服务未响应（{baseUrl}），尝试以 \"{HideArgument}\" 参数启动 Umi-OCR...");

            if (path is null)
            {
                logger.Error("请手动启动 Umi-OCR 并在「全局设置 -> 高级 -> HTTP 服务」中启用服务，");
                return;
            }

            try
            {
                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = path,
                    Arguments = HideArgument,
                    UseShellExecute = false,
                    WorkingDirectory = Path.GetDirectoryName(path) ?? AppDomain.CurrentDomain.BaseDirectory
                };
                Process.Start(psi);
                logger.Info($"已启动 Umi-OCR：\"{path}\" {HideArgument}");
            }
            catch (Exception ex)
            {
                logger.Error("启动 Umi-OCR 失败", ex);
                return;
            }

            // 等待服务就绪，最多约 10 秒
            const int maxTries = 20;
            const int intervalMs = 500;
            for (int i = 0; i < maxTries; i++)
            {
                Thread.Sleep(intervalMs);
                if (IsServerAvailable(baseUrl))
                {
                    logger.Info($"Umi-OCR HTTP 服务已就绪：{baseUrl}（等待 {(i + 1) * intervalMs} ms）");
                    return;
                }
            }

            logger.Error(
                $"等待 Umi-OCR HTTP 服务启动超时（{maxTries * intervalMs} ms）。\n" +
                "请检查 Umi-OCR 是否已启用 HTTP 服务，或端口是否被占用。");
        }
        private bool IsServerAvailable(string baseUrl)
        {
            try
            {
                using (CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromSeconds(3)))
                using (HttpResponseMessage resp = httpClient.GetAsync($"{baseUrl}/api/ocr/get_options", cts.Token)
                                            .GetAwaiter().GetResult())
                {
                    return resp.IsSuccessStatusCode;
                }
            }
            catch
            {
                return false;
            }
        }
        /// <summary>
        /// 响应解析
        /// </summary>
        private OcrScreenResult ParseResponse(Rectangle rectangle_OcrScreen, string respJson)
        {
            using (JsonDocument doc = JsonDocument.Parse(respJson))
            {
                JsonElement root = doc.RootElement;
                if (!root.TryGetProperty("code", out JsonElement codeEl))
                    throw new Exception("Umi-OCR 返回结果缺少 code 字段：" + respJson);

                int code = codeEl.GetInt32();

                // 101：无文本
                if (code == 101)
                {
                    logger.Debug("Umi-OCR：无文本");
                    return new OcrScreenResult(
                        rectangle_OcrScreen, string.Empty, new (Rectangle, string)[0]);
                }

                // 其他非 100：失败
                if (code != 100)
                {
                    string msg = root.TryGetProperty("data", out JsonElement d) && d.ValueKind == JsonValueKind.String
                        ? d.GetString()
                        : "未知错误";
                    throw new Exception($"Umi-OCR 识别失败，code={code}：{msg}");
                }

                JsonElement data = root.GetProperty("data");

                // 意外返回了 text 格式（例如 options 未生效）
                if (data.ValueKind == JsonValueKind.String)
                {
                    return new OcrScreenResult(
                        rectangle_OcrScreen, data.GetString() ?? string.Empty, new (Rectangle, string)[0]);
                }

                List<(Rectangle rect, string word)> ocrWords = new List<(Rectangle rect, string word)>();
                StringBuilder textBuilder = new StringBuilder();

                foreach (JsonElement item in data.EnumerateArray())
                {
                    string text = item.GetProperty("text").GetString() ?? string.Empty;
                    string end = item.TryGetProperty("end", out JsonElement endEl) && endEl.ValueKind == JsonValueKind.String
                        ? (endEl.GetString() ?? string.Empty)
                        : string.Empty;

                    JsonElement box = item.GetProperty("box"); // [[x1,y1],[x2,y2],[x3,y3],[x4,y4]]
                    int minX = int.MaxValue, minY = int.MaxValue;
                    int maxX = int.MinValue, maxY = int.MinValue;
                    foreach (JsonElement pt in box.EnumerateArray())
                    {
                        int x = (int)Math.Round(pt[0].GetDouble());
                        int y = (int)Math.Round(pt[1].GetDouble());
                        if (x < minX) minX = x;
                        if (y < minY) minY = y;
                        if (x > maxX) maxX = x;
                        if (y > maxY) maxY = y;
                    }

                    // Umi-OCR 坐标是相对截取图像的，需要加上截取矩形左上角的屏幕偏移
                    Rectangle screenRect = new Rectangle(
                        rectangle_OcrScreen.X + minX,
                        rectangle_OcrScreen.Y + minY,
                        Math.Max(0, maxX - minX),
                        Math.Max(0, maxY - minY));
                    ocrWords.Add((screenRect, text));

                    // 按“本行文字 + 结束符 + 下一行文字 + …”恢复段落结构
                    textBuilder.Append(text);
                    textBuilder.Append(end);
                }

                return new OcrScreenResult(
                    rectangle_OcrScreen, textBuilder.ToString(), ocrWords.ToArray());
            }
        }
        /// <summary>
        /// 屏幕截图
        /// </summary>
        private string CaptureScreenAsBase64(Rectangle rect)
        {
            using (Bitmap bmp = new Bitmap(rect.Width, rect.Height, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.CopyFromScreen(rect.Left, rect.Top, 0, 0, rect.Size, CopyPixelOperation.SourceCopy);
                }
                using (MemoryStream ms = new MemoryStream())
                {
                    bmp.Save(ms, ImageFormat.Png);
                    return Convert.ToBase64String(ms.ToArray());
                }
            }
        }
    }
}
