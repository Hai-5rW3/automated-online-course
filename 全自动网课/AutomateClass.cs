using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

namespace 全自动网课核心
{
    public class AutomateClass
    {
        public AutomateClass(Logger logger)
        {
            this.logger = logger;
            runTaskTimer = false;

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

        public bool RunTaskTimer { get => runTaskTimer; }

        /// <summary>
        /// 视频结束语OCR区域（可配置多个），每个区域左上、右下角点
        /// </summary>
        private Point[][] pointOCR_IsNexts;
        /// <summary>
        /// 视频结束语OCR区域（可配置多个）
        /// </summary>
        private Rectangle[] rectangleOCR_IsNexts;
        /// <summary>
        /// 答题窗口区域，左上、右下角点
        /// </summary>
        private Point[] pointOCR_Question;
        /// <summary>
        /// 答题窗口区域
        /// </summary>
        private Rectangle rectangleOCR_Question;
        /// <summary>
        /// 下一视频按钮
        /// </summary>
        private Point pointNextVideo;
        /// <summary>
        /// 关闭答题窗口按钮
        /// </summary>
        private Point pointExitQuestion;
        /// <summary>
        /// 答题窗口空白区域
        /// </summary>
        private Point pointQuestionNull;
        /// <summary>
        /// 关闭提示窗口按钮
        /// </summary>
        private Point pointExitTips;
        /// <summary>
        /// 关闭视频按钮
        /// </summary>
        private Point pointExitVideo;
        /// <summary>
        /// 选项所在区域，左上、右下角点
        /// </summary>
        private Point[] pointOptions;
        /// <summary>
        /// 选项所在区域
        /// </summary>
        private Rectangle rectangleOption;
        /// <summary>
        /// 结束语
        /// </summary>
        private string[] nextVideoTexts;
        /// <summary>
        /// 剩余要观看的视频数量
        /// </summary>
        private int remainingVideoCount;
        private Logger logger;
        private OcrEngine ocrEngine;
        private Thread taskTimer;
        private bool runTaskTimer;
        private IntPtr targetWindow = IntPtr.Zero;
        public string processFilePath = null;

        /// <summary>
        /// 按键/鼠标注入或目标窗口激活失败时触发，参数为可展示给用户的错误信息。
        /// </summary>
        public event Action<string> InputError;

        private const string ABCD = "ABCD";
        private static string[][] nextTextss = new string[][]
        {
            new string[]
            {
                "本视频中部分所用图片视频等资料来自网络仅做教学使用",

                "朩砚频巾所用图片砚频等资来自网1又1字",
                "朩砚频巾部所用图片砚频等资来自网纟吕仅字用",
            },
            new string[]
            {
                "温情唯美理性",
                "智慧树网wwwzhihuishucom熊孩子出品温情唯美理性",
                "能孩子工作室温情唯美理性到知到APP缘于学分课一路永相随",
                "缘于学分课一路永相随",

                "智慧树网wwshhuidhseoen弥子法温情唯美理性",
                "智慧树网wwwzhhunhucon孩子比温情唯美理性",
                "能孩子2作室温情唯美理性到HP知到APP缘于学分课一路水相随",
                "能孩子2作室温情唯美理性大到知到APP缘于学分课一路永相随",
            },
            new string[]
            {
                "EASTCHINAUNIVERSITYOFTECHNOLOGY",
                "东华理工大学EASTCHINAUNIVERSITYOFTECHNOLOGY1956敦本务实崇义奉公东华理工大学EASTCHINAUNIVERSITYOFTECHNOLOGY",

                "羊理工大学夷XOOONHSSEASTavERSmo9洋求尖东华理工大学EASTCHINAUNIVERSITYOFTECHNOLOGY",
            },
        };
        private static char[] nullChars = new char[] { ' ', '\t', ',', '，', '。', '、', '\r', '\n', '·', '丨', '|', '「', '.' };

        public bool SetData(string processFilePath, Rectangle[] rectangleOCR_IsNexts, Rectangle rectangleOCR_Question, Rectangle rectangleOption, Point pointNextVideo, Point pointExitQuestion, Point pointQuestionNull, Point pointExitTips, Point pointExitVideo, int nextVideoTextsIndex, int videoCount)
        {
            if (nextVideoTextsIndex < 0 || nextVideoTextsIndex >= nextTextss.Length)
            {
                logger.Error($"课程类型编号 {nextVideoTextsIndex} 无效，无法载入结束语规则。");
                return false;
            }

            if (rectangleOCR_IsNexts == null || rectangleOCR_IsNexts.Length == 0)
            {
                logger.Error("未配置视频结束语识别区域。");
                return false;
            }

            if (!runTaskTimer)
            {
                this.rectangleOCR_IsNexts = (Rectangle[])rectangleOCR_IsNexts.Clone();
                this.pointOCR_IsNexts = new Point[this.rectangleOCR_IsNexts.Length][];
                for (int i = 0; i < this.rectangleOCR_IsNexts.Length; i++)
                {
                    this.pointOCR_IsNexts[i] = GetPoints(this.rectangleOCR_IsNexts[i]);
                }
                this.pointOCR_Question = GetPoints(rectangleOCR_Question);
                this.rectangleOCR_Question = rectangleOCR_Question;
                this.pointNextVideo = pointNextVideo;
                this.pointExitQuestion = pointExitQuestion;
                this.pointQuestionNull = pointQuestionNull;
                this.pointExitTips = pointExitTips;
                this.pointExitVideo = pointExitVideo;
                this.pointOptions = GetPoints(rectangleOption);
                this.rectangleOption = rectangleOption;
                this.nextVideoTexts = nextTextss[nextVideoTextsIndex];
                this.remainingVideoCount = videoCount;
                this.processFilePath = processFilePath;
                return true;
            }
            else
            {
                return false;
            }
        }
        public void Run()
        {
            if (!runTaskTimer)
            {
                while (taskTimer != null && taskTimer.IsAlive)
                {
                    Thread.Sleep(100);
                }

                runTaskTimer = true;
                targetWindow = IntPtr.Zero;
                taskTimer = new Thread(TaskTimer);
                taskTimer.SetApartmentState(ApartmentState.STA);
                taskTimer.IsBackground = true;
                taskTimer.Start();
            }
        }
        public void Stop()
        {
            if (runTaskTimer)
            {
                runTaskTimer = false;
            }
        }
        /// <summary>
        /// 截取屏幕并 OCR
        /// </summary>
        public OcrResult OcrScreen(Rectangle rect)
        {
            return Task.Run(() => OcrScreenAsync(rect)).GetAwaiter().GetResult();
        }
        public string GetText(int x, int y, int l, int h, int milliseconds = 3000)
        {
            ProcessStartInfo processStartInfo = new ProcessStartInfo()
            {
                FileName = processFilePath,
                Arguments = $"--screenshot --clip screen=0 rect={x},{y},{l},{h}",
                UseShellExecute = false,
                CreateNoWindow = false,
            };
            bool error;
            using (Process process = Process.Start(processStartInfo))
            {
                error = !process.WaitForExit(milliseconds);
            }
            if (error)
                throw new Exception("OCR程序未能退出");
            return ClipboardHelper.GetClipboardPlainText();
        }
        public string GetText(Point point1, Point point2, int milliseconds = 3000)
        {
            return GetText(point1.X, point1.Y, point2.X - point1.X, point2.Y - point1.Y);
        }

        private void RaiseInputError(string message)
        {
            Action<string> handler = InputError;
            if (handler == null)
            {
                return;
            }

            try
            {
                handler(message);
            }
            catch (Exception ex)
            {
                logger.Error("通知输入错误失败", ex);
            }
        }

        /// <summary>
        /// 确保浏览器目标窗口存在并处于前台。若当前前台不是目标窗口，会尝试激活它。
        /// </summary>
        private void EnsureTargetForeground()
        {
            if (targetWindow != IntPtr.Zero && !InputSimulator.IsWindowHandleValid(targetWindow))
            {
                logger.Warn("目标窗口已关闭，重新查找浏览器窗口。");
                targetWindow = IntPtr.Zero;
            }

            if (targetWindow == IntPtr.Zero)
            {
                targetWindow = InputSimulator.FindLikelyTargetWindow();

                if (targetWindow == IntPtr.Zero)
                {
                    IntPtr foreground = InputSimulator.GetForegroundWindowHandle();
                    if (InputSimulator.IsUsableWindow(foreground))
                    {
                        targetWindow = foreground;
                        logger.Warn("未检测到浏览器窗口，回退到当前前台窗口：" + InputSimulator.DescribeWindow(targetWindow));
                    }
                }

                if (targetWindow == IntPtr.Zero)
                {
                    throw new InputSimulationException(
                        "未找到可操作的浏览器窗口。请先打开课程页面（Edge/Chrome 等），保持窗口可见后重试。");
                }

                logger.Info("目标窗口：" + InputSimulator.DescribeWindow(targetWindow));
            }

            if (!InputSimulator.IsForegroundWindow(targetWindow))
            {
                string error;
                if (!InputSimulator.TryActivateWindow(targetWindow, out error))
                {
                    throw new InputSimulationException("无法把浏览器窗口切换到前台：" + error);
                }

                Thread.Sleep(150);
            }
        }

        /// <summary>
        /// 向当前前台浏览器发送 Ctrl+A、Ctrl+C，并通过剪贴板序列号确认复制确实生效。
        /// </summary>
        private string CopySelectedText(string stage)
        {
            EnsureTargetForeground();

            uint sequence = ClipboardHelper.GetSequenceNumber();

            try
            {
                InputSimulator.SimulateCtrlKey('A');
                InputSimulator.SimulateCtrlKey('C');
            }
            catch (InputSimulationException ex)
            {
                throw new InputSimulationException(
                    string.Format("Ctrl+A/C 发送失败（{0}）：{1}", stage, ex.Message),
                    ex);
            }

            if (!ClipboardHelper.WaitForSequenceChange(sequence, 1000))
            {
                throw new InputSimulationException(
                    string.Format(
                        "Ctrl+A/C 未生效（{0}）。目标窗口：{1}；当前前台窗口：{2}。" +
                        "请确认浏览器窗口在前台、课程页面已获得焦点，并且程序与浏览器权限级别一致。",
                        stage,
                        InputSimulator.DescribeWindow(targetWindow),
                        InputSimulator.DescribeForegroundWindow()));
            }

            logger.Info("复制（" + stage + "）");

            try
            {
                return ClipboardHelper.GetClipboardPlainText();
            }
            catch (Exception ex)
            {
                throw new InputSimulationException("读取剪贴板失败：" + ex.Message, ex);
            }
        }

        private void TaskTimer()
        {
            Thread.Sleep(100);
            int intervalMax = 12_000;
            int intervalMin = 100;
            Stopwatch stopwatch = new Stopwatch();

            while (runTaskTimer)
            {
                try
                {
                    stopwatch.Restart();

                    string text1 = CopySelectedText("读取题目");
                    File.WriteAllText("复制.txt", text1, Encoding.UTF8);
                    string[] lines1 = text1.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    bool isQuestion = false;
                    bool isDuoxuan = false;
                    bool isStop = false;
                    int startIndex = -1;
                    int endIndex = -1;

                    #region 查找并初步分析题目
                    for (int i = 0; i < lines1.Length; i++)
                    {
                        if (lines1[i].Contains("【单选题】") || lines1[i].Contains("【判断题】"))
                        {
                            isQuestion = true;
                            startIndex = i;
                            logger.Info("发现单选");
                        }
                        if (lines1[i].Contains("【多选题】"))
                        {
                            isQuestion = true;
                            isDuoxuan = true;
                            startIndex = i;
                            logger.Info("发现多选");
                        }
                        if (lines1[i].StartsWith("正确答案"))
                        {
                            isStop = true;
                            logger.Warn("发现已完成的题目");
                        }
                        if (lines1[i].Contains("关闭"))
                        {
                            endIndex = i;
                            break;
                        }
                    }
                    #endregion

                    if (isQuestion && !isStop)
                    {
                        #region 统计选项数量
                        HashSet<char> allOptions = new HashSet<char>(4);
                        for (int i = startIndex; i <= endIndex; i++)
                        {
                            for (int j = 0; j < lines1[i].Length; j++)
                            {
                                if ('A' <= lines1[i][j] && lines1[i][j] <= 'D')
                                {
                                    allOptions.Add(lines1[i][j]);
                                }
                            }
                        }
                        int count = allOptions.Count;
                        logger.Info($"选项数量：{count}");
                        #endregion

                        bool isComplete = false;

                        for (int planIndex = 0; planIndex < 2 && (!isComplete); planIndex++)
                        {
                            Point[][] pointss = GetPointss(planIndex, count, allOptions);
                            if (pointss is null)
                            {
                                logger.Warn("查询选项位置失败");
                                continue;
                            }

                            for (int pointIndex = 0; pointIndex < pointss.Length; pointIndex++)
                            {
                                foreach (char c in allOptions)
                                {
                                    logger.Info($"选项{c}的位置是 ({pointss[pointIndex][c - 'A'].X},{pointss[pointIndex][c - 'A'].Y})");
                                }
                                #region 输入默认选项
                                if (isDuoxuan)
                                {
                                    for (int i = 0; i < pointss[pointIndex].Length; i++)
                                    {
                                        InputSimulator.SetMousePosition(pointss[pointIndex][i]);
                                        InputSimulator.SimulateLeftClick();
                                        Thread.Sleep(800);
                                    }
                                    logger.Info("输入默认选项（全选）");
                                }
                                else
                                {
                                    InputSimulator.SetMousePosition(pointss[pointIndex][0]);
                                    InputSimulator.SimulateLeftClick();
                                    Thread.Sleep(800);
                                    logger.Info("输入默认选项（A选项）");
                                }
                                #endregion

                                #region 搜索答案
                                string text2 = CopySelectedText("搜索答案");
                                string[] lines2 = text2.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                                HashSet<char> answer = new HashSet<char>(4);
                                foreach (string line in lines2)
                                {
                                    if (line.StartsWith("正确答案："))
                                    {
                                        foreach (char c in line)
                                        {
                                            if ('A' <= c && c <= 'D')
                                            {
                                                answer.Add(c);
                                                logger.Info($"找到答案 {c}");
                                            }
                                        }
                                        break;
                                    }
                                }
                                #endregion

                                #region 输入正确答案
                                if (isDuoxuan)
                                {
                                    foreach (char c in allOptions)
                                    {
                                        if (!answer.Contains(c))
                                        {
                                            InputSimulator.SetMousePosition(pointss[pointIndex][c - 'A']);
                                            InputSimulator.SimulateLeftClick();
                                            Thread.Sleep(800);
                                        }
                                    }
                                }
                                else
                                {
                                    foreach (char c in answer)
                                    {
                                        InputSimulator.SetMousePosition(pointss[pointIndex][c - 'A']);
                                        InputSimulator.SimulateLeftClick();
                                        Thread.Sleep(800);
                                    }
                                }
                                #endregion

                                #region 关闭弹窗并播放视频
                                InputSimulator.SetMousePosition(pointExitQuestion);
                                InputSimulator.SimulateLeftClick();
                                Thread.Sleep(1000);
                                InputSimulator.SimulateLeftClick();
                                #endregion

                                #region 检查并关闭提示窗口
                                string text3 = CopySelectedText("检查提示窗口");
                                if (text3.Contains("未做答的弹题不能关闭"))
                                {
                                    logger.Info("发现提示窗口，题目未完成");
                                    //isTips = true;

                                    InputSimulator.SetMousePosition(pointExitTips);
                                    InputSimulator.SimulateLeftClick();
                                    Thread.Sleep(800);
                                }
                                else
                                {
                                    isComplete = true;
                                    break;
                                }
                                #endregion
                            }

                        }
                    }
                    else if (isStop)
                    {
                        #region 关闭弹窗并播放视频
                        InputSimulator.SetMousePosition(pointExitQuestion);
                        InputSimulator.SimulateLeftClick();
                        Thread.Sleep(2000);
                        InputSimulator.SimulateLeftClick();
                        #endregion

                        #region 检查并关闭提示窗口
                        string text3 = CopySelectedText("检查提示窗口");
                        if (text3.Contains("未做答的弹题不能关闭"))
                        {
                            InputSimulator.SetMousePosition(pointExitTips);
                            InputSimulator.SimulateLeftClick();
                            Thread.Sleep(800);
                        }
                        #endregion
                    }
                    else
                    {
                        #region 判断是否为视频结尾并尝试跳转
                        // 可以配置多个结束语区域，所有区域的识别结果都与同一个 nextVideoTexts 比较。
                        // Umi-OCR 不支持并发，因此多个区域必须逐个识别，不能同时启动多个识别进程。
                        for (int regionIndex = 0; regionIndex < rectangleOCR_IsNexts.Length; regionIndex++)
                        {
                            Rectangle region = rectangleOCR_IsNexts[regionIndex];
                            if (region.Width <= 0 || region.Height <= 0)
                            {
                                continue;
                            }

                            string text;
                            if (processFilePath is null)
                            {
                                OcrResult ocrResult = OcrScreen(region);
                                text = ocrResult != null ? ocrResult.Text : string.Empty;
                                text = text ?? string.Empty;
                                logger.Info($"WinOCR（结束语区域 {regionIndex + 1}）成功，结果为：{text.Replace('\r', ' ').Replace('\n', ' ')}");
                            }
                            else
                            {
                                text = GetText(pointOCR_IsNexts[regionIndex][0], pointOCR_IsNexts[regionIndex][1]) ?? string.Empty;
                                logger.Info($"UmiOCR（结束语区域 {regionIndex + 1}）成功，结果为：{text.Replace('\r', ' ').Replace('\n', ' ')}");
                            }

                            if (!IsVideoEndText(text))
                            {
                                continue;
                            }

                            //end
                            if (remainingVideoCount - 1 >= 0)
                            {
                                remainingVideoCount--;
                            }
                            else
                            {
                                logger.Info("视频任务已完成");
                                InputSimulator.SetMousePosition(pointExitVideo);
                                InputSimulator.SimulateLeftClick();
                                return;
                            }

                            logger.Info("判断视频已结束");
                            InputSimulator.SetMousePosition(pointNextVideo);
                            InputSimulator.SimulateLeftClick();
                            Thread.Sleep(2000);
                            InputSimulator.SetMousePosition(pointExitQuestion);
                            InputSimulator.SimulateLeftClick();
                            break;
                        }
                        #endregion
                    }

                    stopwatch.Stop();
                    logger.Info($"事件处理耗时：{stopwatch.Elapsed}");
                    int intervalNow = intervalMax - Convert.ToInt32(stopwatch.Elapsed.TotalMilliseconds);
                    if (intervalNow < intervalMin)
                    {
                        Thread.Sleep(intervalMin);
                    }
                    else
                    {
                        Thread.Sleep(intervalNow);
                    }
                }
                catch (InputSimulationException ex)
                {
                    logger.Error("按键发送失败，3s后重试：" + ex.Message, ex);
                    RaiseInputError(ex.Message);
                    Thread.Sleep(3000);
                }
                catch (Exception ex)
                {
                    logger.Error("监视器异常，3s后重启", ex);
                    Thread.Sleep(3000);
                }
            }
            logger.Info("监视器正常退出");
        }
        private Point[][] GetPointss(int planIndex, int count, HashSet<char> allOptions)
        {
            if (planIndex == 1)
            {
                logger.Info("尝试使用OCR获取选项位置");

                #region 对题目窗口截图并执行OCR
                InputSimulator.SetMousePosition(pointQuestionNull);
                InputSimulator.SimulateLeftClick();
                Thread.Sleep(300);
                OcrResult ocrResult = OcrScreen(rectangleOCR_Question);
                logger.Info($"WinOCR成功，结果为：{ocrResult.Text.Replace('\r', ' ').Replace('\n', ' ')}");
                Dictionary<char, List<OcrWord>> optionAndOcrWords = new Dictionary<char, List<OcrWord>>(count);
                foreach (OcrLine ocrLine in ocrResult.Lines)
                {
                    foreach (OcrWord ocrWord in ocrLine.Words)
                    {
                        foreach (char c in allOptions)
                        {
                            if (ocrWord.Text.Contains(c))
                            {
                                if (!optionAndOcrWords.ContainsKey(c))
                                {
                                    optionAndOcrWords[c] = new List<OcrWord>();
                                }
                                optionAndOcrWords[c].Add(ocrWord);
                                break;
                            }
                        }
                    }
                }
                #endregion

                #region 确定选项位置
                List<Point[]> pointss = new List<Point[]>();
                int[] optionIndexs = new int[count + 1];
                if (optionAndOcrWords.Count == count)
                {
                    while (optionIndexs[count] >= 1)
                    {
                        Point[] points = new Point[count];
                        foreach (char c in allOptions)
                        {
                            int Compare(OcrWord x, OcrWord y)
                            {
                                if (x.BoundingRect.Y < y.BoundingRect.Y)
                                    return -1;
                                else if (x.BoundingRect.Y == y.BoundingRect.Y)
                                    return 0;
                                else
                                    return 1;
                            }
                            optionAndOcrWords[c].Sort(Compare);

                            OcrWord ocrWord = optionAndOcrWords[c][optionIndexs[c - 'A']];
                            points[c - 'A'] = new Point(Convert.ToInt32(ocrWord.BoundingRect.X + ocrWord.BoundingRect.Width / 2) + pointOCR_Question[0].X, Convert.ToInt32(ocrWord.BoundingRect.Y + ocrWord.BoundingRect.Height) + pointOCR_Question[0].Y);
                        }
                        pointss.Add(points);

                        //optionIndexs++
                        optionIndexs[0]++;
                        for (int i = 0; i < count; i++)
                        {
                            if (optionIndexs[i] >= optionAndOcrWords[ABCD[i]].Count)
                            {
                                optionIndexs[i] = 0;
                                optionIndexs[i + 1]++;
                            }
                        }
                    }
                }
                else
                {
                    logger.Error("未能找到全部选项位置");
                    return null;
                }
                #endregion

                return pointss.ToArray();
            }
            else if (planIndex == 0)
            {
                logger.Info("尝试通过鼠标类型确定位置");
                int x = (pointOptions[0].X + pointOptions[1].X) / 2;
                bool InRegion(int i)
                {
                    InputSimulator.SetMousePosition(x, i);
                    Thread.Sleep(100);
                    CursorType cursorType = CursorHelper.GetCurrentCursorType();
                    logger.Info($"位置 ({x},{i}) 的鼠标类型为 {CursorHelper.GetDisplayName(cursorType)}");
                    return CursorHelper.GetCurrentCursorType() == CursorType.Hand;
                }
                int min = pointOptions[0].Y;
                int max = pointOptions[1].Y;
                int p = (min + max) / 2;
                if (!InRegion(p))
                {
                    p = min - 1;
                    for (int i = min; i <= max; i++)
                    {
                        if (InRegion(i))
                        {
                            p = i;
                            break;
                        }
                    }
                }
                if (p == min - 1)
                {
                    logger.Warn("未找到任何选项位置");
                    return null;
                }

                int lo = min, hi = p;
                while (lo < hi)
                {
                    int mid = lo + (hi - lo) / 2;
                    if (InRegion(mid))
                        hi = mid;
                    else
                        lo = mid + 1;
                }
                int L = lo;

                lo = p;
                hi = max;
                while (lo < hi)
                {
                    int mid = lo + (hi - lo + 1) / 2; // 上取整，避免死循环
                    if (InRegion(mid))
                        lo = mid;
                    else
                        hi = mid - 1;
                }
                int R = lo;

                int len = (R - L) / count;
                Point[] points = new Point[count];
                for (int i = 0; i < count; i++)
                {
                    points[i] = new Point(x, i * len + len / 2 + L);
                }

                return new Point[][] { points };
            }
            else
            {
                logger.Fatal($"{nameof(planIndex)} 溢出");
                throw new Exception();
            }
        }
        /// <summary>
        /// 按字符出现次数计算相似度（忽略顺序，考虑重复字符）
        /// </summary>
        private static double ByCharCount(string s1, string s2, bool ignoreCase = false)
        {
            s1 = s1 ?? string.Empty;
            s2 = s2 ?? string.Empty;

            if (ignoreCase)
            {
                s1 = s1.ToLowerInvariant();
                s2 = s2.ToLowerInvariant();
            }

            if (s1.Length == 0 && s2.Length == 0) return 1.0;
            if (s1.Length == 0 || s2.Length == 0) return 0.0;

            Dictionary<char, int> count1 = new Dictionary<char, int>();
            foreach (char c in s1)
            {
                if (count1.ContainsKey(c))
                    count1[c]++;
                else
                    count1[c] = 1;
            }

            int common = 0;
            foreach (char c in s2)
            {
                int n;
                if (count1.TryGetValue(c, out n) && n > 0)
                {
                    common++;
                    count1[c] = n - 1;
                }
            }

            return 2.0 * common / (s1.Length + s2.Length);
        }
        /// <summary>
        /// 判断一段 OCR 文本是否命中视频结束语规则。
        /// 多个结束语区域共用同一个 <see cref="nextVideoTexts"/>，任一区域命中即视为视频结束。
        /// </summary>
        private bool IsVideoEndText(string text)
        {
            if (string.IsNullOrEmpty(text) || nextVideoTexts == null)
            {
                return false;
            }

            StringBuilder sb = new StringBuilder(text.Length);
            foreach (char c in text)
            {
                if (!nullChars.Contains(c))
                {
                    sb.Append(c);
                }
            }

            string cleaned = sb.ToString();
            for (int i = 0; i < nextVideoTexts.Length; i++)
            {
                if (ByCharCount(cleaned, nextVideoTexts[i]) > 0.8)
                {
                    return true;
                }
            }

            return false;
        }
        private Point[] GetPoints(Rectangle rectangle)
        {
            return new Point[2]
            {
                rectangle.Location,
                new Point(rectangle.Right,rectangle.Bottom),
            };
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
        public async Task<SoftwareBitmap> BitmapToSoftwareBitmapAsync(Bitmap bitmap)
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
        private async Task<OcrResult> OcrScreenAsync(Rectangle rect)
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
}
