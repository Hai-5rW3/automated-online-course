using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using 全自动网课WPF.Models;
using 全自动网课核心;
using DrawingPoint = System.Drawing.Point;
using DrawingRectangle = System.Drawing.Rectangle;

namespace 全自动网课WPF.Services
{
    /// <summary>
    /// 使用核心项目的序列化接口读写配置，界面项目只负责模型转换。
    /// </summary>
    public static class ConfigCoreSerializer
    {
        /// <summary>
        /// 将界面配置转换为核心序列化格式。
        /// </summary>
        public static string Serialize(ConfigDocument document)
        {
            if (document == null || document.Data == null)
            {
                throw new InvalidDataException("配置内容不完整，无法保存。");
            }

            OcrSettings ocr = document.Data.Ocr ?? new OcrSettings();
            OcrConfig coreOcr;
            if (ocr.Type == 0)
            {
                coreOcr = new OcrConfig(ocr.UmiPath ?? string.Empty, ocr.UmiHttpPort ?? AppOptions.DefaultUmiPort);
            }
            else if (ocr.Type == 1)
            {
                coreOcr = new OcrConfig
                {
                    OcrType = OcrType.WinOcr,
                    UmiOcrProgramFilePath = ocr.UmiPath,
                    UmiHttpPort = ocr.UmiHttpPort
                };
            }
            else
            {
                throw new InvalidDataException("文字识别方式无效，无法保存。");
            }

            List<AutomateClassConfig> configs = new List<AutomateClassConfig>();
            HashSet<string> setNames = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase);
            foreach (ConfigSet set in document.Data.Configs ?? new ObservableCollection<ConfigSet>())
            {
                if (set == null)
                {
                    continue;
                }

                string setName = set.Name ?? string.Empty;
                if (!setNames.Add(setName.Trim()))
                {
                    throw new InvalidDataException("配置集名称不能重复，请先修改重复的名称。");
                }

                ConfigResolution resolution = set.Resolution ?? new ConfigResolution();
                GetOptionSettings option = set.GetOptionFunctionConfig ?? new GetOptionSettings();
                ConfigPoint nextVideo = set.NextVideo ?? new ConfigPoint();
                ConfigPoint exitQuestion = set.ExitQuestion ?? new ConfigPoint();
                ConfigPoint exitTips = set.ExitTips ?? new ConfigPoint();
                ConfigPoint exitVideo = set.ExitVideo ?? new ConfigPoint();
                List<ConfigClass> classes = set.Classes == null
                    ? new List<ConfigClass>()
                    : set.Classes.Where(item => item != null).ToList();
                foreach (ConfigClass item in classes)
                {
                    AutomateClassConfig config = new AutomateClassConfig();
                    config.ID = string.IsNullOrWhiteSpace(item.Id) ? Guid.NewGuid().ToString("D") : item.Id;
                    config.ClassName = item.Name ?? string.Empty;
                    config.SetName = setName;
                    config.RemainingVideoCount = item.Count;
                    config.Point_NextVideo = ToPoint(nextVideo);
                    config.Point_ExitQuestion = ToPoint(exitQuestion);
                    config.Point_ExitTips = ToPoint(exitTips);
                    config.Point_ExitVideo = ToPoint(exitVideo);
                    config.GetOptionFunctionConfig = ToOption(option);
                    config.OcrConfig = coreOcr;
                    config.IsVideoEndFunctionConfig = ToVideoEnd(item.IsVideoEndFunctionConfig);
                    config.Resolution = new 全自动网课核心.Resolution(resolution.Width, resolution.Height);
                    configs.Add(config);
                }
            }

            if (configs.Count == 0)
            {
                throw new InvalidDataException("至少需要一个配置集和一门课程配置，无法保存。");
            }

            try
            {
                return AutomateClassConfigJson.ToConfigJson(configs.ToArray());
            }
            catch (Exception ex)
            {
                throw new InvalidDataException(
                    "配置内容不完整，无法保存。请检查屏幕分辨率、按钮位置、识别区域和结束判断设置。",
                    ex);
            }
        }

        /// <summary>
        /// 使用核心接口读取配置；没有可用配置时返回 null。
        /// </summary>
        public static ConfigDocument Deserialize(string jsonText, IList<string> warnings)
        {
            if (string.IsNullOrWhiteSpace(jsonText))
            {
                return null;
            }

            AutomateClassConfig[] configs;
            try
            {
                configs = AutomateClassConfigJson.ToAutomateClassConfigs(jsonText);
            }
            catch (Exception ex)
            {
                throw new InvalidDataException(
                    "配置文件解析失败。原文件没有被修改，请检查文件内容或恢复备份。",
                    ex);
            }

            if (configs == null || configs.Length == 0)
            {
                return null;
            }

            AutomateClassConfig first = configs[0];
            ConfigDocument document = ConfigDocument.CreateEmpty();
            document.Version = "1.0";
            document.Data.Ocr = ToOcr(first.OcrConfig);

            Dictionary<string, ConfigSet> sets = new Dictionary<string, ConfigSet>(StringComparer.CurrentCulture);
            foreach (AutomateClassConfig config in configs)
            {
                if (config == null)
                {
                    continue;
                }

                string setName = config.SetName ?? string.Empty;
                ConfigSet set;
                if (!sets.TryGetValue(setName, out set))
                {
                    set = CreateSet(config, setName);
                    sets.Add(setName, set);
                    document.Data.Configs.Add(set);
                }

                ConfigClass course = new ConfigClass
                {
                    Id = config.ID ?? string.Empty,
                    Name = config.ClassName ?? string.Empty,
                    Count = config.RemainingVideoCount,
                    IsVideoEndFunctionConfig = ToVideoEndSettings(config.IsVideoEndFunctionConfig)
                };
                set.Classes.Add(course);
            }

            return document;
        }

        private static ConfigSet CreateSet(AutomateClassConfig source, string name)
        {
            GetOptionFunctionConfig option = source.GetOptionFunctionConfig;
            return new ConfigSet
            {
                Name = name,
                Resolution = new ConfigResolution
                {
                    Width = source.Resolution.Width,
                    Height = source.Resolution.Height
                },
                NextVideo = ToConfigPoint(source.Point_NextVideo),
                ExitQuestion = ToConfigPoint(source.Point_ExitQuestion),
                ExitTips = ToConfigPoint(source.Point_ExitTips),
                ExitVideo = ToConfigPoint(source.Point_ExitVideo),
                GetOptionFunctionConfig = new GetOptionSettings
                {
                    Type = (byte)option.GetOptionFunctionType,
                    QuestionNull = option.Point_QuestionNull.HasValue
                        ? ToConfigPoint(option.Point_QuestionNull.Value)
                        : new ConfigPoint(),
                    OcrQuestionArea = option.Rectangle_OcrQuestion.HasValue
                        ? ToConfigRectangle(option.Rectangle_OcrQuestion.Value)
                        : new ConfigRectangle(),
                    OptionArea = option.Rectangle_Option.HasValue
                        ? ToConfigRectangle(option.Rectangle_Option.Value)
                        : new ConfigRectangle()
                }
            };
        }

        private static OcrSettings ToOcr(OcrConfig source)
        {
            return new OcrSettings
            {
                Type = (byte)source.OcrType,
                UmiPath = source.UmiOcrProgramFilePath ?? string.Empty,
                UmiHttpPort = source.UmiHttpPort
            };
        }

        private static VideoEndSettings ToVideoEndSettings(IsVideoEndFunctionConfig source)
        {
            VideoEndSettings settings = new VideoEndSettings
            {
                Type = (byte)source.IsVideoEndFunctionType,
                OcrVideoTime = source.Rectangle_OcrVideoTime.HasValue
                    ? ToConfigRectangle(source.Rectangle_OcrVideoTime.Value)
                    : new ConfigRectangle()
            };

            if (source.VideoEndTexts != null && source.Rectangles_OcrVideoEndText != null)
            {
                int count = Math.Min(source.VideoEndTexts.Length, source.Rectangles_OcrVideoEndText.Length);
                for (int index = 0; index < count; index++)
                {
                    settings.Ends.Add(new VideoEndEntry
                    {
                        Text = source.VideoEndTexts[index] ?? string.Empty,
                        RectOcr = ToConfigRectangle(source.Rectangles_OcrVideoEndText[index])
                    });
                }
            }

            return settings;
        }

        private static GetOptionFunctionConfig ToOption(GetOptionSettings source)
        {
            return new GetOptionFunctionConfig
            {
                GetOptionFunctionType = (GetOptionFunctionType)source.Type,
                Point_QuestionNull = source.QuestionNull == null
                    ? (DrawingPoint?)null
                    : ToPoint(source.QuestionNull),
                Rectangle_OcrQuestion = source.OcrQuestionArea == null
                    ? (DrawingRectangle?)null
                    : ToRectangle(source.OcrQuestionArea),
                Rectangle_Option = source.OptionArea == null
                    ? (DrawingRectangle?)null
                    : ToRectangle(source.OptionArea)
            };
        }

        private static IsVideoEndFunctionConfig ToVideoEnd(VideoEndSettings source)
        {
            VideoEndSettings value = source ?? new VideoEndSettings();
            List<VideoEndEntry> entries = value.Ends == null
                ? new List<VideoEndEntry>()
                : value.Ends.Where(item => item != null).ToList();
            string[] texts = entries.Count == 0
                ? null
                : entries.Select(item => item.Text ?? string.Empty).ToArray();
            DrawingRectangle[] rectangles = entries.Count == 0
                ? null
                : entries.Select(item => ToRectangle(item.RectOcr ?? new ConfigRectangle())).ToArray();

            return new IsVideoEndFunctionConfig
            {
                IsVideoEndFunctionType = (IsVideoEndFunctionType)value.Type,
                VideoEndTexts = texts,
                Rectangles_OcrVideoEndText = rectangles,
                Rectangle_OcrVideoTime = value.OcrVideoTime == null
                    ? (DrawingRectangle?)null
                    : ToRectangle(value.OcrVideoTime)
            };
        }

        private static DrawingPoint ToPoint(ConfigPoint point)
        {
            return new DrawingPoint(point == null ? 0 : point.X, point == null ? 0 : point.Y);
        }

        private static DrawingRectangle ToRectangle(ConfigRectangle rectangle)
        {
            if (rectangle == null)
            {
                return new DrawingRectangle();
            }

            return new DrawingRectangle(rectangle.X, rectangle.Y, rectangle.Width, rectangle.Height);
        }

        private static ConfigPoint ToConfigPoint(DrawingPoint point)
        {
            return new ConfigPoint { X = point.X, Y = point.Y };
        }

        private static ConfigRectangle ToConfigRectangle(DrawingRectangle rectangle)
        {
            return new ConfigRectangle
            {
                X = rectangle.X,
                Y = rectangle.Y,
                Width = rectangle.Width,
                Height = rectangle.Height
            };
        }
    }
}
