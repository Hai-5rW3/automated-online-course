using System;
using System.Collections.ObjectModel;

namespace 全自动网课WPF.Models
{
    /// <summary>
    /// 创建默认配置与设计时示例数据。
    /// 该类不执行文件读写，因此可被设计器直接调用。
    /// </summary>
    public static class ConfigDocumentFactory
    {
        /// <summary>
        /// 创建运行时的默认配置。
        /// </summary>
        /// <param name="screenWidth">主屏宽度。</param>
        /// <param name="screenHeight">主屏高度。</param>
        /// <param name="defaultUmiPath">已确认存在的 Umi-OCR 完整路径；不存在时传 null 或空。</param>
        public static ConfigDocument CreateDefault(int screenWidth, int screenHeight, string defaultUmiPath)
        {
            ConfigDocument document = ConfigDocument.CreateEmpty();
            document.Version = "1.0";
            document.Data.Ocr = new OcrSettings
            {
                Type = 0,
                UmiPath = defaultUmiPath ?? string.Empty,
                UmiHttpPort = AppOptions.DefaultUmiPort
            };

            ConfigSet set = CreateConfigSet("新建配置集", screenWidth, screenHeight);
            set.Classes.Add(CreateConfigClass(AppOptions.CourseNames[0]));
            document.Data.Configs.Add(set);
            return document;
        }

        /// <summary>
        /// 创建配置集，并填入可用于编辑的默认值。
        /// </summary>
        public static ConfigSet CreateConfigSet(string name, int screenWidth, int screenHeight)
        {
            if (screenWidth <= 0)
            {
                screenWidth = 1920;
            }

            if (screenHeight <= 0)
            {
                screenHeight = 1080;
            }

            return new ConfigSet
            {
                Name = name,
                Resolution = new ConfigResolution { Width = screenWidth, Height = screenHeight },
                NextVideo = new ConfigPoint(),
                ExitQuestion = new ConfigPoint(),
                ExitTips = new ConfigPoint(),
                ExitVideo = new ConfigPoint(),
                GetOptionFunctionConfig = new GetOptionSettings
                {
                    Type = 255,
                    QuestionNull = new ConfigPoint(),
                    OcrQuestionArea = new ConfigRectangle(),
                    OptionArea = new ConfigRectangle()
                },
                Classes = new ObservableCollection<ConfigClass>()
            };
        }

        /// <summary>
        /// 创建一门具体课程，填入一个可编辑的结束语区域占位值。
        /// 占位值只保证结构完整，实际坐标需要用户在界面中重新设置。
        /// </summary>
        public static ConfigClass CreateConfigClass(string name)
        {
            VideoEndSettings videoEnd = new VideoEndSettings
            {
                Type = 1,
                OcrVideoTime = new ConfigRectangle(),
                Ends = new ObservableCollection<VideoEndEntry>
                {
                    new VideoEndEntry
                    {
                        Text = AppOptions.VideoEndTexts[0],
                        RectOcr = new ConfigRectangle { X = 0, Y = 0, Width = 100, Height = 40 }
                    }
                }
            };

            return new ConfigClass
            {
                Id = Guid.NewGuid().ToString("D"),
                Name = string.IsNullOrWhiteSpace(name) ? AppOptions.CourseNames[0] : name,
                Count = 100,
                IsVideoEndFunctionConfig = videoEnd
            };
        }

        /// <summary>
        /// 创建设计时示例配置。数值参考现有 config.json，便于设计器预览真实布局。
        /// </summary>
        public static ConfigDocument CreateDesignDocument()
        {
            ConfigDocument document = ConfigDocument.CreateEmpty();
            document.Version = "1.0";
            document.Data.Ocr = new OcrSettings
            {
                Type = 0,
                UmiPath = @"D:\SoftwareA\Umi-OCR_Paddle_v2.1.5\Umi-OCR.exe",
                UmiHttpPort = 1224
            };

            ConfigSet edge = new ConfigSet
            {
                Name = "Edge 浏览器 · 2K",
                Resolution = new ConfigResolution { Width = 2560, Height = 1600 },
                NextVideo = new ConfigPoint { X = 108, Y = 1437 },
                ExitQuestion = new ConfigPoint { X = 1283, Y = 1166 },
                ExitTips = new ConfigPoint { X = 1507, Y = 753 },
                ExitVideo = new ConfigPoint { X = 159, Y = 222 },
                GetOptionFunctionConfig = new GetOptionSettings
                {
                    Type = 255,
                    QuestionNull = new ConfigPoint { X = 872, Y = 625 },
                    OcrQuestionArea = new ConfigRectangle { X = 822, Y = 648, Width = 920, Height = 550 },
                    OptionArea = new ConfigRectangle { X = 991, Y = 660, Width = 42, Height = 546 }
                }
            };
            edge.Classes.Add(new ConfigClass
            {
                Id = "6b2d6917-b4e4-4a14-83aa-03efa8148404",
                Name = "职业生涯规划",
                Count = 1000,
                IsVideoEndFunctionConfig = new VideoEndSettings
                {
                    Type = 255,
                    OcrVideoTime = new ConfigRectangle { X = 192, Y = 1411, Width = 174, Height = 42 },
                    Ends = new ObservableCollection<VideoEndEntry>
                    {
                        new VideoEndEntry
                        {
                            Text = "温情·唯美·理性",
                            RectOcr = new ConfigRectangle { X = 440, Y = 1239, Width = 276, Height = 46 }
                        },
                        new VideoEndEntry
                        {
                            Text = "温情·唯美·理性",
                            RectOcr = new ConfigRectangle { X = 789, Y = 1088, Width = 464, Height = 53 }
                        }
                    }
                }
            });
            document.Data.Configs.Add(edge);

            ConfigSet chrome = new ConfigSet
            {
                Name = "Chrome 浏览器 · 1080P",
                Resolution = new ConfigResolution { Width = 1920, Height = 1080 },
                NextVideo = new ConfigPoint { X = 90, Y = 1010 },
                ExitQuestion = new ConfigPoint { X = 960, Y = 760 },
                ExitTips = new ConfigPoint { X = 1120, Y = 520 },
                ExitVideo = new ConfigPoint { X = 120, Y = 160 },
                GetOptionFunctionConfig = new GetOptionSettings
                {
                    Type = 1,
                    QuestionNull = new ConfigPoint { X = 620, Y = 430 },
                    OcrQuestionArea = new ConfigRectangle { X = 640, Y = 300, Width = 680, Height = 430 },
                    OptionArea = new ConfigRectangle { X = 760, Y = 460, Width = 40, Height = 300 }
                }
            };
            chrome.Classes.Add(new ConfigClass
            {
                Id = "a3a1b0e2-70bc-4aa6-96ac-2d8f7a9c2d10",
                Name = "军事理论-综合版",
                Count = 320,
                IsVideoEndFunctionConfig = new VideoEndSettings
                {
                    Type = 1,
                    OcrVideoTime = new ConfigRectangle { X = 40, Y = 980, Width = 160, Height = 40 },
                    Ends = new ObservableCollection<VideoEndEntry>
                    {
                        new VideoEndEntry
                        {
                            Text = "知到APP",
                            RectOcr = new ConfigRectangle { X = 320, Y = 900, Width = 300, Height = 50 }
                        }
                    }
                }
            });
            document.Data.Configs.Add(chrome);

            return document;
        }

        /// <summary>
        /// 深拷贝一个配置集，避免同一对象被多个界面位置共享。
        /// </summary>
        public static ConfigSet CloneSet(ConfigSet source)
        {
            if (source == null)
            {
                return null;
            }

            ConfigSet copy = new ConfigSet
            {
                Name = source.Name,
                Resolution = CloneResolution(source.Resolution),
                NextVideo = ClonePoint(source.NextVideo),
                ExitQuestion = ClonePoint(source.ExitQuestion),
                ExitTips = ClonePoint(source.ExitTips),
                ExitVideo = ClonePoint(source.ExitVideo),
                GetOptionFunctionConfig = new GetOptionSettings
                {
                    Type = source.GetOptionFunctionConfig == null ? (byte)255 : source.GetOptionFunctionConfig.Type,
                    QuestionNull = ClonePoint(source.GetOptionFunctionConfig == null ? null : source.GetOptionFunctionConfig.QuestionNull),
                    OcrQuestionArea = CloneRectangle(source.GetOptionFunctionConfig == null ? null : source.GetOptionFunctionConfig.OcrQuestionArea),
                    OptionArea = CloneRectangle(source.GetOptionFunctionConfig == null ? null : source.GetOptionFunctionConfig.OptionArea)
                }
            };

            if (source.Classes != null)
            {
                foreach (ConfigClass item in source.Classes)
                {
                    copy.Classes.Add(CloneClass(item));
                }
            }

            return copy;
        }

        /// <summary>
        /// 深拷贝一门具体课程。
        /// </summary>
        public static ConfigClass CloneClass(ConfigClass source)
        {
            if (source == null)
            {
                return null;
            }

            VideoEndSettings videoEnd = new VideoEndSettings
            {
                Type = source.IsVideoEndFunctionConfig == null ? (byte)1 : source.IsVideoEndFunctionConfig.Type,
                OcrVideoTime = CloneRectangle(source.IsVideoEndFunctionConfig == null ? null : source.IsVideoEndFunctionConfig.OcrVideoTime)
            };
            if (source.IsVideoEndFunctionConfig != null && source.IsVideoEndFunctionConfig.Ends != null)
            {
                foreach (VideoEndEntry entry in source.IsVideoEndFunctionConfig.Ends)
                {
                    videoEnd.Ends.Add(new VideoEndEntry
                    {
                        Text = entry == null ? string.Empty : entry.Text,
                        RectOcr = CloneRectangle(entry == null ? null : entry.RectOcr)
                    });
                }
            }

            return new ConfigClass
            {
                Id = string.IsNullOrWhiteSpace(source.Id) ? Guid.NewGuid().ToString("D") : source.Id,
                Name = source.Name,
                Count = source.Count,
                IsVideoEndFunctionConfig = videoEnd
            };
        }

        private static ConfigPoint ClonePoint(ConfigPoint source)
        {
            return source == null
                ? new ConfigPoint()
                : new ConfigPoint { X = source.X, Y = source.Y };
        }

        private static ConfigRectangle CloneRectangle(ConfigRectangle source)
        {
            return source == null
                ? new ConfigRectangle()
                : new ConfigRectangle { X = source.X, Y = source.Y, Width = source.Width, Height = source.Height };
        }

        private static ConfigResolution CloneResolution(ConfigResolution source)
        {
            return source == null
                ? new ConfigResolution()
                : new ConfigResolution { Width = source.Width, Height = source.Height };
        }
    }
}
