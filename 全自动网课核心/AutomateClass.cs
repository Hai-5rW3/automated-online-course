using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading;

namespace 全自动网课核心
{
    /// <summary>
    /// 全自动网课
    /// </summary>
    public class AutomateClass
    {
        /// <summary>
        /// 初始化 <see cref="AutomateClass"/> 的新实例
        /// </summary>
        /// <param name="logger">日志</param>
        /// <param name="automateClassConfig">全自动网课配置信息</param>
        /// <exception cref="ArgumentNullException">当 <paramref name="logger"/> 或 <paramref name="automateClassConfig"/> 为 <see langword="null"/> 时抛出。</exception>
        /// <exception cref="ArgumentOutOfRangeException">当配置中的 OCR 类型不是受支持的类型时抛出。</exception>
        public AutomateClass(Logger logger, AutomateClassConfig automateClassConfig)
        {
            if (logger is null)
                throw new ArgumentNullException(nameof(logger));
            if (automateClassConfig is null)
                throw new ArgumentNullException(nameof(automateClassConfig));

            this.logger = logger;
            this.config = automateClassConfig;
            logger.Debug($"开始初始化 OCR 屏幕识别，OCR 类型：{automateClassConfig.OcrConfig.OcrType}。");
            switch (automateClassConfig.OcrConfig.OcrType)
            {
                case OcrType.UmiOcr:
                    ocrScreen = UmiOcrScreen.GetUmiOcrScreen(logger, automateClassConfig.OcrConfig.UmiHttpPort.Value, automateClassConfig.OcrConfig.UmiOcrProgramFilePath);
                    break;
                case OcrType.WinOcr:
                    ocrScreen = WinOcrScreen.GetWinOcrScreen(logger);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(automateClassConfig),
                        automateClassConfig.OcrConfig.OcrType,
                        "不支持的 OCR 类型。");
            }
            getOptionFunctionConfig = automateClassConfig.GetOptionFunctionConfig;
            ocrConfig = automateClassConfig.OcrConfig;
            isVideoEndFunctionConfig = automateClassConfig.IsVideoEndFunctionConfig;
            runTaskTimer = false;
            remainingVideoCount = automateClassConfig.RemainingVideoCount;
            logger.Info(
                $"全自动网课初始化完成：OCR={automateClassConfig.OcrConfig.OcrType}，" +
                $"分辨率={automateClassConfig.Resolution.Width}x{automateClassConfig.Resolution.Height}，" +
                $"剩余视频数={remainingVideoCount}，" +
                $"选项定位方式={getOptionFunctionConfig.GetOptionFunctionType}，" +
                $"视频结尾判断={isVideoEndFunctionConfig.IsVideoEndFunctionType}。");
        }

        /// <summary>
        /// 检查线程是否可继续运行（非线程运行状态）
        /// </summary>
        public bool RunTaskTimer { get => runTaskTimer; }

        /// <summary>
        /// 按键/鼠标注入或目标窗口激活失败时触发，参数为可展示给用户的错误信息。
        /// </summary>
        public event Action<string> InputError;

        /// <summary>
        /// 日志记录器
        /// </summary>
        private Logger logger;
        /// <summary>
        /// 全自动网课配置信息
        /// </summary>
        private AutomateClassConfig config;
        /// <summary>
        /// 屏幕 OCR 识别器
        /// </summary>
        private IOcrScreen ocrScreen;
        /// <summary>
        /// 获取选项位置所需配置信息
        /// </summary>
        private GetOptionFunctionConfig getOptionFunctionConfig;
        /// <summary>
        /// OCR服务配置信息
        /// </summary>
        private OcrConfig ocrConfig;
        /// <summary>
        /// 判断是否为视频结尾所需配置信息
        /// </summary>
        private IsVideoEndFunctionConfig isVideoEndFunctionConfig;

        /// <summary>
        /// 检查线程
        /// </summary>
        private Thread taskTimer;
        /// <summary>
        /// 检查线程是否应继续运行
        /// </summary>
        private bool runTaskTimer;
        /// <summary>
        /// 剩余要观看的视频数量
        /// </summary>
        private int remainingVideoCount;
        /// <summary>
        /// 缓存的浏览器目标窗口句柄
        /// </summary>
        private IntPtr targetWindow = IntPtr.Zero;

        /// <summary>
        /// 单个视频允许播放的最大时长（毫秒）
        /// </summary>
        private const long playVideoTimeMax = 1 * 60 * 60 * 1000L;
        /// <summary>
        /// 选项字母表
        /// </summary>
        private const string ABCD = "ABCDEF";
        /// <summary>
        /// 匹配结束语时视为无意义、需要忽略的字符集合
        /// </summary>
        private const string nullCharsString = " \t,，.。、\r\n·丨|「";
        /// <summary>
        /// 匹配结束语时需要忽略的字符集合
        /// </summary>
        private static HashSet<char> nullChars = new HashSet<char>(nullCharsString);
        /// <summary>
        /// 窗口类型的识别优先级顺序
        /// </summary>
        private static List<WindowType> WindowTypeList = (new List<WindowType>() { WindowType.Question, WindowType.Tips, WindowType.Null }).OrderBy(t => t).ToList();
        /// <summary>
        /// 选项定位方式的尝试顺序
        /// </summary>
        private static List<GetOptionFunctionType> getOptionFunctionTypeList = (new List<GetOptionFunctionType>() { GetOptionFunctionType.CursorType, GetOptionFunctionType.Ocr }).OrderBy(t => t).ToList();
        /// <summary>
        /// 视频结尾判断方式的尝试顺序
        /// </summary>
        private static List<IsVideoEndFunctionType> isVideoEndFunctionTypeList = (new List<IsVideoEndFunctionType>() { IsVideoEndFunctionType.VideoTime, IsVideoEndFunctionType.VideoEndText, IsVideoEndFunctionType.Timeout }).OrderBy(t => t).ToList();
        private static Dictionary<char, char[]> optionAndOcrChars = new Dictionary<char, char[]>()
        {
            { 'A', new char[]{ 'A', 'R', '4' } },
            { 'B', new char[]{ 'B', '8'  } },
            { 'C', new char[]{ 'C', 'c', 'G' } },
            { 'D', new char[]{ 'D', '0', 'O', 'o', 'Q' } },
            { 'E', new char[]{ 'E' } },
            { 'F', new char[]{ 'F' } },
        };

        /// <summary>
        /// 运行检查线程
        /// </summary>
        public void Run()
        {
            if (!runTaskTimer)
            {
                if (taskTimer != null && taskTimer.IsAlive)
                {
                    logger.Info("上一次检查线程尚未结束，等待其退出。");
                }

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
                logger.Info("检查线程已启动。");
            }
            else
            {
                logger.Debug("检查线程已在运行，忽略重复启动请求。");
            }
        }
        /// <summary>
        /// 结束检查线程（该线程会在一次循环完成后结束）
        /// </summary>
        public void Stop()
        {
            if (runTaskTimer)
            {
                logger.Info("已请求停止检查线程，当前循环结束后退出。");
                runTaskTimer = false;
            }
            else
            {
                logger.Debug("检查线程未运行，忽略停止请求。");
            }
        }

        /// <summary>
        /// 检查线程
        /// </summary>
        private void TaskTimer()
        {
            Thread.Sleep(100);
            const int intervalMax = 12_000;
            const int intervalMin = 100;
            Stopwatch stopwatch = new Stopwatch();
            Stopwatch stopwatchPlayVideo = new Stopwatch();
            stopwatchPlayVideo.Start();

            logger.Info("检查线程开始运行，进入监视循环。");
            logger.Debug($"循环间隔范围：{intervalMin}~{intervalMax} 毫秒；视频播放超时上限：{playVideoTimeMax} 毫秒。");

            while (runTaskTimer)
            {
                try
                {
                    stopwatch.Restart();

                    logger.Debug($"视频已播放：{stopwatchPlayVideo.ElapsedMilliseconds} 毫秒。");
                    string text;
                    string[] lines;
                    CopySelectedText("读取题目", out text, out lines);
                    bool isQuestion, isDuoxuan, isAnswer, isComplete = false;
                    int startIndex, endIndex;
                    GetQuestion(text, lines, out isQuestion, out isDuoxuan, out isAnswer, out startIndex, out endIndex);
                    logger.Debug($"题目识别结果：isQuestion={isQuestion}，isDuoxuan={isDuoxuan}，isAnswer={isAnswer}，选项区间=[{startIndex},{endIndex}]。");

                    if (isQuestion && !isAnswer)
                    {
                        stopwatchPlayVideo.Stop();
                        logger.Info("检测到未完成的题目，暂停视频播放计时并开始解题。");
                        HashSet<char> allOptions = GetOptionSet(lines, startIndex, endIndex);

                        if (config.GetOptionFunctionConfig.GetOptionFunctionType == GetOptionFunctionType.All)
                        {
                            logger.Info("选项定位方式为「全部」，将依次尝试 OCR 与鼠标类型方式。");
                            foreach (GetOptionFunctionType getOptionFunctionType in getOptionFunctionTypeList)
                            {

                                isComplete = SolveQuestion(allOptions, isDuoxuan, getOptionFunctionType);
                                if (isComplete)
                                {
                                    break;
                                }
                            }
                        }
                        else
                        {
                            isComplete = SolveQuestion(allOptions, isDuoxuan, getOptionFunctionConfig.GetOptionFunctionType);
                        }
                        logger.Info(isComplete ? "本题解答成功，恢复视频播放计时。" : "本题本轮未能完成解答，恢复视频播放计时。");
                        stopwatchPlayVideo.Start();
                    }
                    else if (isAnswer)
                    {
                        stopwatchPlayVideo.Stop();
                        logger.Info("检测到已完成的题目，关闭答题窗口后继续播放视频。");
                        ExitQuestionAndPlayVideo();

                        CopySelectedText("检查提示窗口", out text, out lines);
                        WindowType windowType = GetWindowType(text, lines);
                        if (windowType == WindowType.Tips)
                        {
                            logger.Debug("关闭未作答提示窗口。");
                            SimulateLeftClick(config.Point_ExitTips);
                        }
                        stopwatchPlayVideo.Start();
                    }
                    else
                    {
                        #region 判断是否为视频结尾并尝试跳转
                        bool isVideoEnd;
                        bool isForceEnd = false;
                        IsVideoEndFunctionType detectedType = isVideoEndFunctionConfig.IsVideoEndFunctionType;
                        logger.Debug($"开始判断视频是否结束，已播放 {stopwatchPlayVideo.ElapsedMilliseconds} 毫秒，判断方式：{detectedType}。");
                        if (isVideoEndFunctionConfig.IsVideoEndFunctionType == IsVideoEndFunctionType.All)
                        {
                            isVideoEnd = false;
                            foreach (IsVideoEndFunctionType type in isVideoEndFunctionTypeList)
                            {
                                if (IsVideoEnd(type, stopwatchPlayVideo.ElapsedMilliseconds))
                                {
                                    isVideoEnd = true;
                                    detectedType = type;
                                    break;
                                }
                            }
                        }
                        else
                        {
                            isVideoEnd = IsVideoEnd(isVideoEndFunctionConfig.IsVideoEndFunctionType, stopwatchPlayVideo.ElapsedMilliseconds);
                        }

                        if (!isVideoEnd && stopwatchPlayVideo.ElapsedMilliseconds > playVideoTimeMax)
                        {
                            logger.Warn($"视频播放已超过上限 {playVideoTimeMax} 毫秒，强制跳转至下一个视频。");
                            isVideoEnd = true;
                            isForceEnd = true;
                        }

                        if (isVideoEnd)
                        {
                            logger.Info(isForceEnd
                                ? "视频已结束（超过播放上限，强制跳转）。"
                                : $"视频已结束（判断方式：{detectedType}）。");
                            if (remainingVideoCount >= 1)
                            {
                                remainingVideoCount--;
                                logger.Info($"播放下一个视频，剩余视频数：{remainingVideoCount}。");
                                SimulateLeftClick(config.Point_NextVideo, 2000);
                                SimulateLeftClick(config.Point_ExitQuestion, 100);
                                stopwatchPlayVideo.Restart();
                                logger.Debug("已重置视频播放计时。");
                            }
                            else
                            {
                                logger.Info("视频任务已完成，正在退出课堂。");
                                InputSimulator.SetMousePosition(config.Point_ExitVideo);
                                InputSimulator.SimulateLeftClick();
                                logger.Info("监视器正常退出");
                                return;
                            }
                        }
                        #endregion
                    }

                    stopwatch.Stop();
                    int intervalNow = intervalMax - Convert.ToInt32(stopwatch.ElapsedMilliseconds);
                    int sleepTime = intervalNow < intervalMin ? intervalMin : intervalNow;
                    logger.Debug($"本轮事件处理耗时：{stopwatch.ElapsedMilliseconds} 毫秒，休眠 {sleepTime} 毫秒后进入下一轮。");
                    Thread.Sleep(sleepTime);
                }
                catch (InputSimulationException ex)
                {
                    logger.Error($"按键或鼠标注入失败，3 秒后重试：{ex.Message}", ex);
                    RaiseInputError(ex.Message);
                    Thread.Sleep(3000);
                }
                catch (Exception ex)
                {
                    logger.Error("监视器发生未预期的异常，3 秒后重启本轮循环。", ex);
                    Thread.Sleep(3000);
                }
            }
            logger.Info("检查线程已结束，监视器正常退出。");
        }
        /// <summary>
        /// 获取选项位置
        /// </summary>
        /// <param name="allOptions">本题的全部选项字母</param>
        /// <param name="type">选项位置获取方式</param>
        /// <returns>候选的选项位置组合；未能确定选项位置时返回 <see langword="null"/></returns>
        /// <exception cref="ArgumentOutOfRangeException">当 <paramref name="type"/> 不是受支持的选项位置获取方式时抛出。</exception>
        private Point[][] GetOptionPointss(HashSet<char> allOptions, GetOptionFunctionType type)
        {
            int count = allOptions.Count;
            if (type == GetOptionFunctionType.Ocr)
            {
                logger.Info($"尝试使用 OCR 获取选项位置，选项：{string.Join("、", allOptions.OrderBy(c => c))}。");

                #region 对题目窗口截图并执行OCR
                logger.Debug($"OCR 点击区域：{getOptionFunctionConfig.Point_QuestionNull.Value}，OCR 识别区域：{getOptionFunctionConfig.Rectangle_OcrQuestion.Value}。");
                SimulateLeftClick(getOptionFunctionConfig.Point_QuestionNull.Value, 300);
                OcrScreenResult ocrScreenResult = ocrScreen.OcrScreen(getOptionFunctionConfig.Rectangle_OcrQuestion.Value);
                logger.Debug($"OCR 识别到 {ocrScreenResult.OcrWords.Length} 个文本块");
                Dictionary<char, List<(double confidence, Rectangle rectangle)>> optionAndConfidenceRectangles = new Dictionary<char, List<(double confidence, Rectangle rectangle)>>(count);
                foreach ((Rectangle rect, string text) word in ocrScreenResult.OcrWords)
                {
                    foreach (char c in allOptions)
                    {
                        int i = word.text.Length, j = optionAndOcrChars[c].Length;
                        bool isFind = false;
                        for (i = 0; i < word.text.Length; i++)
                        {
                            for (j = 0; j < optionAndOcrChars[c].Length; j++)
                            {
                                if (word.text[i] == optionAndOcrChars[c][j])
                                {
                                    isFind = true;
                                    break;
                                }
                            }
                            if (isFind) break;
                        }
                        if (isFind)
                        {
                            double confidence = (double)(word.text.Length - i) / word.text.Length;
                            confidence *= (double)(optionAndOcrChars[c].Length - j) / optionAndOcrChars[c].Length;
                            if (!optionAndConfidenceRectangles.ContainsKey(c))
                            {
                                optionAndConfidenceRectangles[c] = new List<(double confidence, Rectangle rectangle)>();
                            }
                            optionAndConfidenceRectangles[c].Add((confidence, word.rect));
                        }
                    }
                }
                foreach (char c in allOptions)
                {
                    int optionWordCount = 0;
                    if (optionAndConfidenceRectangles.ContainsKey(c))
                    {
                        optionWordCount = optionAndConfidenceRectangles[c]?.Count ?? 0;
                    }
                    logger.Debug($"选项 {c} 匹配到 {optionWordCount} 个候选文本区域。");
                }
                #endregion
                if (optionAndConfidenceRectangles.Count == count)
                {
                    return ExhaustiveGetOptionPointss(allOptions, optionAndConfidenceRectangles);
                }
                else
                {
                    logger.Error($"未能找到全部选项位置：期望 {count} 个选项，实际只识别到 {optionAndConfidenceRectangles.Count} 个。");
                    return null;
                }
            }
            else if (type == GetOptionFunctionType.CursorType)
            {
                logger.Info("尝试通过鼠标类型确定选项位置。");
                Point[] pointOptions = GetPoints(getOptionFunctionConfig.Rectangle_Option.Value);
                int x = (pointOptions[0].X + pointOptions[1].X) / 2;
                logger.Debug($"鼠标类型扫描区域：X={x}，Y 范围 [{pointOptions[0].Y},{pointOptions[1].Y}]。");
                bool InRegion(int i)
                {
                    InputSimulator.SetMousePosition(x, i);
                    Thread.Sleep(100);
                    CursorType cursorType = CursorHelper.GetCurrentCursorType();
                    logger.Debug($"位置 ({x},{i}) 的鼠标类型为 {CursorHelper.GetDisplayName(cursorType)}。");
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
                    logger.Warn($"未找到任何选项位置：鼠标在 Y=[{min},{max}] 范围内均未显示为手型光标。");
                    return null;
                }

                logger.Debug($"找到首个手型光标位置：Y={p}，开始二分查找有效区间。");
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

                logger.Info($"鼠标类型扫描完成：有效区间 Y=[{L},{R}]，选项数={count}。");
                int len = (R - L) / count;
                Point[] points = new Point[count];
                for (int i = 0; i < count; i++)
                {
                    points[i] = new Point(x, i * len + len / 2 + L);
                }

                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < points.Length; i++)
                {
                    sb.Append($"选项{ABCD[i]}的位置是：({points[i].X},{points[i].Y})；");
                }
                logger.Info(sb.ToString());

                return new Point[][] { points };
            }
            else if (type == GetOptionFunctionType.All)
                return GetOptionPointss(allOptions, GetOptionFunctionType.Ocr).Concat(GetOptionPointss(allOptions, GetOptionFunctionType.CursorType)).ToArray();
            else
                throw new ArgumentOutOfRangeException(nameof(type), type, "不支持的选项位置获取方式。");
        }
        private Point[][] ExhaustiveGetOptionPointss(HashSet<char> allOptions, Dictionary<char, List<(double confidence, Rectangle rectangle)>> optionAndConfidenceRectangles)
        {
            int count = allOptions.Count;

            #region 穷举选项位置组合
            List<(double confidence, Point[] points)> pointsAndConfidences = new List<(double confidence, Point[])>();
            int[] optionIndexs = new int[count + 1];
            while (optionIndexs[count] < 1)
            {
                Point[] points = new Point[count];
                double confidence = 1.0;
                bool legal = true;
                for (int i = 0; i < count; i++)
                {
                    confidence *= optionAndConfidenceRectangles[ABCD[i]][optionIndexs[i]].confidence;
                    Rectangle rect = optionAndConfidenceRectangles[ABCD[i]][optionIndexs[i]].rectangle;
                    points[i] = new Point(rect.X + rect.Width / 2, rect.Y + rect.Height / 2);
                }
                for (int i = 0; i + 1 < count; i++)
                {
                    if (points[i].Y >= points[i + 1].Y)
                    {
                        legal = true;
                        break;
                    }
                }
                if (legal) pointsAndConfidences.Add((confidence, points));

                //optionIndexs++
                optionIndexs[0]++;
                for (int i = 0; i < count; i++)
                {
                    if (optionIndexs[i] >= optionAndConfidenceRectangles[ABCD[i]].Count)
                    {
                        optionIndexs[i] = 0;
                        optionIndexs[i + 1]++;
                    }
                }
            }
            pointsAndConfidences.Sort((a, b) => b.confidence.CompareTo(a.confidence));
            #endregion

            logger.Info($"OCR 共生成 {pointsAndConfidences.Count} 组候选选项位置，最高置信度为 {pointsAndConfidences?.ElementAt(0).confidence ?? 0.0}");
            foreach (var pointsAndConfidence in pointsAndConfidences)
            {
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < pointsAndConfidence.points.Length; i++)
                {
                    sb.Append($"选项{ABCD[i]}的位置是：({pointsAndConfidence.points[i].X},{pointsAndConfidence.points[i].Y})；");
                }
                sb.Append($"置信度：{pointsAndConfidence.confidence}。");
                logger.Debug(sb.ToString());
            }

            return pointsAndConfidences.Select(t => t.points).ToArray();
        }
        /// <summary>
        /// 从指定行范围中扫描出全部选项字母
        /// </summary>
        /// <param name="lines">复制文本按行拆分后的内容</param>
        /// <param name="startIndex">扫描起始行索引</param>
        /// <param name="endIndex">扫描结束行索引</param>
        /// <returns>按顺序连续出现的选项字母集合</returns>
        /// <exception cref="InvalidOperationException">当选项字母不连续（缺少中间的某个选项）时抛出。</exception>
        private HashSet<char> GetOptionSet(string[] lines, int startIndex, int endIndex)
        {
            for (int funIndex = 0; funIndex < 3; funIndex++)
            {
                logger.Debug($"开始扫描选项字母，行范围：[{startIndex},{endIndex}]。");
                int nowOptionIndex = 0;
                HashSet<char> allOptions = new HashSet<char>(ABCD.Length);
                for (int i = startIndex; i <= endIndex && nowOptionIndex < ABCD.Length; i++)
                {
                    if (funIndex == 0)
                    {
                        string line = lines[i].TrimStart();
                        for (int j = 0; j < line.Length; j++)
                        {
                            if (line[j] == ABCD[nowOptionIndex] && j + 1 < line.Length && line[j + 1] == '.')
                            {
                                allOptions.Add(ABCD[nowOptionIndex]);
                                nowOptionIndex++;
                                break; //多个选项不在同一行
                            }
                        }
                    }
                    else if (funIndex == 1)
                    {
                        string line = lines[i].TrimStart();
                        for (int j = 0; j < line.Length; j++)
                        {
                            if (line[j] == ABCD[nowOptionIndex])
                            {
                                allOptions.Add(ABCD[nowOptionIndex]);
                                nowOptionIndex++;
                                break;
                            }
                        }
                    }
                    else if (funIndex == 2)
                    {
                        for (int j = 0; j < lines[i].Length; j++)
                        {
                            if (lines[i][j] == ABCD[nowOptionIndex])
                            {
                                allOptions.Add(ABCD[nowOptionIndex]);
                                nowOptionIndex++;
                                break;
                            }
                        }
                    }
                    else
                    {
                        throw new Exception("不支持的方法");
                    }
                }
                if (allOptions.Count >= 2)
                {
                    logger.Info($"选项数量：{allOptions.Count}，选项：{string.Join("、", allOptions.OrderBy(c => c))}。");
                    return allOptions;
                }
                else
                {
                    logger.Info($"选项数量：{allOptions.Count}，数量过低，使用新方案重试。");
                }
            }
            return new HashSet<char>();
        }
        /// <summary>
        /// 获取题目基本信息
        /// </summary>
        /// <param name="text">复制得到的完整文本</param>
        /// <param name="lines">复制文本按行拆分后的内容</param>
        /// <param name="isQuestion">是否检测到题目</param>
        /// <param name="isDuoxuan">是否为多选题</param>
        /// <param name="isAnswer">题目是否已完成（已显示正确答案）</param>
        /// <param name="startIndex">题目起始行索引；未检测到题目时为 -1</param>
        /// <param name="endIndex">选项区域结束行索引；未检测到时为 -1</param>
        private void GetQuestion(string text, string[] lines, out bool isQuestion, out bool isDuoxuan, out bool isAnswer, out int startIndex, out int endIndex)
        {
            isQuestion = false;
            isDuoxuan = false;
            isAnswer = false;
            startIndex = -1;
            endIndex = -1;

            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Contains("【单选题】") || lines[i].Contains("【判断题】"))
                {
                    isQuestion = true;
                    isDuoxuan = false;
                    startIndex = i;
                    logger.Info("发现单选/判断");
                }
                else if (lines[i].Contains("【多选题】"))
                {
                    isQuestion = true;
                    isDuoxuan = true;
                    startIndex = i;
                    logger.Info("发现多选");
                }
                if (lines[i].StartsWith("正确答案"))
                {
                    isAnswer = true;
                    logger.Warn("发现已完成的题目");
                }
                if (lines[i].Contains("关闭"))
                {
                    endIndex = i;
                    break;
                }
            }
            logger.Debug($"题目解析完成：isQuestion={isQuestion}，isDuoxuan={isDuoxuan}，isAnswer={isAnswer}，startIndex={startIndex}，endIndex={endIndex}。");
        }
        /// <summary>
        /// 获取当前窗口
        /// </summary>
        /// <param name="text">复制得到的完整文本</param>
        /// <param name="lines">复制文本按行拆分后的内容</param>
        /// <returns>识别到的当前窗口类型</returns>
        /// <exception cref="InvalidOperationException">当无法识别当前窗口类型时抛出。</exception>
        private WindowType GetWindowType(string text, string[] lines)
        {
            HashSet<WindowType> windowTypes = new HashSet<WindowType>() { WindowType.Null };
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Contains("【单选题】") || lines[i].Contains("【判断题】") || lines[i].Contains("【多选题】"))
                {
                    windowTypes.Add(WindowType.Question);
                    break;
                }
            }
            if (text.Contains("未做答的弹题不能关闭"))
                windowTypes.Add(WindowType.Tips);

            logger.Debug($"窗口类型候选：{string.Join("、", windowTypes)}。");
            foreach (WindowType windowType in WindowTypeList)
            {
                if (windowTypes.Contains(windowType))
                {
                    switch (windowType)
                    {
                        case WindowType.Question:
                            logger.Info("发现问题窗口");
                            break;
                        case WindowType.Tips:
                            logger.Info("发现提示窗口");
                            break;
                        case WindowType.Null:
                            logger.Info("未发现窗口");
                            break;
                        default:
                            throw new ArgumentOutOfRangeException(
                                nameof(windowType),
                                windowType,
                                "未知的窗口类型。");
                    }
                    return windowType;
                }
            }
            throw new InvalidOperationException("未能识别当前窗口类型。");
        }
        /// <summary>
        /// 在指定位置模拟鼠标左键单击，并等待指定时间
        /// </summary>
        /// <param name="point">单击位置</param>
        /// <param name="sleepTime">单击后等待的毫秒数</param>
        private void SimulateLeftClick(Point point, int sleepTime)
        {
            logger.Debug($"鼠标单击：({point.X},{point.Y})，随后等待 {sleepTime} 毫秒。");
            InputSimulator.SetMousePosition(point);
            InputSimulator.SimulateLeftClick();
            Thread.Sleep(sleepTime);
        }
        /// <summary>
        /// 在指定位置模拟鼠标左键单击（默认等待 800 毫秒）
        /// </summary>
        /// <param name="point">单击位置</param>
        private void SimulateLeftClick(Point point)
        {
            SimulateLeftClick(point, 800);
        }
        /// <summary>
        /// 依次单击全部给定位置
        /// </summary>
        /// <param name="points">各选项的位置</param>
        private void SimulateLeftClickOption(Point[] points)
        {
            foreach (Point point in points)
                SimulateLeftClick(point);
        }
        /// <summary>
        /// 单击指定选项
        /// </summary>
        /// <param name="points">各选项的位置</param>
        /// <param name="c">要单击的选项字母</param>
        private void SimulateLeftClickOption(Point[] points, char c)
        {
            logger.Debug($"鼠标单击选项：{c}，位置：({points[c - 'A'].X},{points[c - 'A'].Y})。");
            SimulateLeftClick(points[c - 'A']);
        }
        /// <summary>
        /// 输入默认选项（多选题全选，单选题/判断题选 A）
        /// </summary>
        /// <param name="points">各选项的位置</param>
        /// <param name="isDuoxuan">是否为多选题</param>
        private void SimulateLeftClickOptionDefault(Point[] points, bool isDuoxuan)
        {
            if (isDuoxuan)
            {
                foreach (Point point in points)
                {
                    SimulateLeftClick(point);
                }
                logger.Debug($"已输入多选的默认选项（全选）：{ABCD.Substring(0, points.Length)}。");
            }
            else
            {
                SimulateLeftClick(points[0]);
                logger.Debug("已输入单选/判断的默认选项：A。");
            }
        }
        /// <summary>
        /// 获取答案
        /// </summary>
        /// <param name="allOptions">本题的全部选项字母</param>
        /// <param name="lines">复制文本按行拆分后的内容</param>
        /// <returns>解析出的正确答案字母集合；未找到答案时为空集合</returns>
        private HashSet<char> GetAnswers(HashSet<char> allOptions, string[] lines)
        {
            logger.Debug("开始在复制内容中查找正确答案。");
            HashSet<char> answers = new HashSet<char>(allOptions.Count);
            foreach (string line in lines)
            {
                if (line.StartsWith("正确答案："))
                {
                    foreach (char c in line)
                    {
                        if (allOptions.Contains(c))
                        {
                            answers.Add(c);
                            logger.Debug($"解析到答案字母：{c}。");
                        }
                    }
                    break;
                }
            }
            if (answers.Count == 0)
            {
                logger.Debug("复制内容中未找到“正确答案：”行。");
            }
            else
            {
                logger.Info($"找到答案：{string.Join("、", answers.OrderBy(c => c))}。");
            }
            return answers;
        }
        /// <summary>
        /// 输入正确答案
        /// </summary>
        /// <param name="answers">正确答案字母集合</param>
        /// <param name="allOptions">本题的全部选项字母</param>
        /// <param name="points">各选项的位置</param>
        /// <param name="isDuoxuan">是否为多选题</param>
        private void InputAnswers(HashSet<char> answers, HashSet<char> allOptions, Point[] points, bool isDuoxuan)
        {
            logger.Info(
                $"开始输入答案：题型={(isDuoxuan ? "多选" : "单选/判断")}，" +
                $"答案={string.Join("、", answers.OrderBy(c => c))}，选项数={allOptions.Count}。");
            if (isDuoxuan)
            {
                foreach (char c in allOptions)
                {
                    if (!answers.Contains(c))
                    {
                        SimulateLeftClickOption(points, c);
                    }
                }
            }
            else
            {
                SimulateLeftClickOption(points, answers.Single());
            }
        }
        /// <summary>
        /// 解答当前题目：依次尝试各组候选选项位置，输入答案并确认答题窗口是否关闭
        /// </summary>
        /// <param name="allOptions">本题的全部选项字母</param>
        /// <param name="isDuoxuan">是否为多选题</param>
        /// <param name="getOptionFunctionType">选项位置获取方式</param>
        /// <returns>本题是否成功解答（答题窗口已关闭）</returns>
        private bool SolveQuestion(HashSet<char> allOptions, bool isDuoxuan, GetOptionFunctionType getOptionFunctionType)
        {
            logger.Info($"尝试解题：选项定位方式={getOptionFunctionType}，题型={(isDuoxuan ? "多选" : "单选/判断")}，选项数={allOptions.Count}。");
            bool isComplete = false;
            string text;
            string[] lines;
            Point[][] pointss = GetOptionPointss(allOptions, getOptionFunctionType);
            if (pointss is null)
            {
                logger.Error($"查询选项位置失败（方式={getOptionFunctionType}），跳过本次解题。");
                return false;
            }
            logger.Info($"共获得 {pointss.Length} 组候选选项位置，开始逐一尝试。");

            int attempt = 0;
            foreach (Point[] points in pointss)
            {
                attempt++;
                logger.Info($"尝试第 {attempt}/{pointss.Length} 组选项位置。");
                SimulateLeftClickOptionDefault(points, isDuoxuan);
                CopySelectedText("搜索答案", out text, out lines);
                HashSet<char> answers = GetAnswers(allOptions, lines);
                if (answers.Count == 0)
                {
                    logger.Warn($"第 {attempt} 组选项位置未找到答案，恢复默认选项后尝试下一组。");
                    SimulateLeftClickOptionDefault(points, isDuoxuan);
                    continue;
                }
                InputAnswers(answers, allOptions, points, isDuoxuan);
                SimulateLeftClick(config.Point_ExitQuestion, 1000);
                logger.Info($"第 {attempt} 组已输入答案，尝试关闭答题窗口。");
                CopySelectedText("检查提示窗口", out text, out lines);
                WindowType windowType = GetWindowType(text, lines);
                if (windowType == WindowType.Tips)
                {
                    logger.Info($"第 {attempt} 组：答题窗口未关闭，检测到提示窗口，关闭提示后重试。");
                    isComplete = false;
                    SimulateLeftClick(config.Point_ExitTips, 1000);
                    logger.Debug("已关闭提示窗口。");
                }
                else if (windowType == WindowType.Question)
                {
                    logger.Info($"第 {attempt} 组：答题窗口仍未关闭，继续尝试下一组。");
                    isComplete = false;
                }
                else
                {
                    logger.Info($"第 {attempt} 组：答题窗口已关闭，本题完成。");
                    isComplete = true;
                    SimulateLeftClick(config.Point_ExitQuestion, 100);
                    break;
                }
            }

            if (!isComplete)
            {
                logger.Warn("所有候选选项位置均已尝试，本题仍未完成。");
            }
            return isComplete;
        }
        /// <summary>
        /// 关闭答题窗口并恢复视频播放
        /// </summary>
        private void ExitQuestionAndPlayVideo()
        {
            logger.Debug("关闭答题窗口并恢复视频播放。");
            SimulateLeftClick(config.Point_ExitQuestion, 2000);
            SimulateLeftClick(config.Point_ExitQuestion, 100);
        }
        /// <summary>
        /// 判断视频是否已结束
        /// </summary>
        /// <param name="isVideoEndFunctionType">视频结尾判断方式</param>
        /// <param name="nowPlayVideoTime">当前视频已播放的毫秒数</param>
        /// <returns>视频是否已结束</returns>
        /// <exception cref="ArgumentOutOfRangeException">当 <paramref name="isVideoEndFunctionType"/> 不是受支持的视频结尾判断方式时抛出。</exception>
        private bool IsVideoEnd(IsVideoEndFunctionType isVideoEndFunctionType, long nowPlayVideoTime)
        {
            //#if DEBUG
            //            isVideoEndFunctionType = IsVideoEndFunctionType.Timeout;
            //#endif
            if (isVideoEndFunctionType == IsVideoEndFunctionType.VideoEndText)
            {
                logger.Debug($"尝试使用结束语判断视频结尾，共 {isVideoEndFunctionConfig.Rectangles_OcrVideoEndText.Length} 个结束语区域。");
                for (int i = 0; i < isVideoEndFunctionConfig.Rectangles_OcrVideoEndText.Length; i++)
                {
                    OcrScreenResult ocrScreenResult = ocrScreen.OcrScreen(isVideoEndFunctionConfig.Rectangles_OcrVideoEndText[i]);
                    double similarity = ByCharCount(ocrScreenResult.Text, isVideoEndFunctionConfig.VideoEndTexts[i]);
                    logger.Debug($"结束语区域 {i + 1}/{isVideoEndFunctionConfig.Rectangles_OcrVideoEndText.Length}：相似度={similarity:P1}");
                    if (similarity >= 0.8)
                    {
                        logger.Info($"结束语匹配成功（区域 {i + 1}，相似度 {similarity:P1}）。");
                        return true;
                    }
                }
            }
            else if (isVideoEndFunctionType == IsVideoEndFunctionType.VideoTime)
            {
                logger.Debug("尝试使用 OCR 视频播放时长判断视频结尾。");
                {
                    int x = config.Point_ExitQuestion.X;
                    int y = config.Point_ExitQuestion.Y;
                    int w = config.Resolution.Width / 100 + 1;
                    int h = config.Resolution.Height / 100 + 1;
                    int l = x - w < 0 ? x : x - w;
                    int r = x + w > config.Resolution.Width ? x : x + w;
                    int t = y - h < 0 ? y : y - h;
                    int b = y + h > config.Resolution.Height ? y : y + h;
                    Random random = new Random();
                    for (int i = 0; i < 5; i++)
                    {
                        InputSimulator.SetMousePosition(random.Next(l, r + 1), random.Next(t, b + 1));
                    }
                    Thread.Sleep(800);
                }
                OcrScreenResult ocrScreenResult = ocrScreen.OcrScreen(isVideoEndFunctionConfig.Rectangle_OcrVideoTime.Value);
                int[] numbers = ocrScreenResult.Text.Split("/\\: \t\r\n／＼：".ToArray(), StringSplitOptions.RemoveEmptyEntries).Select(s => Convert.ToInt32(s)).ToArray();
                if (numbers.Length == 6)
                {
                    logger.Info($"当前视频播放进度：{numbers[0]}:{numbers[1]}:{numbers[2]} / {numbers[3]}:{numbers[4]}:{numbers[5]}");
                    for (int i = 0; i < 3; i++)
                    {
                        if (numbers[i] != numbers[i + 3])
                        {
                            logger.Debug($"视频进度尚未到达结尾：当前 [{numbers[0]}:{numbers[1]}:{numbers[2]}]，总时长 [{numbers[3]}:{numbers[4]}:{numbers[5]}]。");
                            return false;
                        }
                    }
                    logger.Info("视频播放进度已与总时长一致，判定视频结束。");
                    return true;
                }
                else
                {
                    logger.Warn($"视频时长 OCR 结果无法解析出 6 个数字，实际得到 {numbers.Length} 个，原始文本：{ocrScreenResult.Text}");
                }
            }
            else if (isVideoEndFunctionType == IsVideoEndFunctionType.Timeout)
            {
                logger.Info("尝试使用视频是否超时判断视频结尾");
                string text;
                string[] lines;
                CopySelectedText("获取视频最大可能持续时间", out text, out lines);

                string className = null;
                for (int i = 0; i < lines.Length; i++)
                {
                    if (lines[i] == "消息中心")
                    {
                        className = lines[i + 1].Substring(1 + lines[i + 1].LastIndexOf('、'));
                        break;
                    }
                }

                long videoTimeMax;
                long GetVideoTimeMax()
                {
                    List<long> videoTimes = new List<long>();
                    for (int i = 0; i < lines.Length; i++)
                    {
                        long time;
                        bool isVideoTime = ToVideoTime(lines[i], out time);
                        if (isVideoTime)
                        {
                            videoTimes.Add(time);
                        }
                    }
                    if (videoTimes.Count == 0)
                        videoTimes.Add(playVideoTimeMax - 1000L);
                    return videoTimes.Max();
                }
                if (string.IsNullOrWhiteSpace(className))
                {
                    logger.Debug("未找到「消息中心」中的课程名称，使用候选项中的最大时长。");
                    videoTimeMax = GetVideoTimeMax();
                }
                else
                {
                    logger.Info($"当前课程名称：{className}");
                    videoTimeMax = -1;
                    for (int i = 0; i < lines.Length; i++)
                    {
                        if (lines[i] == className)
                        {
                            for (int j = 1; j <= 3; j++)
                            {
                                long time;
                                bool isVideoTime = ToVideoTime(lines[i + j], out time);
                                if (isVideoTime)
                                {
                                    logger.Info($"找到课程视频 {className} 持续播放毫秒数，值为 {time}");
                                    videoTimeMax = time;
                                    break;
                                }
                            }
                            break;
                        }
                    }
                    if (videoTimeMax == -1)
                    {
                        logger.Debug($"未找到课程「{className}」的时长，回退到候选项中的最大时长。");
                        videoTimeMax = GetVideoTimeMax();
                    }
                }

                logger.Info($"推测当前视频至多持续 {videoTimeMax} 毫秒（超时阈值 {videoTimeMax + 1000L} 毫秒），当前已播放 {nowPlayVideoTime} 毫秒。");
                if (nowPlayVideoTime > videoTimeMax + 1000L)
                {
                    logger.Info("当前播放时长已超过推测上限，判定视频结束。");
                    return true;
                }
                else
                {
                    logger.Debug("当前播放时长未超过推测上限，继续播放。");
                }
            }
            else
            {
                throw new ArgumentOutOfRangeException(
                    nameof(isVideoEndFunctionType),
                    isVideoEndFunctionType,
                    "不支持的视频结尾判断方式。");
            }

            return false;
        }

        /// <summary>
        /// 按字符出现次数计算相似度（忽略顺序，考虑重复字符）
        /// </summary>
        /// <param name="s1">要比较的第一个字符串</param>
        /// <param name="s2">要比较的第二个字符串</param>
        /// <param name="ignoreCase">是否忽略大小写</param>
        /// <returns>相似度，取值范围为 0.0 到 1.0；两个字符串均为空时返回 1.0</returns>
        private static double ByCharCount(string s1, string s2, bool ignoreCase = false)
        {
            s1 = new string(s1?.Where(c => !nullChars.Contains(c))?.ToArray() ?? new char[0]);
            s2 = new string(s2?.Where(c => !nullChars.Contains(c))?.ToArray() ?? new char[0]);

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
        /// 获取矩形区域左上角与右下角两个坐标点
        /// </summary>
        /// <param name="rectangle">矩形区域</param>
        /// <returns>包含左上角与右下角坐标的数组</returns>
        private static Point[] GetPoints(Rectangle rectangle)
        {
            return new Point[2]
            {
                rectangle.Location,
                new Point(rectangle.Right,rectangle.Bottom),
            };
        }
        /// <summary>
        /// 尝试把形如 <c>HH:MM:SS</c> 的时间文本解析为毫秒数
        /// </summary>
        /// <param name="line">待解析的文本行</param>
        /// <param name="time">解析成功时返回对应的毫秒数；失败时为 0</param>
        /// <returns>是否解析成功</returns>
        private static bool ToVideoTime(string line, out long time)
        {
            string[] tokens = line.Split(new char[] { ':', '：' }, StringSplitOptions.RemoveEmptyEntries);
            bool isVideoTime;
            time = 0;
            if (tokens.Length == 3 && tokens.All(k => k.Length == 2))
            {
                isVideoTime = true;
                for (int j = 0; j < 3; j++)
                {
                    long n;
                    try
                    {
                        n = Convert.ToInt64(tokens[j]);
                        for (int k = 0; k < 2 - j; k++)
                        {
                            n *= 60;
                        }
                        time += n;
                    }
                    catch
                    {
                        isVideoTime = false;
                        break;
                    }
                }
                time *= 1000;
            }
            else
            {
                isVideoTime = false;
            }
            return isVideoTime;
        }

        /// <summary>
        /// 触发 <see cref="InputError"/> 事件，把输入错误通知给界面
        /// </summary>
        /// <param name="message">可展示给用户的错误信息</param>
        private void RaiseInputError(string message)
        {
            Action<string> handler = InputError;
            if (handler == null)
            {
                logger.Debug("未注册 InputError 事件，跳过输入错误通知。");
                return;
            }

            logger.Debug($"向界面通知输入错误：{message}");
            try
            {
                handler(message);
            }
            catch (Exception ex)
            {
                logger.Error($"通知界面输入错误失败：{message}", ex);
            }
        }
        /// <summary>
        /// 确保浏览器目标窗口存在并处于前台。若当前前台不是目标窗口，会尝试激活它。
        /// </summary>
        /// <exception cref="InputSimulationException">当未找到可操作的浏览器窗口，或无法把目标窗口切换到前台时抛出。</exception>
        private void EnsureTargetForeground()
        {
            if (targetWindow != IntPtr.Zero && !InputSimulator.IsWindowHandleValid(targetWindow))
            {
                logger.Warn("目标窗口已关闭，重新查找浏览器窗口。");
                targetWindow = IntPtr.Zero;
            }

            if (targetWindow == IntPtr.Zero)
            {
                logger.Debug("尚未缓存目标窗口，开始查找浏览器窗口。");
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

                logger.Debug($"已将目标窗口切换到前台：{InputSimulator.DescribeWindow(targetWindow)}。");
                Thread.Sleep(150);
            }
        }
        /// <summary>
        /// 向当前前台浏览器发送 Ctrl+A、Ctrl+C，并通过剪贴板序列号确认复制确实生效。
        /// </summary>
        /// <param name="stage">当前操作阶段名称，用于日志与错误信息</param>
        /// <returns>从剪贴板读取到的纯文本</returns>
        /// <exception cref="InputSimulationException">当无法激活目标窗口、按键注入失败、复制未生效或读取剪贴板失败时抛出。</exception>
        private string CopySelectedText(string stage)
        {
            EnsureTargetForeground();

            uint sequence = ClipboardHelper.GetSequenceNumber();

            logger.Debug($"正在向目标窗口发送 Ctrl+A/C（{stage}）。");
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

            try
            {
                string clipboardText = ClipboardHelper.GetClipboardPlainText();
                logger.Debug($"复制成功（{stage}）：{clipboardText.Length} 个字符。");
                return clipboardText;
            }
            catch (Exception ex)
            {
                throw new InputSimulationException("读取剪贴板失败：" + ex.Message, ex);
            }
        }
        /// <summary>
        /// 复制当前页面选中文本，并同时按行拆分结果
        /// </summary>
        /// <param name="stage">当前操作阶段名称，用于日志与错误信息</param>
        /// <param name="text">复制得到的完整文本</param>
        /// <param name="lines">复制文本按行拆分后的内容（已去除空行）</param>
        /// <exception cref="InputSimulationException">当无法激活目标窗口、按键注入失败、复制未生效或读取剪贴板失败时抛出。</exception>
        private void CopySelectedText(string stage, out string text, out string[] lines)
        {
            text = CopySelectedText(stage);
            logger.Debug($"{stage}：已获取复制文本，共 {text.Length} 个字符，开始按行解析。");
            lines = text.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        }

        /// <summary>
        /// 监视器识别到的窗口类型
        /// </summary>
        private enum WindowType
        {
            /// <summary>
            /// 答题窗口
            /// </summary>
            Question = 10,
            /// <summary>
            /// 提示窗口
            /// </summary>
            Tips = 0,
            /// <summary>
            /// 未发现窗口
            /// </summary>
            Null = 100,
        }
    }
}
