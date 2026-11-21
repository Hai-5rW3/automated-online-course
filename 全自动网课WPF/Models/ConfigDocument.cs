using System.Collections.ObjectModel;

namespace 全自动网课WPF.Models
{
    /// <summary>
    /// config.json 的根对象。
    /// JSON 路径：根节点，包含 version 与 data。
    /// </summary>
    public sealed class ConfigDocument : ObservableObject
    {
        private string version = "1.0";
        private ConfigData data = new ConfigData();

        /// <summary>
        /// 配置格式版本。核心当前只接受 1.0。
        /// </summary>
        public string Version
        {
            get { return version; }
            set { SetField(ref version, value); }
        }

        /// <summary>
        /// 全局配置数据。JSON 路径：data。
        /// </summary>
        public ConfigData Data
        {
            get { return data; }
            set
            {
                if (SetField(ref data, value))
                {
                    OnPropertyChanged("Ocr");
                    OnPropertyChanged("Sets");
                }
            }
        }

        /// <summary>
        /// 创建一个结构完整、内容为空的对象。
        /// </summary>
        public static ConfigDocument CreateEmpty()
        {
            ConfigDocument document = new ConfigDocument();
            document.Data = new ConfigData();
            return document;
        }
    }

    /// <summary>
    /// 全局配置 data。
    /// 这里的设置对整个 config.json 生效，所有配置集共享同一个 OCR 引擎。
    /// </summary>
    public sealed class ConfigData : ObservableObject
    {
        private OcrSettings ocr = new OcrSettings();
        private ObservableCollection<ConfigSet> configs = new ObservableCollection<ConfigSet>();

        /// <summary>
        /// OCR 全局设置。JSON 路径：data.ocr。
        /// </summary>
        public OcrSettings Ocr
        {
            get { return ocr; }
            set { SetField(ref ocr, value); }
        }

        /// <summary>
        /// 配置集集合。JSON 路径：data.configs。
        /// </summary>
        public ObservableCollection<ConfigSet> Configs
        {
            get { return configs; }
            set { SetField(ref configs, value); }
        }
    }

    /// <summary>
    /// 全局 OCR 配置。JSON 路径：data.ocr。
    /// type：0 = Umi-OCR，1 = Windows OCR。
    /// </summary>
    public sealed class OcrSettings : ObservableObject
    {
        private byte type;
        private string umiPath = string.Empty;
        private ushort? umiHttpPort = 1224;

        /// <summary>
        /// OCR 类型。0 = Umi-OCR，1 = Windows OCR。
        /// </summary>
        public byte Type
        {
            get { return type; }
            set
            {
                if (SetField(ref type, value))
                {
                    OnPropertyChanged("UseUmiOcr");
                    OnPropertyChanged("UseWinOcr");
                    OnPropertyChanged("IsUmiOcr");
                    OnPropertyChanged("IsWinOcr");
                    OnPropertyChanged("TypeDisplay");
                }
            }
        }

        /// <summary>
        /// Umi-OCR 程序路径。仅当 <see cref="Type"/> 为 0 时参与运行。
        /// </summary>
        public string UmiPath
        {
            get { return umiPath; }
            set { SetField(ref umiPath, value); }
        }

        /// <summary>
        /// Umi-OCR 本地 HTTP 端口。仅当 <see cref="Type"/> 为 0 时参与运行。
        /// </summary>
        public ushort? UmiHttpPort
        {
            get { return umiHttpPort; }
            set
            {
                if (SetField(ref umiHttpPort, value))
                {
                    OnPropertyChanged("PortDisplay");
                }
            }
        }

        /// <summary>
        /// 是否选择 Umi-OCR。用于 RadioButton 双向绑定。
        /// </summary>
        public bool UseUmiOcr
        {
            get { return Type == 0; }
            set
            {
                if (value && Type != 0)
                {
                    Type = 0;
                }
            }
        }

        /// <summary>
        /// 是否选择 Windows OCR。用于 RadioButton 双向绑定。
        /// </summary>
        public bool UseWinOcr
        {
            get { return Type == 1; }
            set
            {
                if (value && Type != 1)
                {
                    Type = 1;
                }
            }
        }

        /// <summary>
        /// 当前是否为 Umi-OCR。
        /// </summary>
        public bool IsUmiOcr
        {
            get { return Type == 0; }
        }

        /// <summary>
        /// 当前是否为 Windows OCR。
        /// </summary>
        public bool IsWinOcr
        {
            get { return Type == 1; }
        }

        /// <summary>
        /// 当前 OCR 类型的显示文本。
        /// </summary>
        public string TypeDisplay
        {
            get { return Type == 1 ? "Windows 自带识别" : "Umi-OCR"; }
        }

        /// <summary>
        /// 端口的显示文本。
        /// </summary>
        public string PortDisplay
        {
            get { return UmiHttpPort.HasValue ? UmiHttpPort.Value.ToString() : "未设置"; }
        }
    }

    /// <summary>
    /// 一个配置集。JSON 路径：data.configs[]。
    /// 同一配置集内的课程共享分辨率、按钮坐标和取选项方式。
    /// </summary>
    public sealed class ConfigSet : ObservableObject
    {
        private string name = string.Empty;
        private ConfigResolution resolution = new ConfigResolution();
        private ConfigPoint nextVideo = new ConfigPoint();
        private ConfigPoint exitQuestion = new ConfigPoint();
        private ConfigPoint exitTips = new ConfigPoint();
        private ConfigPoint exitVideo = new ConfigPoint();
        private GetOptionSettings getOptionFunctionConfig = new GetOptionSettings();
        private ObservableCollection<ConfigClass> classes = new ObservableCollection<ConfigClass>();
        private bool isSelected;
        private bool isExpanded = true;

        /// <summary>
        /// 是否在左侧配置树中选中。仅用于界面状态，不写入配置文件。
        /// </summary>
        public bool IsSelected
        {
            get { return isSelected; }
            set { SetField(ref isSelected, value); }
        }

        /// <summary>
        /// 是否在左侧配置树中展开。仅用于界面状态，不写入配置文件。
        /// </summary>
        public bool IsExpanded
        {
            get { return isExpanded; }
            set { SetField(ref isExpanded, value); }
        }

        /// <summary>
        /// 配置集名称。JSON 路径：data.configs[].name。
        /// </summary>
        public string Name
        {
            get { return name; }
            set
            {
                if (SetField(ref name, value))
                {
                    OnPropertyChanged("DisplayName");
                }
            }
        }

        /// <summary>
        /// 屏幕分辨率。JSON 路径：data.configs[].resolution。
        /// </summary>
        public ConfigResolution Resolution
        {
            get { return resolution; }
            set { SetField(ref resolution, value); }
        }

        /// <summary>
        /// “下一个视频”按钮坐标。JSON 路径：data.configs[].nextVideo。
        /// </summary>
        public ConfigPoint NextVideo
        {
            get { return nextVideo; }
            set { SetField(ref nextVideo, value); }
        }

        /// <summary>
        /// 关闭答题窗口按钮坐标。JSON 路径：data.configs[].exitQuestion。
        /// </summary>
        public ConfigPoint ExitQuestion
        {
            get { return exitQuestion; }
            set { SetField(ref exitQuestion, value); }
        }

        /// <summary>
        /// 关闭提示窗口按钮坐标。JSON 路径：data.configs[].exitTips。
        /// </summary>
        public ConfigPoint ExitTips
        {
            get { return exitTips; }
            set { SetField(ref exitTips, value); }
        }

        /// <summary>
        /// 关闭视频（退出课堂）按钮坐标。JSON 路径：data.configs[].exitVideo。
        /// </summary>
        public ConfigPoint ExitVideo
        {
            get { return exitVideo; }
            set { SetField(ref exitVideo, value); }
        }

        /// <summary>
        /// 获取选项位置的方式及其区域。JSON 路径：data.configs[].getOptionFunctionConfig。
        /// </summary>
        public GetOptionSettings GetOptionFunctionConfig
        {
            get { return getOptionFunctionConfig; }
            set { SetField(ref getOptionFunctionConfig, value); }
        }

        /// <summary>
        /// 配置集内的具体课程。JSON 路径：data.configs[].classes。
        /// </summary>
        public ObservableCollection<ConfigClass> Classes
        {
            get { return classes; }
            set { SetField(ref classes, value); }
        }

        /// <summary>
        /// 界面显示名称。
        /// </summary>
        public string DisplayName
        {
            get { return string.IsNullOrWhiteSpace(Name) ? "未命名配置集" : Name; }
        }

        /// <summary>
        /// 分辨率显示文本。
        /// </summary>
        public string ResolutionText
        {
            get { return Resolution == null ? "未设置分辨率" : Resolution.DisplayText; }
        }
    }

    /// <summary>
    /// 屏幕分辨率。JSON 路径：data.configs[].resolution。
    /// </summary>
    public sealed class ConfigResolution : ObservableObject
    {
        private int width;
        private int height;

        /// <summary>
        /// 屏幕宽度（物理像素）。
        /// </summary>
        public int Width
        {
            get { return width; }
            set
            {
                if (SetField(ref width, value))
                {
                    OnPropertyChanged("DisplayText");
                    OnPropertyChanged("IsValid");
                }
            }
        }

        /// <summary>
        /// 屏幕高度（物理像素）。
        /// </summary>
        public int Height
        {
            get { return height; }
            set
            {
                if (SetField(ref height, value))
                {
                    OnPropertyChanged("DisplayText");
                    OnPropertyChanged("IsValid");
                }
            }
        }

        /// <summary>
        /// 分辨率是否有效。
        /// </summary>
        public bool IsValid
        {
            get { return Width > 0 && Height > 0; }
        }

        /// <summary>
        /// 界面显示文本。
        /// </summary>
        public string DisplayText
        {
            get { return string.Format("{0} × {1}", Width, Height); }
        }
    }

    /// <summary>
    /// 屏幕坐标点。JSON 路径中的 nextVideo / exitQuestion / exitTips / exitVideo。
    /// </summary>
    public sealed class ConfigPoint : ObservableObject
    {
        private int x;
        private int y;

        /// <summary>
        /// 横坐标（物理像素）。
        /// </summary>
        public int X
        {
            get { return x; }
            set
            {
                if (SetField(ref x, value))
                {
                    OnPropertyChanged("DisplayText");
                }
            }
        }

        /// <summary>
        /// 纵坐标（物理像素）。
        /// </summary>
        public int Y
        {
            get { return y; }
            set
            {
                if (SetField(ref y, value))
                {
                    OnPropertyChanged("DisplayText");
                }
            }
        }

        /// <summary>
        /// 界面显示文本。
        /// </summary>
        public string DisplayText
        {
            get { return string.Format("{0}, {1}", X, Y); }
        }
    }

    /// <summary>
    /// 屏幕矩形区域。JSON 路径中的各种区域与 rectOcr。
    /// 坐标单位是物理像素。
    /// </summary>
    public sealed class ConfigRectangle : ObservableObject
    {
        private int x;
        private int y;
        private int width;
        private int height;

        /// <summary>
        /// 左上角横坐标。
        /// </summary>
        public int X
        {
            get { return x; }
            set
            {
                if (SetField(ref x, value))
                {
                    OnPropertyChanged("DisplayText");
                    OnPropertyChanged("Right");
                }
            }
        }

        /// <summary>
        /// 左上角纵坐标。
        /// </summary>
        public int Y
        {
            get { return y; }
            set
            {
                if (SetField(ref y, value))
                {
                    OnPropertyChanged("DisplayText");
                    OnPropertyChanged("Bottom");
                }
            }
        }

        /// <summary>
        /// 宽度。
        /// </summary>
        public int Width
        {
            get { return width; }
            set
            {
                if (SetField(ref width, value))
                {
                    OnPropertyChanged("DisplayText");
                    OnPropertyChanged("Right");
                    OnPropertyChanged("IsValid");
                }
            }
        }

        /// <summary>
        /// 高度。
        /// </summary>
        public int Height
        {
            get { return height; }
            set
            {
                if (SetField(ref height, value))
                {
                    OnPropertyChanged("DisplayText");
                    OnPropertyChanged("Bottom");
                    OnPropertyChanged("IsValid");
                }
            }
        }

        /// <summary>
        /// 右边界。
        /// </summary>
        public int Right
        {
            get { return X + Width; }
        }

        /// <summary>
        /// 下边界。
        /// </summary>
        public int Bottom
        {
            get { return Y + Height; }
        }

        /// <summary>
        /// 区域是否有效（宽高大于 0）。
        /// </summary>
        public bool IsValid
        {
            get { return Width > 0 && Height > 0; }
        }

        /// <summary>
        /// 界面显示文本。
        /// </summary>
        public string DisplayText
        {
            get { return string.Format("{0}, {1}  ({2} × {3})", X, Y, Width, Height); }
        }
    }

    /// <summary>
    /// 获取选项位置的方式。JSON 路径：data.configs[].getOptionFunctionConfig。
    /// type：0 = 鼠标指针，1 = OCR 答题区域，255 = 按顺序全部尝试。
    /// </summary>
    public sealed class GetOptionSettings : ObservableObject
    {
        private byte type;
        private ConfigPoint questionNull = new ConfigPoint();
        private ConfigRectangle ocrQuestionArea = new ConfigRectangle();
        private ConfigRectangle optionArea = new ConfigRectangle();

        /// <summary>
        /// 获取选项位置的方式。
        /// </summary>
        public byte Type
        {
            get { return type; }
            set
            {
                if (SetField(ref type, value))
                {
                    OnPropertyChanged("TypeDisplay");
                    OnPropertyChanged("UsesQuestionBlank");
                    OnPropertyChanged("UsesOcrQuestionArea");
                    OnPropertyChanged("UsesOptionArea");
                }
            }
        }

        /// <summary>
        /// 答题窗口空白位置。JSON 路径：questionNull。
        /// </summary>
        public ConfigPoint QuestionNull
        {
            get { return questionNull; }
            set { SetField(ref questionNull, value); }
        }

        /// <summary>
        /// 答题窗口 OCR 区域。JSON 路径：ocrQuestionArea。
        /// </summary>
        public ConfigRectangle OcrQuestionArea
        {
            get { return ocrQuestionArea; }
            set { SetField(ref ocrQuestionArea, value); }
        }

        /// <summary>
        /// 选项区域。JSON 路径：optionArea。
        /// </summary>
        public ConfigRectangle OptionArea
        {
            get { return optionArea; }
            set { SetField(ref optionArea, value); }
        }

        /// <summary>
        /// 当前方式的显示文本。
        /// </summary>
        public string TypeDisplay
        {
            get
            {
                switch (Type)
                {
                    case 0: return "使用鼠标指针判断";
                    case 1: return "通过答题区域识别";
                    case 255: return "自动尝试全部方式";
                    default: return "未知方式（" + Type + "）";
                }
            }
        }

        /// <summary>
        /// 当前方式是否使用答题窗口空白位置。
        /// </summary>
        public bool UsesQuestionBlank
        {
            get { return Type == 0 || Type == 255; }
        }

        /// <summary>
        /// 当前方式是否使用答题区域 OCR。
        /// </summary>
        public bool UsesOcrQuestionArea
        {
            get { return Type == 1 || Type == 255; }
        }

        /// <summary>
        /// 当前方式是否使用选项区域。
        /// </summary>
        public bool UsesOptionArea
        {
            get { return Type == 0 || Type == 255; }
        }
    }

    /// <summary>
    /// 一门具体课程。JSON 路径：data.configs[].classes[]。
    /// </summary>
    public sealed class ConfigClass : ObservableObject
    {
        private string id = string.Empty;
        private string name = string.Empty;
        private int count = 100;
        private VideoEndSettings isVideoEndFunctionConfig = new VideoEndSettings();
        private bool isSelected;
        private bool isExpanded;

        /// <summary>
        /// 是否在左侧配置树中选中。仅用于界面状态，不写入配置文件。
        /// </summary>
        public bool IsSelected
        {
            get { return isSelected; }
            set { SetField(ref isSelected, value); }
        }

        /// <summary>
        /// 是否在左侧配置树中展开。课程配置没有子节点，该属性仅用于统一的树模板。
        /// </summary>
        public bool IsExpanded
        {
            get { return isExpanded; }
            set { SetField(ref isExpanded, value); }
        }

        /// <summary>
        /// 课程唯一标识。JSON 路径：data.configs[].classes[].id。
        /// </summary>
        public string Id
        {
            get { return id; }
            set { SetField(ref id, value); }
        }

        /// <summary>
        /// 课程名称。可下拉选择，也可自由输入。
        /// JSON 路径：data.configs[].classes[].name。
        /// </summary>
        public string Name
        {
            get { return name; }
            set
            {
                if (SetField(ref name, value))
                {
                    OnPropertyChanged("DisplayName");
                }
            }
        }

        /// <summary>
        /// 剩余要观看的视频数量。JSON 路径：data.configs[].classes[].count。
        /// </summary>
        public int Count
        {
            get { return count; }
            set { SetField(ref count, value); }
        }

        /// <summary>
        /// 视频结束判断配置。JSON 路径：data.configs[].classes[].isVideoEndFunctionConfig。
        /// </summary>
        public VideoEndSettings IsVideoEndFunctionConfig
        {
            get { return isVideoEndFunctionConfig; }
            set { SetField(ref isVideoEndFunctionConfig, value); }
        }

        /// <summary>
        /// 界面显示名称。
        /// </summary>
        public string DisplayName
        {
            get { return string.IsNullOrWhiteSpace(Name) ? "未命名课程" : Name; }
        }
    }

    /// <summary>
    /// 判断视频结束的方法。JSON 路径：...classes[].isVideoEndFunctionConfig。
    /// type：0 = 左下角时间，1 = 结束语 OCR，10 = 超时，255 = 按顺序全部尝试。
    /// </summary>
    public sealed class VideoEndSettings : ObservableObject
    {
        private byte type;
        private ObservableCollection<VideoEndEntry> ends = new ObservableCollection<VideoEndEntry>();
        private ConfigRectangle ocrVideoTime = new ConfigRectangle();

        /// <summary>
        /// 判断视频结束的方法。
        /// </summary>
        public byte Type
        {
            get { return type; }
            set
            {
                if (SetField(ref type, value))
                {
                    OnPropertyChanged("TypeDisplay");
                    OnPropertyChanged("UsesEnds");
                    OnPropertyChanged("UsesVideoTime");
                }
            }
        }

        /// <summary>
        /// 结束语区域与文本列表。JSON 路径：ends。
        /// </summary>
        public ObservableCollection<VideoEndEntry> Ends
        {
            get { return ends; }
            set { SetField(ref ends, value); }
        }

        /// <summary>
        /// 视频左下角时间区域。JSON 路径：ocrVideoTime。
        /// </summary>
        public ConfigRectangle OcrVideoTime
        {
            get { return ocrVideoTime; }
            set { SetField(ref ocrVideoTime, value); }
        }

        /// <summary>
        /// 当前方式的显示文本。
        /// </summary>
        public string TypeDisplay
        {
            get
            {
                switch (Type)
                {
                    case 0: return "识别视频左下角时间";
                    case 1: return "识别视频结束语";
                    case 10: return "达到最长播放时长";
                    case 255: return "自动尝试全部方式";
                    default: return "未知方式（" + Type + "）";
                }
            }
        }

        /// <summary>
        /// 当前方式是否使用结束语列表。
        /// </summary>
        public bool UsesEnds
        {
            get { return Type == 1 || Type == 255; }
        }

        /// <summary>
        /// 当前方式是否使用左下角时间区域。
        /// </summary>
        public bool UsesVideoTime
        {
            get { return Type == 0 || Type == 255; }
        }
    }

    /// <summary>
    /// 一条结束语及其 OCR 区域。JSON 路径：...isVideoEndFunctionConfig.ends[]。
    /// </summary>
    public sealed class VideoEndEntry : ObservableObject
    {
        private string text = string.Empty;
        private ConfigRectangle rectOcr = new ConfigRectangle();

        /// <summary>
        /// 结束语文本。可下拉选择，也可自由输入。JSON 路径：text。
        /// </summary>
        public string Text
        {
            get { return text; }
            set
            {
                if (SetField(ref text, value))
                {
                    OnPropertyChanged("DisplayText");
                }
            }
        }

        /// <summary>
        /// 结束语 OCR 区域。JSON 路径：rectOcr。
        /// </summary>
        public ConfigRectangle RectOcr
        {
            get { return rectOcr; }
            set { SetField(ref rectOcr, value); }
        }

        /// <summary>
        /// 界面显示文本。
        /// </summary>
        public string DisplayText
        {
            get { return string.IsNullOrWhiteSpace(Text) ? "未填写结束语" : Text; }
        }
    }
}
