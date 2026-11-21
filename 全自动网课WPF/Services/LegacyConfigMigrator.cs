using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using 全自动网课WPF.Models;

namespace 全自动网课WPF.Services
{
    /// <summary>
    /// 旧版 WinForms 配置迁移结果。
    /// </summary>
    public sealed class LegacyMigrationResult
    {
        /// <summary>
        /// 初始化 <see cref="LegacyMigrationResult"/> 的新实例。
        /// </summary>
        public LegacyMigrationResult()
        {
            Sets = new List<ConfigSet>();
            Warnings = new List<string>();
        }

        /// <summary>
        /// 是否读取成功。
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// 失败原因。
        /// </summary>
        public string Error { get; set; }

        /// <summary>
        /// 源文件路径。
        /// </summary>
        public string SourcePath { get; set; }

        /// <summary>
        /// 识别出的旧版格式。
        /// </summary>
        public string FormatName { get; set; }

        /// <summary>
        /// 导入后的配置集。
        /// </summary>
        public List<ConfigSet> Sets { get; set; }

        /// <summary>
        /// 迁移后应使用的全局 OCR 设置。
        /// </summary>
        public OcrSettings Ocr { get; set; }

        /// <summary>
        /// 映射提示。
        /// </summary>
        public List<string> Warnings { get; set; }

        /// <summary>
        /// 源文件中的旧配置数量。
        /// </summary>
        public int SourceConfigCount { get; set; }

        /// <summary>
        /// 导入的课程数量。
        /// </summary>
        public int ImportedClassCount
        {
            get
            {
                int count = 0;
                foreach (ConfigSet set in Sets)
                {
                    count += set.Classes == null ? 0 : set.Classes.Count;
                }

                return count;
            }
        }

        /// <summary>
        /// 导入的配置集数量。
        /// </summary>
        public int ImportedSetCount
        {
            get { return Sets == null ? 0 : Sets.Count; }
        }
    }

    /// <summary>
    /// 从 WinForms 旧版“全自动网课”迁移配置。
    /// 支持：
    /// 1. 旧版二进制“配置.dat”（QZDWCFG1 格式，版本 1 或 2）；
    /// 2. 旧版文本“配置.txt”（13 行以上的坐标文本）。
    /// </summary>
    public static class LegacyConfigMigrator
    {
        private const long MaxPayloadBytes = 16L * 1024 * 1024;
        private const int MaxConfigCount = 5000;
        private const int MaxEndRegionCount = 32;
        private const int MaxTextBytes = 4096;
        private const int MaxCoordinate = 1000000;

        private static readonly byte[] Magic = Encoding.ASCII.GetBytes("QZDWCFG1");

        /// <summary>
        /// 读取并转换旧版配置。
        /// </summary>
        public static LegacyMigrationResult Read(string path)
        {
            LegacyMigrationResult result = new LegacyMigrationResult
            {
                SourcePath = path
            };

            try
            {
                if (!File.Exists(path))
                {
                    result.Error = "文件不存在：" + path;
                    return result;
                }

                byte[] head = ReadHead(path, 8);
                if (head.Length == Magic.Length && head.SequenceEqual(Magic))
                {
                    ReadBinary(path, result);
                }
                else
                {
                    ReadText(path, result);
                }

                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Error = ex.Message;
                return result;
            }
        }

        private static void ReadBinary(string path, LegacyMigrationResult result)
        {
            result.FormatName = "旧版二进制配置（配置.dat）";

            using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (BinaryReader reader = new BinaryReader(stream, Encoding.UTF8))
            {
                byte[] magic = reader.ReadBytes(Magic.Length);
                if (magic.Length != Magic.Length || !magic.SequenceEqual(Magic))
                {
                    throw new InvalidDataException("文件标识不正确，不是旧版“配置.dat”。");
                }

                int version = reader.ReadInt32();
                if (version < 1 || version > 2)
                {
                    throw new InvalidDataException(string.Format(
                        "不支持的旧版配置版本：{0}。本程序支持版本 1 和 2。", version));
                }

                int length = reader.ReadInt32();
                if (length < 0 || length > MaxPayloadBytes)
                {
                    throw new InvalidDataException("旧版配置数据长度异常。");
                }

                byte[] payload = reader.ReadBytes(length);
                if (payload.Length != length)
                {
                    throw new EndOfStreamException("旧版配置数据不完整，文件可能被截断。");
                }

                uint checksum = reader.ReadUInt32();
                if (ComputeChecksum(payload) != checksum)
                {
                    throw new InvalidDataException("旧版配置校验失败，文件可能已损坏。已取消导入，现有配置不会被修改。");
                }

                List<LegacyCourseConfig> sourceConfigs = DeserializeBinary(payload, version);
                if (sourceConfigs.Count == 0)
                {
                    throw new InvalidDataException("旧版配置文件中没有可导入的配置。");
                }

                result.SourceConfigCount = sourceConfigs.Count;
                result.FormatName = string.Format(
                    "旧版二进制配置（配置.dat，格式版本 {0}，共 {1} 条）",
                    version,
                    sourceConfigs.Count);

                BuildResult(sourceConfigs, result);
            }
        }

        private static List<LegacyCourseConfig> DeserializeBinary(byte[] payload, int version)
        {
            using (MemoryStream stream = new MemoryStream(payload, false))
            using (BinaryReader reader = new BinaryReader(stream, Encoding.UTF8))
            {
                int count = reader.ReadInt32();
                if (count < 0 || count > MaxConfigCount)
                {
                    throw new InvalidDataException("旧版配置条数异常。");
                }

                List<LegacyCourseConfig> configs = new List<LegacyCourseConfig>(count);
                for (int index = 0; index < count; index++)
                {
                    configs.Add(ReadBinaryConfig(reader, version));
                }

                return configs;
            }
        }

        private static LegacyCourseConfig ReadBinaryConfig(BinaryReader reader, int version)
        {
            LegacyCourseConfig config = new LegacyCourseConfig();

            byte[] guidBytes = reader.ReadBytes(16);
            if (guidBytes.Length != 16)
            {
                throw new EndOfStreamException("旧版配置数据不完整。");
            }

            Guid id = new Guid(guidBytes);
            config.Id = id == Guid.Empty ? Guid.NewGuid().ToString("D") : id.ToString("D");
            config.Name = ReadText(reader);
            config.ScreenWidth = reader.ReadInt32();
            config.ScreenHeight = reader.ReadInt32();
            config.CourseType = reader.ReadInt32();
            config.OcrEngine = reader.ReadInt32();

            if (config.CourseType < 0 || config.CourseType > 2)
            {
                throw new InvalidDataException("旧版配置中的课程类型编号无效（应为 0、1 或 2）。");
            }

            if (config.OcrEngine != 0 && config.OcrEngine != 1)
            {
                throw new InvalidDataException("旧版配置中的文字识别方式无效。");
            }

            config.UmiOcrPath = ReadText(reader);
            if (version >= 2)
            {
                int regionCount = reader.ReadInt32();
                if (regionCount < 0 || regionCount > MaxEndRegionCount)
                {
                    throw new InvalidDataException("旧版结束语区域数量异常。");
                }

                for (int index = 0; index < regionCount; index++)
                {
                    config.EndTextRegions.Add(ReadRectangle(reader));
                }
            }
            else
            {
                config.EndTextRegions.Add(ReadRectangle(reader));
            }

            config.QuestionRegion = ReadRectangle(reader);
            config.OptionRegion = ReadRectangle(reader);
            config.QuestionBlankPoint = ReadPoint(reader);
            config.CloseQuestionPoint = ReadPoint(reader);
            config.CloseTipsPoint = ReadPoint(reader);
            config.NextVideoPoint = ReadPoint(reader);
            config.CloseVideoPoint = ReadPoint(reader);
            config.VideoCount = reader.ReadInt32();
            reader.ReadInt64(); // UpdatedAt，旧版时间戳映射不到新结构，读取后忽略。

            return config;
        }

        private static void ReadText(string path, LegacyMigrationResult result)
        {
            string[] rawLines = File.ReadAllLines(path, Encoding.UTF8);
            List<string> lines = new List<string>();
            foreach (string rawLine in rawLines)
            {
                if (!string.IsNullOrWhiteSpace(rawLine))
                {
                    lines.Add(rawLine.Trim());
                }
            }

            if (lines.Count < 13)
            {
                throw new InvalidDataException(string.Format(
                    "无法识别该文件，它可能不是有效的旧版配置。有效内容行数：{0}。",
                    lines.Count));
            }

            int index = 0;
            string processPath = lines[index++];
            LegacyCourseConfig config = new LegacyCourseConfig();
            config.Id = Guid.NewGuid().ToString("D");
            config.Name = "旧版文本配置";
            config.ScreenWidth = 0;
            config.ScreenHeight = 0;

            config.QuestionRegion = ToRectangle(lines[index++], lines[index++]);
            config.OptionRegion = ToRectangle(lines[index++], lines[index++]);
            config.QuestionBlankPoint = ToPoint(lines[index++]);
            config.CloseQuestionPoint = ToPoint(lines[index++]);
            config.CloseTipsPoint = ToPoint(lines[index++]);
            config.EndTextRegions.Add(ToRectangle(lines[index++], lines[index++]));

            int courseType;
            if (!int.TryParse(lines[index++], NumberStyles.Integer, CultureInfo.InvariantCulture, out courseType)
                || courseType < 0 || courseType > 2)
            {
                throw new InvalidDataException("旧版文本配置中的课程类型编号无效（应为 0、1 或 2）。");
            }

            config.CourseType = courseType;
            config.NextVideoPoint = ToPoint(lines[index++]);
            config.CloseVideoPoint = ToPoint(lines[index++]);
            config.VideoCount = 100;
            config.CountWasDefaulted = true;

            bool useUmi = !string.Equals(processPath, "*", StringComparison.Ordinal);
            config.OcrEngine = useUmi ? 1 : 0;
            config.UmiOcrPath = useUmi ? processPath : string.Empty;

            List<LegacyCourseConfig> configs = new List<LegacyCourseConfig> { config };
            result.SourceConfigCount = 1;
            result.FormatName = "旧版文本配置（配置.txt）";

            BuildResult(configs, result);
        }

        private static void BuildResult(List<LegacyCourseConfig> sourceConfigs, LegacyMigrationResult result)
        {
            bool anyUmi = sourceConfigs.Any(item => item.OcrEngine == 1);
            bool anyWindows = sourceConfigs.Any(item => item.OcrEngine == 0);
            OcrSettings ocr = new OcrSettings();

            if (anyUmi)
            {
                ocr.Type = 0;
                ocr.UmiHttpPort = AppOptions.DefaultUmiPort;
                result.Warnings.Add("旧版配置没有保存服务端口，已使用常用值 1224。程序不会检查端口是否被占用。");

                string path = sourceConfigs
                    .Where(item => item.OcrEngine == 1)
                    .Select(item => item.UmiOcrPath)
                    .FirstOrDefault(item => !string.IsNullOrWhiteSpace(item));

                if (string.IsNullOrWhiteSpace(path))
                {
                    string defaultPath = AppPaths.ResolveDefaultUmiPath();
                    if (!string.IsNullOrEmpty(defaultPath))
                    {
                        path = defaultPath;
                        result.Warnings.Add("旧版配置没有记录 Umi-OCR 程序位置，已使用程序所在目录中的默认程序。");
                    }
                    else
                    {
                        result.Warnings.Add("旧版配置没有记录 Umi-OCR 程序位置，默认位置也找不到 Umi-OCR 程序；请在“全局配置”中选择程序。");
                    }
                }

                ocr.UmiPath = path ?? string.Empty;

                if (anyWindows)
                {
                    result.Warnings.Add("旧版配置使用的识别方式不一致，已统一使用 Umi-OCR。");
                }
            }
            else
            {
                ocr.Type = 1;
                ocr.UmiPath = string.Empty;
                ocr.UmiHttpPort = null;
                result.Warnings.Add("旧版配置使用 Windows 自带识别。它的中文准确率较低，建议在“全局配置”中改用 Umi-OCR。");
            }

            result.Ocr = ocr;

            int screenWidth;
            int screenHeight;
            AppPaths.GetPrimaryScreenSize(out screenWidth, out screenHeight);
            HashSet<string> usedNames = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase);
            bool textMappingWarningAdded = false;
            bool multiRegionWarningAdded = false;

            foreach (LegacyCourseConfig source in sourceConfigs)
            {
                if (source.CourseType < 0 || source.CourseType > 2)
                {
                    throw new InvalidDataException("旧版配置中的课程类型编号无效（应为 0、1 或 2）。");
                }

                string setName = string.IsNullOrWhiteSpace(source.Name) ? "旧版配置" : source.Name.Trim();
                setName = MakeUniqueName(setName, usedNames);

                int width = source.ScreenWidth;
                int height = source.ScreenHeight;
                if (width <= 0 || height <= 0)
                {
                    width = screenWidth;
                    height = screenHeight;
                    result.Warnings.Add(string.Format(
                        "配置“{0}”没有有效分辨率，已使用当前主屏 {1}×{2}。",
                        setName,
                        width,
                        height));
                }

                ConfigSet set = new ConfigSet
                {
                    Name = setName,
                    Resolution = new ConfigResolution { Width = width, Height = height },
                    NextVideo = ToConfigPoint(source.NextVideoPoint),
                    ExitQuestion = ToConfigPoint(source.CloseQuestionPoint),
                    ExitTips = ToConfigPoint(source.CloseTipsPoint),
                    ExitVideo = ToConfigPoint(source.CloseVideoPoint),
                    GetOptionFunctionConfig = new GetOptionSettings
                    {
                        Type = 255,
                        QuestionNull = ToConfigPoint(source.QuestionBlankPoint),
                        OcrQuestionArea = ToConfigRectangle(source.QuestionRegion),
                        OptionArea = ToConfigRectangle(source.OptionRegion)
                    }
                };

                ConfigClass item = new ConfigClass
                {
                    Id = string.IsNullOrWhiteSpace(source.Id) ? Guid.NewGuid().ToString("D") : source.Id,
                    Name = AppOptions.GetCourseNameByLegacyType(source.CourseType),
                    Count = source.VideoCount < 0 ? 0 : source.VideoCount,
                    IsVideoEndFunctionConfig = new VideoEndSettings
                    {
                        OcrVideoTime = new ConfigRectangle()
                    }
                };

                List<ConfigRectangle> regions = source.EndTextRegions
                    .Where(region => region != null && region.Width > 0 && region.Height > 0)
                    .Take(MaxEndRegionCount)
                    .Select(ToConfigRectangle)
                    .ToList();

                if (source.EndTextRegions.Count > MaxEndRegionCount)
                {
                    result.Warnings.Add(string.Format(
                        "配置“{0}”的结束语区域超过 {1} 个，已只保留前 {1} 个。",
                        setName,
                        MaxEndRegionCount));
                }

                if (regions.Count == 0)
                {
                    item.IsVideoEndFunctionConfig.Type = 10;
                    result.Warnings.Add(string.Format(
                        "配置“{0}”没有有效的结束语区域，已改为按最长播放时长判断。请在导入后确认。",
                        setName));
                }
                else
                {
                    item.IsVideoEndFunctionConfig.Type = 1;
                    string endText = AppOptions.GetPrimaryEndTextByLegacyType(source.CourseType);
                    if (string.IsNullOrEmpty(endText))
                    {
                        throw new InvalidDataException("无法为旧版课程类型找到结束语文本。");
                    }

                    for (int regionIndex = 0; regionIndex < regions.Count; regionIndex++)
                    {
                        item.IsVideoEndFunctionConfig.Ends.Add(new VideoEndEntry
                        {
                            Text = endText,
                            RectOcr = regions[regionIndex]
                        });
                    }

                    if (regions.Count > 1 && !multiRegionWarningAdded)
                    {
                        result.Warnings.Add("旧版配置包含多个结束语区域，迁移后每个区域各保留一条结束语记录；识别时任一区域命中即视为视频结束。");
                        multiRegionWarningAdded = true;
                    }

                    if (!textMappingWarningAdded)
                    {
                        result.Warnings.Add("旧版配置没有保存结束语文字，已按课程类型自动填入常用结束语；如有需要，可在“课程配置”中调整。");
                        textMappingWarningAdded = true;
                    }
                }

                if (source.CountWasDefaulted)
                {
                    result.Warnings.Add(string.Format("配置“{0}”的剩余视频数量已使用默认值 100。", setName));
                }

                set.Classes.Add(item);
                result.Sets.Add(set);
            }

            if (result.Sets.Count == 0)
            {
                throw new InvalidDataException("没有可导入的旧版配置。");
            }

            result.Success = true;
        }

        private static string MakeUniqueName(string name, HashSet<string> usedNames)
        {
            string candidate = name;
            int suffix = 2;
            while (!usedNames.Add(candidate))
            {
                candidate = string.Format("{0} ({1})", name, suffix);
                suffix++;
            }

            return candidate;
        }

        private static byte[] ReadHead(string path, int count)
        {
            using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                byte[] buffer = new byte[count];
                int read = stream.Read(buffer, 0, count);
                if (read == count)
                {
                    return buffer;
                }

                byte[] partial = new byte[read];
                Array.Copy(buffer, partial, read);
                return partial;
            }
        }

        private static string ReadText(BinaryReader reader)
        {
            int length = reader.ReadInt32();
            if (length < 0 || length > MaxTextBytes)
            {
                throw new InvalidDataException("旧版配置文本长度异常。");
            }

            byte[] bytes = reader.ReadBytes(length);
            if (bytes.Length != length)
            {
                throw new EndOfStreamException("旧版配置文本数据不完整。");
            }

            return Encoding.UTF8.GetString(bytes);
        }

        private static LegacyRectangle ReadRectangle(BinaryReader reader)
        {
            int x = reader.ReadInt32();
            int y = reader.ReadInt32();
            int width = reader.ReadInt32();
            int height = reader.ReadInt32();

            if (width < 0 || height < 0 || width > MaxCoordinate || height > MaxCoordinate
                || x < -MaxCoordinate || x > MaxCoordinate || y < -MaxCoordinate || y > MaxCoordinate)
            {
                throw new InvalidDataException("旧版区域数据异常。");
            }

            return new LegacyRectangle(x, y, width, height);
        }

        private static LegacyPoint ReadPoint(BinaryReader reader)
        {
            int x = reader.ReadInt32();
            int y = reader.ReadInt32();

            if (x < -MaxCoordinate || x > MaxCoordinate || y < -MaxCoordinate || y > MaxCoordinate)
            {
                throw new InvalidDataException("旧版坐标数据异常。");
            }

            return new LegacyPoint(x, y);
        }

        private static LegacyPoint ToPoint(string text)
        {
            string[] parts = (text ?? string.Empty).Split(new char[] { ',' }, StringSplitOptions.None);
            if (parts.Length < 2)
            {
                throw new FormatException("坐标格式应为“x,y”，实际为：“" + text + "”。");
            }

            int x;
            int y;
            if (!int.TryParse(parts[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out x)
                || !int.TryParse(parts[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out y))
            {
                throw new FormatException("坐标中包含无法识别的数字：“" + text + "”。");
            }

            return new LegacyPoint(x, y);
        }

        private static LegacyRectangle ToRectangle(string text1, string text2)
        {
            LegacyPoint point1 = ToPoint(text1);
            LegacyPoint point2 = ToPoint(text2);

            int left = Math.Min(point1.X, point2.X);
            int top = Math.Min(point1.Y, point2.Y);
            int right = Math.Max(point1.X, point2.X);
            int bottom = Math.Max(point1.Y, point2.Y);
            return new LegacyRectangle(left, top, right - left, bottom - top);
        }

        private static ConfigPoint ToConfigPoint(LegacyPoint point)
        {
            return new ConfigPoint { X = point.X, Y = point.Y };
        }

        private static ConfigRectangle ToConfigRectangle(LegacyRectangle rectangle)
        {
            return new ConfigRectangle
            {
                X = rectangle.X,
                Y = rectangle.Y,
                Width = rectangle.Width,
                Height = rectangle.Height
            };
        }

        private static uint ComputeChecksum(byte[] data)
        {
            unchecked
            {
                uint hash = 2166136261u;
                for (int index = 0; index < data.Length; index++)
                {
                    hash ^= data[index];
                    hash *= 16777619u;
                }

                return hash;
            }
        }

        private sealed class LegacyPoint
        {
            public LegacyPoint(int x, int y)
            {
                X = x;
                Y = y;
            }

            public int X { get; private set; }
            public int Y { get; private set; }
        }

        private sealed class LegacyRectangle
        {
            public LegacyRectangle(int x, int y, int width, int height)
            {
                X = x;
                Y = y;
                Width = width;
                Height = height;
            }

            public int X { get; private set; }
            public int Y { get; private set; }
            public int Width { get; private set; }
            public int Height { get; private set; }
        }

        private sealed class LegacyCourseConfig
        {
            public LegacyCourseConfig()
            {
                EndTextRegions = new List<LegacyRectangle>();
            }

            public string Id { get; set; }
            public string Name { get; set; }
            public int ScreenWidth { get; set; }
            public int ScreenHeight { get; set; }
            public int CourseType { get; set; }
            public int OcrEngine { get; set; }
            public string UmiOcrPath { get; set; }
            public List<LegacyRectangle> EndTextRegions { get; private set; }
            public LegacyRectangle QuestionRegion { get; set; }
            public LegacyRectangle OptionRegion { get; set; }
            public LegacyPoint QuestionBlankPoint { get; set; }
            public LegacyPoint CloseQuestionPoint { get; set; }
            public LegacyPoint CloseTipsPoint { get; set; }
            public LegacyPoint NextVideoPoint { get; set; }
            public LegacyPoint CloseVideoPoint { get; set; }
            public int VideoCount { get; set; }
            public bool CountWasDefaulted { get; set; }
        }
    }
}
