using System;

namespace 全自动网课WPF.Models
{
    /// <summary>
    /// 界面中使用的可编辑下拉选项与默认值。
    /// 这些常量只描述“界面建议”，不会限制用户输入自定义文本。
    /// </summary>
    public static class AppOptions
    {
        /// <summary>
        /// 默认的 Umi-OCR 相对路径。
        /// </summary>
        public const string DefaultUmiRelativePath = ".\\Umi-OCR.exe";

        /// <summary>
        /// 默认的 Umi-OCR HTTP 端口。
        /// </summary>
        public const ushort DefaultUmiPort = 1224;

        /// <summary>
        /// 课程名称预设选项。下拉框允许输入任意自定义名称。
        /// </summary>
        public static readonly string[] CourseNames =
        {
            "大学生心理健康",
            "职业生涯规划",
            "太极之从零开始（双语）",
            "军事理论-综合版"
        };

        /// <summary>
        /// 常见屏幕分辨率预设。下拉框允许输入其他自定义分辨率。
        /// </summary>
        public static readonly string[] ResolutionPresets =
        {
            "1280×720",
            "1366×768",
            "1440×900",
            "1600×900",
            "1680×1050",
            "1920×1080",
            "1920×1200",
            "2560×1440",
            "2560×1600",
            "3840×2160"
        };

        /// <summary>
        /// 视频结束语预设选项。下拉框允许输入任意自定义结束语。
        /// </summary>
        public static readonly string[] VideoEndTexts =
        {
            "本视频中部分所用图片、视频等资料来自网络，仅做教学使用",
            "温情·唯美·理性",
            "缘于学分课，一路永相随",
            "知到APP",
            "EAST CHINA UNIVERSITY OF TECHNOLOGY",
            "东华理工大学"
        };

        /// <summary>
        /// 文字识别方式的预设项。Value 与核心类型的数值一致。
        /// </summary>
        public static readonly OptionItem<byte>[] OcrTypes =
        {
            new OptionItem<byte>(0, "Umi-OCR（推荐）"),
            new OptionItem<byte>(1, "Windows 自带识别（准确率较低）")
        };

        /// <summary>
        /// 获取选项方式的预设项。Value 与核心枚举的数值一致。
        /// </summary>
        public static readonly OptionItem<byte>[] GetOptionTypes =
        {
            new OptionItem<byte>(0, "使用鼠标指针判断"),
            new OptionItem<byte>(1, "通过答题区域识别"),
            new OptionItem<byte>(255, "自动尝试全部方式")
        };

        /// <summary>
        /// 视频结束判断方式的预设项。Value 与核心枚举的数值一致。
        /// </summary>
        public static readonly OptionItem<byte>[] VideoEndTypes =
        {
            new OptionItem<byte>(0, "识别视频左下角时间"),
            new OptionItem<byte>(1, "识别视频结束语"),
            new OptionItem<byte>(10, "达到最长播放时长"),
            new OptionItem<byte>(255, "自动尝试全部方式")
        };

        /// <summary>
        /// 旧版课程类型到新课程名称的映射。
        /// 旧版只有 3 种课程类型，编号来自 WinForms 的 nextTextss 数组下标。
        /// </summary>
        public static string GetCourseNameByLegacyType(int legacyType)
        {
            switch (legacyType)
            {
                case 0: return CourseNames[0];
                case 1: return CourseNames[1];
                case 2: return CourseNames[2];
                default: return "未知课程类型";
            }
        }

        /// <summary>
        /// 旧版课程类型到主结束语的映射。
        /// 旧版同一类型包含多条模糊匹配变体，这里使用最完整、最易读的主结束语。
        /// </summary>
        public static string GetPrimaryEndTextByLegacyType(int legacyType)
        {
            switch (legacyType)
            {
                case 0: return VideoEndTexts[0];
                case 1: return VideoEndTexts[1];
                case 2: return VideoEndTexts[4];
                default: return string.Empty;
            }
        }

        /// <summary>
        /// 判断路径是否等同于默认相对路径。
        /// </summary>
        public static bool IsDefaultUmiPathLiteral(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return false;
            }

            string normalized = path.Trim().Replace('/', '\\');
            while (normalized.StartsWith(".\\", StringComparison.Ordinal))
            {
                normalized = normalized.Substring(2);
            }

            return string.Equals(normalized, "Umi-OCR.exe", StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    /// 下拉选项包装项。
    /// </summary>
    /// <typeparam name="T">值类型。</typeparam>
    public sealed class OptionItem<T>
    {
        /// <summary>
        /// 初始化 <see cref="OptionItem{T}"/> 的新实例。
        /// </summary>
        public OptionItem(T value, string text)
        {
            Value = value;
            Text = text ?? string.Empty;
        }

        /// <summary>
        /// 选项值。
        /// </summary>
        public T Value { get; private set; }

        /// <summary>
        /// 界面显示文本。
        /// </summary>
        public string Text { get; private set; }

        /// <summary>
        /// 返回界面显示文本。
        /// </summary>
        public override string ToString()
        {
            return Text;
        }
    }
}
