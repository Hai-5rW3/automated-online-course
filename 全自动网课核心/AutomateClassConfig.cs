using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace 全自动网课核心
{
    /// <summary>
    /// 全自动网课配置信息
    /// </summary>
    public class AutomateClassConfig
    {
        /// <summary>
        /// 初始化 <see cref="AutomateClassConfig"/> 的新实例
        /// </summary>
        public AutomateClassConfig()
        {
            ID = Guid.NewGuid().ToString();
            RemainingVideoCount = 1000;
        }

        /// <summary>
        /// 配置ID
        /// </summary>
        public string ID;
        /// <summary>
        /// 课程名称
        /// </summary>
        public string ClassName;
        /// <summary>
        /// 多个配置的集合的名称
        /// </summary>
        public string SetName;
        /// <summary>
        /// 剩余要观看的视频数量
        /// </summary>
        public int RemainingVideoCount;
        /// <summary>
        /// 下一视频按钮
        /// </summary>
        public Point Point_NextVideo;
        /// <summary>
        /// 关闭答题窗口按钮
        /// </summary>
        public Point Point_ExitQuestion;
        /// <summary>
        /// 关闭提示窗口按钮
        /// </summary>
        public Point Point_ExitTips;
        /// <summary>
        /// 关闭视频按钮（退出课堂）
        /// </summary>
        public Point Point_ExitVideo;
        /// <summary>
        /// 获取选项位置所需配置信息
        /// </summary>
        public GetOptionFunctionConfig GetOptionFunctionConfig;
        /// <summary>
        /// OCR服务配置信息
        /// </summary>
        public OcrConfig OcrConfig;
        /// <summary>
        /// 判断是否为视频结尾所需配置信息
        /// </summary>
        public IsVideoEndFunctionConfig IsVideoEndFunctionConfig;
        /// <summary>
        /// 屏幕分辨率
        /// </summary>
        public Resolution Resolution;

        /// <summary>
        /// 对当前配置执行基本的合法性检查
        /// </summary>
        /// <returns>是否合法</returns>
        public bool IsLegal()
        {
            return ID != null &&
                ClassName != null &&
                SetName != null &&
                GetOptionFunctionConfig.IsLegal() &&
                OcrConfig.IsLegal() &&
                IsVideoEndFunctionConfig.IsLegal() &&
                Resolution.IsLegal();
        }
    }

    /// <summary>
    /// 获取选项位置所需配置信息
    /// </summary>
    public struct GetOptionFunctionConfig
    {
        /// <summary>
        /// OCR识别确定选项位置，并提供所需配置
        /// </summary>
        /// <param name="point_QuestionNull">答题窗口空白区域</param>
        /// <param name="rectangle_OcrQuestion">答题窗口区域</param>
        public GetOptionFunctionConfig(Point point_QuestionNull, Rectangle rectangle_OcrQuestion)
        {
            GetOptionFunctionType = GetOptionFunctionType.Ocr;
            Point_QuestionNull = point_QuestionNull;
            Rectangle_OcrQuestion = rectangle_OcrQuestion;
            Rectangle_Option = new Rectangle();
        }
        /// <summary>
        /// 通过鼠标类型判断，并提供所需配置
        /// </summary>
        /// <param name="rectangle_Option">选项所在区域</param>
        public GetOptionFunctionConfig(Rectangle rectangle_Option) : this()
        {
            GetOptionFunctionType = GetOptionFunctionType.CursorType;
            Point_QuestionNull = new Point();
            Rectangle_OcrQuestion = new Rectangle();
            Rectangle_Option = rectangle_Option;
        }

        /// <summary>
        /// 获取选项位置的方法
        /// </summary>
        public GetOptionFunctionType GetOptionFunctionType;
        /// <summary>
        /// 答题窗口空白区域
        /// </summary>
        public Point? Point_QuestionNull;
        /// <summary>
        /// 答题窗口区域
        /// </summary>
        public Rectangle? Rectangle_OcrQuestion;
        /// <summary>
        /// 选项所在区域
        /// </summary>
        public Rectangle? Rectangle_Option;

        /// <summary>
        /// 对当前配置执行基本的合法性检查
        /// </summary>
        /// <returns>是否合法</returns>
        /// <exception cref="Exception"></exception>
        public bool IsLegal()
        {
            switch (GetOptionFunctionType)
            {
                case GetOptionFunctionType.Ocr:
                    return Rectangle_OcrQuestion != null;
                case GetOptionFunctionType.CursorType:
                    return Point_QuestionNull != null && Rectangle_Option != null;
                case GetOptionFunctionType.All:
                    return Rectangle_OcrQuestion != null && Point_QuestionNull != null && Rectangle_Option != null;
                default:
                    throw new Exception();
            }
        }
        /// <summary>
        /// 指示此实例是否与指定实例相等
        /// </summary>
        /// <param name="obj">要与当前实例比较的对象</param>
        /// <returns>相等则为 <see langword="true"/></returns>
        public override bool Equals(object obj)
        {
            if (obj is null) return false;
            if (obj is GetOptionFunctionConfig)
            {
                GetOptionFunctionConfig o = (GetOptionFunctionConfig)obj;
                return o.GetOptionFunctionType == GetOptionFunctionType && o.Point_QuestionNull == Point_QuestionNull && o.Rectangle_OcrQuestion == Rectangle_OcrQuestion && o.Rectangle_Option == Rectangle_Option;
            }
            return false;
        }
        /// <summary>
        /// 返回此实例的哈希代码
        /// </summary>
        /// <returns>32位有符号整数</returns>
        public override int GetHashCode()
        {
            unchecked
            {
                return 11 * (byte)GetOptionFunctionType + 13 * (Point_QuestionNull?.GetHashCode() ?? 0) + (17 * Rectangle_OcrQuestion?.GetHashCode() ?? 0) + (19 * Rectangle_Option?.GetHashCode() ?? 0);
            }
        }
        /// <summary>
        /// 判断两实例是否相等
        /// </summary>
        /// <param name="a">实例</param>
        /// <param name="b">实例</param>
        /// <returns>是否相等，相等返回 <see langword="true"/></returns>
        public static bool operator ==(GetOptionFunctionConfig a, GetOptionFunctionConfig b)
        {
            return a.Equals(b);
        }
        /// <summary>
        /// 判断两实例是否相等
        /// </summary>
        /// <param name="a">实例</param>
        /// <param name="b">实例</param>
        /// <returns>是否相等，相等返回 <see langword="false"/></returns>
        public static bool operator !=(GetOptionFunctionConfig a, GetOptionFunctionConfig b)
        {
            return !a.Equals(b);
        }
    }

    /// <summary>
    /// OCR服务配置信息
    /// </summary>
    public struct OcrConfig
    {
        /// <summary>
        /// 通过指定的OCR服务类型进行配置（会使用默认配置）
        /// </summary>
        /// <param name="ocrType">OCR服务类型</param>
        /// <exception cref="Exception"></exception>
        public OcrConfig(OcrType ocrType)
        {
            OcrType = ocrType;
            switch (ocrType)
            {
                case OcrType.UmiOcr:
                    UmiOcrProgramFilePath = Path.GetFullPath(".\\Umi-OCR.exe");
                    UmiHttpPort = 1224;
                    break;
                case OcrType.WinOcr:
                    UmiOcrProgramFilePath = null;
                    UmiHttpPort = null;
                    break;
                default:
                    throw new Exception();
            }
        }
        /// <summary>
        /// 指定使用Umi-OCR服务并提供配置信息
        /// </summary>
        /// <param name="umiOcrProgramFilePath">Umi-OCR 程序路径</param>
        /// <param name="umiHttpPort">Umi-OCR 本地HTTP端口号</param>
        /// <exception cref="ArgumentNullException"></exception>
        public OcrConfig(string umiOcrProgramFilePath, ushort umiHttpPort)
        {
            if (umiOcrProgramFilePath is null)
                throw new ArgumentNullException(nameof(umiOcrProgramFilePath));

            OcrType = OcrType.UmiOcr;
            UmiOcrProgramFilePath = umiOcrProgramFilePath;
            UmiHttpPort = umiHttpPort;
        }

        /// <summary>
        /// OCR服务类型
        /// </summary>
        public OcrType OcrType;
        /// <summary>
        /// Umi-OCR 程序路径
        /// </summary>
        public string UmiOcrProgramFilePath;
        /// <summary>
        /// Umi-OCR 本地HTTP端口号
        /// </summary>
        public ushort? UmiHttpPort;

        /// <summary>
        /// 对当前配置执行基本的合法性检查
        /// </summary>
        /// <returns>是否合法</returns>
        /// <exception cref="Exception"></exception>
        public bool IsLegal()
        {
            switch (OcrType)
            {
                case OcrType.UmiOcr:
                    return UmiOcrProgramFilePath != null &&
                        UmiHttpPort != null;
                case OcrType.WinOcr:
                    return true;
                default:
                    throw new Exception();
            }
        }
        /// <summary>
        /// 指示此实例是否与指定实例相等
        /// </summary>
        /// <param name="obj">要与当前实例比较的对象</param>
        /// <returns>相等则为 <see langword="true"/></returns>
        public override bool Equals(object obj)
        {
            if (obj is OcrConfig o)
            {
                return OcrType == o.OcrType && UmiOcrProgramFilePath == o.UmiOcrProgramFilePath && UmiHttpPort == o.UmiHttpPort;
            }
            else
            {
                return false;
            }
        }
        /// <summary>
        /// 返回此实例的哈希代码
        /// </summary>
        /// <returns>32位有符号整数</returns>
        public override int GetHashCode()
        {
            unchecked
            {
                return 11 * (byte)OcrType + 13 * (UmiOcrProgramFilePath?.GetHashCode() ?? 0) + 17 * (UmiHttpPort ?? 0);
            }
        }
        /// <summary>
        /// 判断两实例是否相等
        /// </summary>
        /// <param name="ocrConfig1">实例</param>
        /// <param name="ocrConfig2">实例</param>
        /// <returns>是否相等，相等返回 <see langword="true"/></returns>
        public static bool operator ==(OcrConfig ocrConfig1, OcrConfig ocrConfig2) => ocrConfig1.Equals(ocrConfig2);
        /// <summary>
        /// 判断两实例是否相等
        /// </summary>
        /// <param name="ocrConfig1">实例</param>
        /// <param name="ocrConfig2">实例</param>
        /// <returns>是否相等，相等返回 <see langword="false"/></returns>
        public static bool operator !=(OcrConfig ocrConfig1, OcrConfig ocrConfig2) => !ocrConfig1.Equals(ocrConfig2);
    }

    /// <summary>
    /// 判断是否为视频结尾所需配置信息
    /// </summary>
    public struct IsVideoEndFunctionConfig
    {
        /// <summary>
        /// 使用视频结束语判断结尾的方法时的配置（<see cref="IsVideoEndFunctionType.VideoEndText"/>）
        /// </summary>
        /// <param name="videoEndTexts">结束语</param>
        /// <param name="rectangles_OcrVideoEndText">视频结束语OCR区域</param>
        /// <exception cref="ArgumentNullException"></exception>
        /// <exception cref="ArgumentException"></exception>
        public IsVideoEndFunctionConfig(string[] videoEndTexts, Rectangle[] rectangles_OcrVideoEndText)
        {
            if (videoEndTexts is null)
                throw new ArgumentNullException(nameof(videoEndTexts));
            if (rectangles_OcrVideoEndText is null)
                throw new ArgumentNullException(nameof(rectangles_OcrVideoEndText));
            if (videoEndTexts.Length != rectangles_OcrVideoEndText.Length)
                throw new ArgumentException();
            IsVideoEndFunctionType = IsVideoEndFunctionType.VideoEndText;
            VideoEndTexts = videoEndTexts;
            Rectangles_OcrVideoEndText = rectangles_OcrVideoEndText;
            Rectangle_OcrVideoTime = null;
        }
        /// <summary>
        /// 使用视频左下角时间判断结尾的方法时的配置（<see cref="IsVideoEndFunctionType.VideoTime"/>）
        /// </summary>
        /// <param name="rectangle_OcrVideoTime">视频左下角时间OCR区域</param>
        public IsVideoEndFunctionConfig(Rectangle rectangle_OcrVideoTime)
        {
            IsVideoEndFunctionType = IsVideoEndFunctionType.VideoTime;
            VideoEndTexts = null;
            Rectangles_OcrVideoEndText = null;
            Rectangle_OcrVideoTime = rectangle_OcrVideoTime;
        }

        /// <summary>
        /// 判断是否为视频结尾的方法
        /// </summary>
        public IsVideoEndFunctionType IsVideoEndFunctionType;
        /// <summary>
        /// 结束语
        /// </summary>
        public string[] VideoEndTexts;
        /// <summary>
        /// 视频结束语OCR区域
        /// </summary>
        public Rectangle[] Rectangles_OcrVideoEndText;
        /// <summary>
        /// 视频左下角时间OCR区域
        /// </summary>
        public Rectangle? Rectangle_OcrVideoTime;

        /// <summary>
        /// 对当前配置执行基本的合法性检查
        /// </summary>
        /// <returns>是否合法</returns>
        /// <exception cref="Exception"></exception>
        public bool IsLegal()
        {
            switch (IsVideoEndFunctionType)
            {
                case IsVideoEndFunctionType.VideoEndText:
                    return VideoEndTexts != null &&
                        VideoEndTexts.Length > 0 &&
                        Rectangles_OcrVideoEndText != null &&
                        Rectangles_OcrVideoEndText.Length > 0 &&
                        VideoEndTexts.Length == Rectangles_OcrVideoEndText.Length &&
                        VideoEndTexts.All(t => t != null);
                case IsVideoEndFunctionType.VideoTime:
                    return Rectangle_OcrVideoTime != null;
                case IsVideoEndFunctionType.Timeout:
                    return true;
                case IsVideoEndFunctionType.All:
                    return VideoEndTexts != null &&
                       VideoEndTexts.Length > 0 &&
                       Rectangles_OcrVideoEndText != null &&
                       Rectangles_OcrVideoEndText.Length > 0 &&
                       VideoEndTexts.Length == Rectangles_OcrVideoEndText.Length &&
                       VideoEndTexts.All(t => t != null) &&
                       Rectangle_OcrVideoTime != null;
                default:
                    throw new Exception();
            }
        }
        /// <summary>
        /// 返回此实例的哈希代码
        /// </summary>
        /// <returns>32位有符号整数</returns>
        public override int GetHashCode()
        {
            unchecked
            {
                return 11 * (byte)IsVideoEndFunctionType + 13 * GetHashCodeArray(VideoEndTexts) + 17 * GetHashCodeArray(Rectangles_OcrVideoEndText) + 19 * (Rectangle_OcrVideoTime?.GetHashCode() ?? 0);
            }
        }
        /// <summary>
        /// 指示此实例是否与指定实例相等
        /// </summary>
        /// <param name="obj">要与当前实例比较的对象</param>
        /// <returns>相等则为 <see langword="true"/></returns>
        public override bool Equals(object obj)
        {
            if (obj is IsVideoEndFunctionConfig o)
            {
                if (IsVideoEndFunctionType == o.IsVideoEndFunctionType && Rectangle_OcrVideoTime == o.Rectangle_OcrVideoTime)
                {
                    return EqualsArray(VideoEndTexts, o.VideoEndTexts) && EqualsArray(Rectangles_OcrVideoEndText, o.Rectangles_OcrVideoEndText);
                }
                else
                {
                    return false;
                }
            }
            else
            {
                return false;
            }
        }
        /// <summary>
        /// 判断两实例是否相等
        /// </summary>
        /// <param name="a">实例</param>
        /// <param name="b">实例</param>
        /// <returns>是否相等，相等返回 <see langword="true"/></returns>
        public static bool operator ==(IsVideoEndFunctionConfig a, IsVideoEndFunctionConfig b)
        {
            return a.Equals(b);
        }
        /// <summary>
        /// 判断两实例是否相等
        /// </summary>
        /// <param name="a">实例</param>
        /// <param name="b">实例</param>
        /// <returns>是否相等，相等返回 <see langword="false"/></returns>
        public static bool operator !=(IsVideoEndFunctionConfig a, IsVideoEndFunctionConfig b)
        {
            return !a.Equals(b);
        }
        private static bool EqualsArray<T>(T[] array1, T[] array2)
        {
            if (array1 != null && array2 != null)
            {
                if (array1.Length == array2.Length)
                {
                    for (int i = 0; i < array1.Length; i++)
                    {
                        if (array1 != null)
                        {
                            if (!array1[i].Equals(array2[i]))
                            {
                                return false;
                            }
                        }
                        else if (array2 != null)
                        {
                            if (!array2[i].Equals(array1[i]))
                            {
                                return false;
                            }
                        }
                        else
                        {
                            return true;
                        }
                    }
                    return true;
                }
                else
                {
                    return false;
                }
            }
            return (array1 is null) == (array2 is null);
        }
        private static int GetHashCodeArray<T>(T[] array)
        {
            if (array is null)
                return 0;
            unchecked
            {
                int code = 17;
                foreach (T item in array)
                {
                    code = 31 * code + (item?.GetHashCode() ?? 0);
                }
                return code;
            }
        }
    }

    /// <summary>
    /// 屏幕分辨率
    /// </summary>
    public struct Resolution
    {
        /// <summary>
        /// 初始化 <see cref="Resolution"/> 的新实例。
        /// </summary>
        public Resolution(int width, int height)
        {
            Width = width;
            Height = height;
        }

        /// <summary>
        /// 获取屏幕宽度（像素）。
        /// </summary>
        public int Width;
        /// <summary>
        /// 获取屏幕高度（像素）。
        /// </summary>
        public int Height;

        /// <summary>
        /// 对当前配置执行基本的合法性检查
        /// </summary>
        /// <returns>是否合法</returns>
        public bool IsLegal()
        {
            return Width > 0 && Height > 0;
        }
        /// <summary>
        /// 返回实例的字符串形式
        /// </summary>
        /// <returns>Width×Height</returns>
        public override string ToString()
        {
            return $"{Width}×{Height}";
        }
        /// <summary>
        /// 获取所有显示屏的分辨率
        /// </summary>
        /// <returns>所有显示屏的分辨率</returns>
        public static Resolution[] GetAllScreensResolution()
        {
            return Screen.AllScreens.Select(s => new Resolution(s.Bounds.Width, s.Bounds.Height)).ToArray();
        }
        /// <summary>
        /// 获取主显示屏的分辨率
        /// </summary>
        /// <returns>主显示屏的分辨率</returns>
        public static Resolution GetPrimaryScreenResolution()
        {
            return new Resolution(Screen.PrimaryScreen.Bounds.Width, Screen.PrimaryScreen.Bounds.Height);
        }
    }

    /// <summary>
    /// OCR服务类型
    /// </summary>
    public enum OcrType : byte
    {
        /// <summary>
        /// Umi-OCR
        /// </summary>
        UmiOcr = 0,
        /// <summary>
        /// WindowsOCR
        /// </summary>
        WinOcr = 1,
    }

    /// <summary>
    /// 获取选项位置的方法
    /// </summary>
    public enum GetOptionFunctionType : byte
    {
        /// <summary>
        /// OCR识别确定选项位置
        /// </summary>
        Ocr = 1,
        /// <summary>
        /// 通过鼠标类型判断
        /// </summary>
        CursorType = 0,
        /// <summary>
        /// 按序号顺序尝试以上方法
        /// </summary>
        All = byte.MaxValue,
    }

    /// <summary>
    /// 判断是否为视频结尾的方法
    /// </summary>
    public enum IsVideoEndFunctionType : byte
    {
        /// <summary>
        /// 通过视频结束语判断
        /// </summary>
        VideoEndText = 1,
        /// <summary>
        /// 通过视频左下角时间判断
        /// </summary>
        VideoTime = 0,
        /// <summary>
        /// 通过视频最大可能持续时间判断是否结尾
        /// </summary>
        Timeout = 10,
        /// <summary>
        /// 按序号顺序尝试以上方法
        /// </summary>
        All = byte.MaxValue,
    }

    /// <summary>
    /// 用于将配置序列号为JSON的类
    /// </summary>
    public static class AutomateClassConfigJson
    {
        private static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            Formatting = Formatting.None,
        };

        /// <summary>
        /// 将课程配置序列化为JSON
        /// </summary>
        /// <param name="automateClassConfigs">课程配置</param>
        /// <returns>序列化后的JSON</returns>
        /// <exception cref="Exception"></exception>
        public static string ToConfigJson(params AutomateClassConfig[] automateClassConfigs)
        {
            if (automateClassConfigs is null)
                throw new ArgumentNullException(nameof(automateClassConfigs));
            if (!automateClassConfigs.All(c => c.IsLegal()))
                throw new ArgumentException();

            if (automateClassConfigs.Length == 0) //return $"{{\"version\":\"{AutomateClassConfigJsonStructV1.Version}\",\"data\":null}}";
                return JsonConvert.SerializeObject(new AutomateClassConfigJsonStructV1() { version = AutomateClassConfigJsonStructV1.Version, data = null }, Settings);
            AutomateClassConfigJsonStructV1 jsonRoot = new AutomateClassConfigJsonStructV1();
            jsonRoot.data = new AutomateClassConfigJsonStructV1.DataJson();
            AutomateClassConfigJsonStructV1.DataJson data = jsonRoot.data;
            if (!automateClassConfigs.All(c => c.OcrConfig == automateClassConfigs[0].OcrConfig))
                throw new Exception();
            data.ocr = new AutomateClassConfigJsonStructV1.DataJson.OcrJson();
            data.ocr.type = (byte)automateClassConfigs[0].OcrConfig.OcrType;
            data.ocr.umiPath = automateClassConfigs[0].OcrConfig.UmiOcrProgramFilePath;
            data.ocr.umiHttpPort = automateClassConfigs[0].OcrConfig.UmiHttpPort;

            List<AutomateClassConfigJsonStructV1.DataJson.ConfigsJson> configs = new List<AutomateClassConfigJsonStructV1.DataJson.ConfigsJson>();
            ILookup<string, AutomateClassConfig> setNameAndConfigs = automateClassConfigs.ToLookup(c => c.SetName);
            foreach (IGrouping<string, AutomateClassConfig> item in setNameAndConfigs)
            {
                var config = new AutomateClassConfigJsonStructV1.DataJson.ConfigsJson();
                config.name = item.Key;
                config.resolution = new AutomateClassConfigJsonStructV1.DataJson.ConfigsJson.ResolutionJson();
                if (!item.All(it => it.Resolution.Width == item.First().Resolution.Width &&
                    it.Resolution.Height == item.First().Resolution.Height &&
                    it.Point_NextVideo == item.First().Point_NextVideo &&
                    it.Point_ExitQuestion == item.First().Point_ExitQuestion &&
                    it.Point_ExitTips == item.First().Point_ExitTips &&
                    it.Point_ExitVideo == item.First().Point_ExitVideo &&
                    it.GetOptionFunctionConfig == item.First().GetOptionFunctionConfig &&
                    it.IsVideoEndFunctionConfig == item.First().IsVideoEndFunctionConfig)) throw new Exception();

                config.resolution.width = item.First().Resolution.Width;
                config.resolution.height = item.First().Resolution.Height;
                config.nextVideo = new PointJson(item.First().Point_NextVideo);
                config.exitQuestion = new PointJson(item.First().Point_ExitQuestion);
                config.exitTips = new PointJson(item.First().Point_ExitTips);
                config.exitVideo = new PointJson(item.First().Point_ExitVideo);
                config.getOptionFunctionConfig = new AutomateClassConfigJsonStructV1.DataJson.ConfigsJson.GetOptionFunctionConfigJson();
                config.getOptionFunctionConfig.type = (byte)item.First().GetOptionFunctionConfig.GetOptionFunctionType;
                config.getOptionFunctionConfig.questionNull = PointJson.ToPointJson(item.First().GetOptionFunctionConfig.Point_QuestionNull);
                config.getOptionFunctionConfig.ocrQuestionArea = RectangleJson.ToRectangleJson(item.First().GetOptionFunctionConfig.Rectangle_OcrQuestion);
                config.getOptionFunctionConfig.optionArea = RectangleJson.ToRectangleJson(item.First().GetOptionFunctionConfig.Rectangle_Option);
                config.classes = new AutomateClassConfigJsonStructV1.DataJson.ConfigsJson.ClassJson[item.Count()];
                int i = 0;
                foreach (AutomateClassConfig it in item)
                {
                    config.classes[i] = new AutomateClassConfigJsonStructV1.DataJson.ConfigsJson.ClassJson();
                    config.classes[i].id = it.ID;
                    config.classes[i].name = it.ClassName;
                    config.classes[i].count = it.RemainingVideoCount;
                    config.classes[i].isVideoEndFunctionConfig = new AutomateClassConfigJsonStructV1.DataJson.ConfigsJson.ClassJson.IsVideoEndFunctionConfigJson();
                    config.classes[i].isVideoEndFunctionConfig.type = (byte)it.IsVideoEndFunctionConfig.IsVideoEndFunctionType;
                    config.classes[i].isVideoEndFunctionConfig.ocrVideoTime = RectangleJson.ToRectangleJson(it.IsVideoEndFunctionConfig.Rectangle_OcrVideoTime);
                    if (it.IsVideoEndFunctionConfig.VideoEndTexts != null && it.IsVideoEndFunctionConfig.Rectangles_OcrVideoEndText != null)
                    {
                        config.classes[i].isVideoEndFunctionConfig.ends = new AutomateClassConfigJsonStructV1.DataJson.ConfigsJson.ClassJson.IsVideoEndFunctionConfigJson.VideoEndJson[it.IsVideoEndFunctionConfig.VideoEndTexts.Length];
                        for (int j = 0; j < config.classes[i].isVideoEndFunctionConfig.ends.Length; j++)
                        {
                            config.classes[i].isVideoEndFunctionConfig.ends[j] = new AutomateClassConfigJsonStructV1.DataJson.ConfigsJson.ClassJson.IsVideoEndFunctionConfigJson.VideoEndJson();
                            config.classes[i].isVideoEndFunctionConfig.ends[j].text = it.IsVideoEndFunctionConfig.VideoEndTexts[j];
                            config.classes[i].isVideoEndFunctionConfig.ends[j].rectOcr = RectangleJson.ToRectangleJson(it.IsVideoEndFunctionConfig.Rectangles_OcrVideoEndText[j]);
                        }
                    }
                    else
                    {
                        config.classes[i].isVideoEndFunctionConfig.ends = null;
                    }
                    i++;
                }
                configs.Add(config);
            }
            data.configs = configs.ToArray();

            return JsonConvert.SerializeObject(jsonRoot, Settings);
        }
        /// <summary>
        /// 将JSON解码为 <see cref="AutomateClassConfig"/> 数组
        /// </summary>
        /// <param name="jsonText">JSON文本</param>
        /// <returns>解码结果</returns>
        public static AutomateClassConfig[] ToAutomateClassConfigs(string jsonText)
        {
            if (jsonText is null)
                throw new ArgumentNullException(nameof(jsonText));

            if (string.IsNullOrWhiteSpace(jsonText))
                return new AutomateClassConfig[0];
            AutomateClassConfigJsonStructV1 jsonRoot = JsonConvert.DeserializeObject<AutomateClassConfigJsonStructV1>(jsonText, Settings);

            if (jsonRoot.version != AutomateClassConfigJsonStructV1.Version)
                throw new Exception();
            if (jsonRoot is null || jsonRoot.data is null || jsonRoot.data.configs is null)
                return new AutomateClassConfig[0];
            List<AutomateClassConfig> configs = new List<AutomateClassConfig>();
            foreach (AutomateClassConfigJsonStructV1.DataJson.ConfigsJson jsonConfig in jsonRoot.data.configs)
            {
                if (jsonConfig is null) continue;
                foreach (AutomateClassConfigJsonStructV1.DataJson.ConfigsJson.ClassJson classConfig in jsonConfig.classes)
                {
                    if (classConfig is null) continue;
                    if (jsonConfig.nextVideo is null || jsonConfig.exitQuestion is null || jsonConfig.exitTips is null || jsonConfig.exitVideo is null)
                        throw new Exception();
                    AutomateClassConfig config = new AutomateClassConfig();
                    config.ID = classConfig.id;
                    config.ClassName = classConfig.name;
                    config.SetName = jsonConfig.name;
                    config.RemainingVideoCount = classConfig.count;
                    config.Point_NextVideo = jsonConfig.nextVideo.ToPoint();
                    config.Point_ExitQuestion = jsonConfig.exitQuestion.ToPoint();
                    config.Point_ExitTips = jsonConfig.exitTips.ToPoint();
                    config.Point_ExitVideo = jsonConfig.exitVideo.ToPoint();
                    config.GetOptionFunctionConfig = new GetOptionFunctionConfig();
                    config.GetOptionFunctionConfig.GetOptionFunctionType = (GetOptionFunctionType)jsonConfig.getOptionFunctionConfig.type;
                    config.GetOptionFunctionConfig.Point_QuestionNull = jsonConfig.getOptionFunctionConfig.questionNull?.ToPoint();
                    config.GetOptionFunctionConfig.Rectangle_OcrQuestion = jsonConfig.getOptionFunctionConfig.ocrQuestionArea?.ToRectangle();
                    config.GetOptionFunctionConfig.Rectangle_Option = jsonConfig.getOptionFunctionConfig.optionArea?.ToRectangle();
                    config.OcrConfig = new OcrConfig();
                    config.OcrConfig.OcrType = (OcrType)jsonRoot.data.ocr.type;
                    config.OcrConfig.UmiOcrProgramFilePath = jsonRoot.data.ocr.umiPath;
                    config.OcrConfig.UmiHttpPort = jsonRoot.data.ocr.umiHttpPort;
                    config.IsVideoEndFunctionConfig = new IsVideoEndFunctionConfig();
                    config.IsVideoEndFunctionConfig.IsVideoEndFunctionType = (IsVideoEndFunctionType)classConfig.isVideoEndFunctionConfig.type;
                    if (classConfig.isVideoEndFunctionConfig.ends is null)
                    {
                        config.IsVideoEndFunctionConfig.VideoEndTexts = null;
                        config.IsVideoEndFunctionConfig.Rectangles_OcrVideoEndText = null;
                    }
                    else
                    {
                        config.IsVideoEndFunctionConfig.VideoEndTexts = new string[classConfig.isVideoEndFunctionConfig.ends.Length];
                        config.IsVideoEndFunctionConfig.Rectangles_OcrVideoEndText = new Rectangle[classConfig.isVideoEndFunctionConfig.ends.Length];
                        for (int i = 0; i < classConfig.isVideoEndFunctionConfig.ends.Length; i++)
                        {
                            config.IsVideoEndFunctionConfig.VideoEndTexts[i] = classConfig.isVideoEndFunctionConfig.ends[i].text;
                            if (classConfig.isVideoEndFunctionConfig.ends[i].rectOcr is null)
                                throw new Exception();
                            config.IsVideoEndFunctionConfig.Rectangles_OcrVideoEndText[i] = classConfig.isVideoEndFunctionConfig.ends[i].rectOcr.ToRectangle();
                        }
                    }
                    config.IsVideoEndFunctionConfig.Rectangle_OcrVideoTime = classConfig.isVideoEndFunctionConfig.ocrVideoTime?.ToRectangle();
                    config.Resolution = new Resolution();
                    config.Resolution.Width = jsonConfig.resolution.width;
                    config.Resolution.Height = jsonConfig.resolution.height;
                    configs.Add(config);
                }
            }

            return configs.ToArray();
        }

        internal class AutomateClassConfigJsonStructV1
        {
            internal const string Version = "1.0";

            [JsonProperty("version")]
            internal string version = Version;
            [JsonProperty("data")]
            internal DataJson data;

            internal class DataJson
            {
                [JsonProperty("ocr")]
                internal OcrJson ocr;
                [JsonProperty("configs")]
                internal ConfigsJson[] configs;

                internal class OcrJson
                {
                    [JsonProperty("type")]
                    internal byte type;
                    [JsonProperty("umiPath")]
                    internal string umiPath;
                    [JsonProperty("umiHttpPort")]
                    internal ushort? umiHttpPort;
                }
                internal class ConfigsJson
                {
                    [JsonProperty("name")]
                    internal string name;
                    [JsonProperty("resolution")]
                    internal ResolutionJson resolution;
                    [JsonProperty("nextVideo")]
                    internal PointJson nextVideo;
                    [JsonProperty("exitQuestion")]
                    internal PointJson exitQuestion;
                    [JsonProperty("exitTips")]
                    internal PointJson exitTips;
                    [JsonProperty("exitVideo")]
                    internal PointJson exitVideo;
                    [JsonProperty("getOptionFunctionConfig")]
                    internal GetOptionFunctionConfigJson getOptionFunctionConfig;
                    [JsonProperty("classes")]
                    internal ClassJson[] classes;

                    internal class ResolutionJson
                    {
                        [JsonProperty("width")]
                        internal int width;
                        [JsonProperty("height")]
                        internal int height;
                    }
                    internal class GetOptionFunctionConfigJson
                    {
                        [JsonProperty("type")]
                        internal byte type;
                        [JsonProperty("questionNull")]
                        internal PointJson questionNull;
                        [JsonProperty("ocrQuestionArea")]
                        internal RectangleJson ocrQuestionArea;
                        [JsonProperty("optionArea")]
                        internal RectangleJson optionArea;
                    }
                    internal class ClassJson
                    {
                        [JsonProperty("id")]
                        internal string id;
                        [JsonProperty("name")]
                        internal string name;
                        [JsonProperty("count")]
                        internal int count;
                        [JsonProperty("isVideoEndFunctionConfig")]
                        internal IsVideoEndFunctionConfigJson isVideoEndFunctionConfig;

                        internal class IsVideoEndFunctionConfigJson
                        {
                            [JsonProperty("type")]
                            internal byte type;
                            [JsonProperty("ends")]
                            internal VideoEndJson[] ends;
                            [JsonProperty("ocrVideoTime")]
                            internal RectangleJson ocrVideoTime;

                            internal class VideoEndJson
                            {
                                [JsonProperty("text")]
                                internal string text;
                                [JsonProperty("rectOcr")]
                                internal RectangleJson rectOcr;
                            }
                        }
                    }
                }
            }
        }
        internal class PointJson
        {
            public PointJson() { }
            internal PointJson(Point point)
            {
                x = point.X;
                y = point.Y;
            }

            [JsonProperty("x")]
            internal int x;
            [JsonProperty("y")]
            internal int y;

            internal static PointJson ToPointJson(Point? point)
            {
                if (point is null) return null;
                else return new PointJson(point ?? new Point());
            }
            internal Point ToPoint() => new Point(x, y);
        }
        internal class RectangleJson
        {
            public RectangleJson() { }
            internal RectangleJson(Rectangle rectangle)
            {
                x = rectangle.X;
                y = rectangle.Y;
                width = rectangle.Width;
                height = rectangle.Height;
            }

            [JsonProperty("x")]
            internal int x;
            [JsonProperty("y")]
            internal int y;
            [JsonProperty("width")]
            internal int width;
            [JsonProperty("height")]
            internal int height;

            internal static RectangleJson ToRectangleJson(Rectangle? rectangle)
            {
                if (rectangle is null) return null;
                else return new RectangleJson(rectangle ?? new Rectangle());
            }
            internal Rectangle ToRectangle() => new Rectangle(x, y, width, height);
        }
    }
}
