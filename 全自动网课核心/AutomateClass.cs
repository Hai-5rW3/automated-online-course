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
using Windows.UI.Text;
using Windows.UI.Xaml.Media.Animation;
using 全自动网课核心;
using static System.Net.Mime.MediaTypeNames;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.TaskbarClock;

namespace 全自动网课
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
        /// <exception cref="ArgumentNullException"></exception>
        public AutomateClass(Logger logger, AutomateClassConfig automateClassConfig)
        {
            if (logger is null)
                throw new ArgumentNullException(nameof(logger));
            if (automateClassConfig is null)
                throw new ArgumentNullException(nameof(automateClassConfig));

            this.logger = logger;
            this.config = automateClassConfig;
            switch (automateClassConfig.OcrConfig.OcrType)
            {
                case OcrType.UmiOcr:
                    ocrScreen = UmiOcrScreen.GetUmiOcrScreen(logger, automateClassConfig.OcrConfig.UmiHttpPort.Value, automateClassConfig.OcrConfig.UmiOcrProgramFilePath);
                    break;
                case OcrType.WinOcr:
                    ocrScreen = WinOcrScreen.GetWinOcrScreen(logger);
                    break;
                default:
                    throw new Exception();
            }
            getOptionFunctionConfig = automateClassConfig.GetOptionFunctionConfig;
            ocrConfig = automateClassConfig.OcrConfig;
            isVideoEndFunctionConfig = automateClassConfig.IsVideoEndFunctionConfig;
            runTaskTimer = false;
            remainingVideoCount = automateClassConfig.RemainingVideoCount;
        }

        /// <summary>
        /// 检查线程是否可继续运行（非线程运行状态）
        /// </summary>
        public bool RunTaskTimer { get => runTaskTimer; }

        /// <summary>
        /// 按键/鼠标注入或目标窗口激活失败时触发，参数为可展示给用户的错误信息。
        /// </summary>
        public event Action<string> InputError;

        private Logger logger;
        private AutomateClassConfig config;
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

        private Thread taskTimer;
        private bool runTaskTimer;
        private int remainingVideoCount;
        private IntPtr targetWindow = IntPtr.Zero;

        private const long playVideoTimeMax = 1 * 60 * 60 * 1000L;
        private const string ABCD = "ABCD";
        private const string nullCharsString = " \t,，.。、\r\n·丨|「";
        private static HashSet<char> nullChars = new HashSet<char>(nullCharsString);
        private static List<WindowType> WindowTypeList = (new List<WindowType>() { WindowType.Question, WindowType.Tips, WindowType.Null }).OrderBy(t => t).ToList();
        private static List<GetOptionFunctionType> getOptionFunctionTypeList = (new List<GetOptionFunctionType>() { GetOptionFunctionType.CursorType, GetOptionFunctionType.Ocr }).OrderBy(t => t).ToList();
        private static List<IsVideoEndFunctionType> isVideoEndFunctionTypeList = (new List<IsVideoEndFunctionType>() { IsVideoEndFunctionType.VideoTime, IsVideoEndFunctionType.VideoEndText, IsVideoEndFunctionType.Timeout }).OrderBy(t => t).ToList();

        /// <summary>
        /// 运行检查线程
        /// </summary>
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
        /// <summary>
        /// 结束检查线程（该线程会在一次循环完成后结束）
        /// </summary>
        public void Stop()
        {
            if (runTaskTimer)
            {
                runTaskTimer = false;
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

            while (runTaskTimer)
            {
                try
                {
                    stopwatch.Restart();

                    logger.Info($"视频播放进度计时器：{stopwatchPlayVideo.Elapsed}");
                    string text;
                    string[] lines;
                    CopySelectedText("读取题目", out text, out lines);
                    bool isQuestion, isDuoxuan, isAnswer, isComplete = false;
                    int startIndex, endIndex;
                    GetQuestion(text, lines, out isQuestion, out isDuoxuan, out isAnswer, out startIndex, out endIndex);

                    if (isQuestion && !isAnswer)
                    {
                        HashSet<char> allOptions = GetOptionSet(lines, startIndex, endIndex);

                        if (config.GetOptionFunctionConfig.GetOptionFunctionType == GetOptionFunctionType.All)
                        {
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
                    }
                    else if (isAnswer)
                    {
                        ExitQuestionAndPlayVideo();

                        CopySelectedText("检查提示窗口", out text, out lines);
                        WindowType windowType = GetWindowType(text, lines);
                        if (windowType == WindowType.Tips)
                        {
                            SimulateLeftClick(config.Point_ExitTips);
                        }
                    }
                    else
                    {
                        #region 判断是否为视频结尾并尝试跳转
                        bool isVideoEnd;
                        if (isVideoEndFunctionConfig.IsVideoEndFunctionType == IsVideoEndFunctionType.All)
                        {
                            isVideoEnd = false;
                            foreach (IsVideoEndFunctionType type in isVideoEndFunctionTypeList)
                            {
                                if (IsVideoEnd(type, stopwatchPlayVideo.ElapsedMilliseconds))
                                {
                                    isVideoEnd = true;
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
                            logger.Warn("视频播放超时，强制跳转至下一个视频");
                            isVideoEnd = true;
                        }

                        if (isVideoEnd)
                        {
                            logger.Info("视频已结束");
                            if (remainingVideoCount >= 1)
                            {
                                remainingVideoCount--;
                                logger.Info("播放下一个视频");
                                SimulateLeftClick(config.Point_NextVideo, 2000);
                                SimulateLeftClick(config.Point_ExitQuestion, 100);
                                stopwatchPlayVideo.Restart();
                            }
                            else
                            {
                                logger.Info("视频任务已完成");
                                InputSimulator.SetMousePosition(config.Point_ExitVideo);
                                InputSimulator.SimulateLeftClick();
                                logger.Info("监视器正常退出");
                                return;
                            }
                        }
                        #endregion
                    }

                    stopwatch.Stop();
                    logger.Info($"事件处理耗时：{stopwatch.Elapsed}");
                    int intervalNow = intervalMax - Convert.ToInt32(stopwatch.ElapsedMilliseconds);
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
        /// <summary>
        /// 获取选项位置
        /// </summary>
        private Point[][] GetOptionPointss(HashSet<char> allOptions, GetOptionFunctionType type)
        {
            int count = allOptions.Count;
            if (type == GetOptionFunctionType.Ocr)
            {
                logger.Info("尝试使用OCR获取选项位置");

                #region 对题目窗口截图并执行OCR
                InputSimulator.SetMousePosition(getOptionFunctionConfig.Point_QuestionNull.Value);
                InputSimulator.SimulateLeftClick();
                Thread.Sleep(300);
                OcrScreenResult ocrScreenResult = ocrScreen.OcrScreen(getOptionFunctionConfig.Rectangle_OcrQuestion.Value);
                logger.Info($"OCR成功，结果为：{ocrScreenResult.Text.Replace('\r', ' ').Replace('\n', ' ')}");
                Dictionary<char, List<Rectangle>> optionAndRectangles = new Dictionary<char, List<Rectangle>>(count);
                foreach (var word in ocrScreenResult.OcrWords)
                {
                    foreach (char c in allOptions)
                    {
                        if (word.text.Contains(c))
                        {
                            if (!optionAndRectangles.ContainsKey(c))
                            {
                                optionAndRectangles[c] = new List<Rectangle>();
                            }
                            optionAndRectangles[c].Add(word.rect);
                            break;
                        }
                    }
                }
                #endregion

                #region 确定选项位置
                List<Point[]> pointss = new List<Point[]>();
                int[] optionIndexs = new int[count + 1];
                if (optionAndRectangles.Count == count)
                {
                    while (optionIndexs[count] >= 1)
                    {
                        Point[] points = new Point[count];
                        foreach (char c in allOptions)
                        {
                            int Compare(Rectangle r1, Rectangle r2)
                            {
                                if (r1.Y < r2.Y)
                                    return -1;
                                else if (r1.Y == r2.Y)
                                    return 0;
                                else
                                    return 1;
                            }
                            optionAndRectangles[c].Sort(Compare);

                            Rectangle rect = optionAndRectangles[c][optionIndexs[c - 'A']];
                            points[c - 'A'] = new Point(rect.X + rect.Width / 2, rect.Y + rect.Height / 2);
                        }
                        pointss.Add(points);

                        //optionIndexs++
                        optionIndexs[0]++;
                        for (int i = 0; i < count; i++)
                        {
                            if (optionIndexs[i] >= optionAndRectangles[ABCD[i]].Count)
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

                foreach (Point[] points in pointss)
                {
                    StringBuilder sb = new StringBuilder();
                    for (int i = 0; i < points.Length; i++)
                    {
                        sb.Append($"选项{ABCD[i]}的位置是：({points[i].X},{points[i].Y})；");
                    }
                    logger.Info(sb.ToString());
                }

                return pointss.ToArray();
            }
            else if (type == GetOptionFunctionType.CursorType)
            {
                logger.Info("尝试通过鼠标类型确定位置");
                Point[] pointOptions = GetPoints(getOptionFunctionConfig.Rectangle_Option.Value);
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
                throw new Exception();
        }
        private HashSet<char> GetOptionSet(string[] lines, int startIndex, int endIndex)
        {
            HashSet<char> allOptions = new HashSet<char>(4);
            for (int i = startIndex; i <= endIndex; i++)
            {
                for (int j = 0; j < lines[i].Length; j++)
                {
                    if ('A' <= lines[i][j] && lines[i][j] <= 'D')
                    {
                        allOptions.Add(lines[i][j]);
                    }
                }
            }
            for (int i = 0; i < allOptions.Count; i++)
            {
                if (!allOptions.Contains(ABCD[i]))
                {
                    throw new Exception();
                }
            }
            logger.Info($"选项数量：{allOptions.Count}");
            return allOptions;
        }
        /// <summary>
        /// 获取题目基本信息
        /// </summary>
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
        }
        /// <summary>
        /// 获取当前窗口
        /// </summary>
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
                            throw new Exception();
                    }
                    return windowType;
                }
            }
            throw new Exception();
        }
        private void SimulateLeftClick(Point point, int sleepTime)
        {
            InputSimulator.SetMousePosition(point);
            InputSimulator.SimulateLeftClick();
            logger.Info($"鼠标单击：({point.X},{point.Y})");
            Thread.Sleep(sleepTime);
        }
        private void SimulateLeftClick(Point point)
        {
            SimulateLeftClick(point, 800);
        }
        private void SimulateLeftClickOption(Point[] points)
        {
            foreach (Point point in points)
                SimulateLeftClick(point);
        }
        private void SimulateLeftClickOption(Point[] points, char c)
        {
            logger.Info($"鼠标单击选项：{c}");
            SimulateLeftClick(points[c - 'A']);
        }
        private void SimulateLeftClickOptionDefault(Point[] points, bool isDuoxuan)
        {
            if (isDuoxuan)
            {
                foreach (Point point in points)
                {
                    SimulateLeftClickOption(points);
                }
                logger.Info($"输入多选的默认选项（全选）：{ABCD.Substring(0, points.Length)}");
            }
            else
            {
                SimulateLeftClick(points[0]);
                logger.Info("输入单选/判断的默认选项：A");
            }
        }
        /// <summary>
        /// 获取答案
        /// </summary>
        private HashSet<char> GetAnswers(string text, string[] lines)
        {
            HashSet<char> answers = new HashSet<char>(4);
            foreach (string line in lines)
            {
                if (line.StartsWith("正确答案："))
                {
                    foreach (char c in line)
                    {
                        if ('A' <= c && c <= 'D')
                        {
                            answers.Add(c);
                            logger.Info($"找到答案 {c}");
                        }
                    }
                    break;
                }
            }
            return answers;
        }
        /// <summary>
        /// 输入正确答案
        /// </summary>
        private void InputAnswers(HashSet<char> answers, HashSet<char> allOptions, Point[] points, bool isDuoxuan)
        {
            logger.Info("输入正确答案");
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
        private bool SolveQuestion(HashSet<char> allOptions, bool isDuoxuan, GetOptionFunctionType getOptionFunctionType)
        {
            logger.Info("尝试解题");
            bool isComplete = false;
            string text;
            string[] lines;
            Point[][] pointss = GetOptionPointss(allOptions, getOptionFunctionType);
            if (pointss is null)
            {
                logger.Error("查询选项位置失败");
                return false;
            }

            foreach (Point[] points in pointss)
            {
                SimulateLeftClickOptionDefault(points, isDuoxuan);
                CopySelectedText("搜索答案", out text, out lines);
                HashSet<char> answers = GetAnswers(text, lines);
                InputAnswers(answers, allOptions, points, isDuoxuan);
                SimulateLeftClick(config.Point_ExitQuestion, 1000);
                logger.Info("尝试关闭答题窗口");
                CopySelectedText("检查提示窗口", out text, out lines);
                WindowType windowType = GetWindowType(text, lines);
                if (windowType == WindowType.Tips)
                {
                    logger.Info("答题窗口未关闭");
                    isComplete = false;
                    SimulateLeftClick(config.Point_ExitTips, 1000);
                    logger.Info("关闭提示窗口");
                }
                else if (windowType == WindowType.Question)
                {
                    logger.Info("答题窗口未关闭");
                    isComplete = false;
                }
                else
                {
                    logger.Info("答题窗口已关闭");
                    isComplete = true;
                    SimulateLeftClick(config.Point_ExitQuestion, 100);
                    break;
                }
            }

            return isComplete;
        }
        private void ExitQuestionAndPlayVideo()
        {
            SimulateLeftClick(config.Point_ExitQuestion, 2000);
            SimulateLeftClick(config.Point_ExitQuestion, 100);
        }
        private bool IsVideoEnd(IsVideoEndFunctionType isVideoEndFunctionType, long nowPlayVideoTime)
        {
            //#if DEBUG
            //            isVideoEndFunctionType = IsVideoEndFunctionType.Timeout;
            //#endif
            if (isVideoEndFunctionType == IsVideoEndFunctionType.VideoEndText)
            {
                logger.Info("尝试使用结束语判断视频结尾");
                for (int i = 0; i < isVideoEndFunctionConfig.Rectangles_OcrVideoEndText.Length; i++)
                {
                    OcrScreenResult ocrScreenResult = ocrScreen.OcrScreen(isVideoEndFunctionConfig.Rectangles_OcrVideoEndText[i]);
                    if (ByCharCount(ocrScreenResult.Text, isVideoEndFunctionConfig.VideoEndTexts[i]) >= 0.8)
                    {
                        return true;
                    }
                }
            }
            else if (isVideoEndFunctionType == IsVideoEndFunctionType.VideoTime)
            {
                logger.Info("尝试使用OCR视频播放时长判断视频结尾");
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
                            return false;
                        }
                    }
                    return true;
                }
                else
                {
                    logger.Warn("尝试使用OCR视频播放时长判断视频结尾，失败");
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
                        videoTimeMax = GetVideoTimeMax();
                    }
                }

                logger.Info($"推测当前视频至多持续毫秒数为：{videoTimeMax}");
                if (nowPlayVideoTime > videoTimeMax + 1000L)
                {
                    return true;
                }
            }
            else
            {
                throw new Exception();
            }

            return false;
        }

        /// <summary>
        /// 按字符出现次数计算相似度（忽略顺序，考虑重复字符）
        /// </summary>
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
        private static Point[] GetPoints(Rectangle rectangle)
        {
            return new Point[2]
            {
                rectangle.Location,
                new Point(rectangle.Right,rectangle.Bottom),
            };
        }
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
        private void CopySelectedText(string stage, out string text, out string[] lines)
        {
            text = CopySelectedText(stage);
            lines = text.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        }

        private enum WindowType
        {
            Question = 10,
            Tips = 0,
            Null = 100,
        }
    }
}
