using System;
using System.Collections.Generic;
using System.Drawing;

namespace 全自动网课核心
{
    /// <summary>
    /// 课程类型。枚举的底层值与 <see cref="AutomateClass"/> 中的结束语规则数组下标一一对应，
    /// 界面只显示可读名称，不向用户暴露编号。
    /// </summary>
    public enum CourseType
    {
        /// <summary>大学生心理健康。</summary>
        PsychologicalHealth = 0,
        /// <summary>职业生涯规划。</summary>
        CareerPlanning = 1,
        /// <summary>太极之从零开始。</summary>
        TaiChiFromZero = 2
    }

    /// <summary>
    /// OCR 识别方式。
    /// </summary>
    public enum OcrEngineType
    {
        /// <summary>使用 Windows 内置 OCR，不需要 Umi-OCR。</summary>
        WindowsOcr = 0,
        /// <summary>调用外部的 Umi-OCR 程序。</summary>
        UmiOcr = 1
    }

    /// <summary>
    /// 枚举的界面显示名称。
    /// </summary>
    public static class EnumText
    {
        /// <summary>
        /// 获取课程类型的中文名称。
        /// </summary>
        public static string GetDisplayName(CourseType value)
        {
            switch (value)
            {
                case CourseType.PsychologicalHealth: return "大学生心理健康";
                case CourseType.CareerPlanning: return "职业生涯规划";
                case CourseType.TaiChiFromZero: return "太极之从零开始";
                default: return "未知课程类型";
            }
        }

        /// <summary>
        /// 获取 OCR 识别方式的中文名称。
        /// </summary>
        public static string GetDisplayName(OcrEngineType value)
        {
            switch (value)
            {
                case OcrEngineType.WindowsOcr: return "Windows OCR（系统内置）";
                case OcrEngineType.UmiOcr: return "Umi-OCR（外部程序）";
                default: return "未知识别方式";
            }
        }
    }

    /// <summary>
    /// 用于 ComboBox 的枚举包装项。界面只显示 <see cref="Text"/>，不显示枚举数值。
    /// </summary>
    /// <typeparam name="T">枚举类型。</typeparam>
    public sealed class EnumOption<T> where T : struct
    {
        /// <summary>
        /// 初始化 <see cref="EnumOption{T}"/> 的新实例。
        /// </summary>
        public EnumOption(T value, string text)
        {
            Value = value;
            Text = text ?? string.Empty;
        }

        /// <summary>
        /// 获取枚举值。
        /// </summary>
        public T Value { get; private set; }

        /// <summary>
        /// 获取界面显示文本。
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

    /// <summary>
    /// 预置的枚举下拉项。
    /// </summary>
    public static class EnumOptions
    {
        /// <summary>
        /// 全部课程类型。
        /// </summary>
        public static readonly EnumOption<CourseType>[] CourseTypes =
        {
            new EnumOption<CourseType>(CourseType.PsychologicalHealth, EnumText.GetDisplayName(CourseType.PsychologicalHealth)),
            new EnumOption<CourseType>(CourseType.CareerPlanning, EnumText.GetDisplayName(CourseType.CareerPlanning)),
            new EnumOption<CourseType>(CourseType.TaiChiFromZero, EnumText.GetDisplayName(CourseType.TaiChiFromZero))
        };

        /// <summary>
        /// 全部 OCR 识别方式。
        /// </summary>
        public static readonly EnumOption<OcrEngineType>[] OcrEngines =
        {
            new EnumOption<OcrEngineType>(OcrEngineType.WindowsOcr, EnumText.GetDisplayName(OcrEngineType.WindowsOcr)),
            new EnumOption<OcrEngineType>(OcrEngineType.UmiOcr, EnumText.GetDisplayName(OcrEngineType.UmiOcr))
        };

        /// <summary>
        /// 查找课程类型对应的下拉项。
        /// </summary>
        public static EnumOption<CourseType> GetCourseOption(CourseType value)
        {
            foreach (EnumOption<CourseType> option in CourseTypes)
            {
                if (option.Value == value)
                {
                    return option;
                }
            }

            return CourseTypes[0];
        }

        /// <summary>
        /// 查找 OCR 识别方式对应的下拉项。
        /// </summary>
        public static EnumOption<OcrEngineType> GetOcrOption(OcrEngineType value)
        {
            foreach (EnumOption<OcrEngineType> option in OcrEngines)
            {
                if (option.Value == value)
                {
                    return option;
                }
            }

            return OcrEngines[0];
        }
    }

    /// <summary>
    /// 屏幕分辨率下拉项。
    /// </summary>
    public sealed class ResolutionOption
    {
        /// <summary>
        /// 初始化 <see cref="ResolutionOption"/> 的新实例。
        /// </summary>
        public ResolutionOption(int width, int height, string text = null)
        {
            Width = width;
            Height = height;
            Text = string.IsNullOrEmpty(text) ? string.Format("{0} × {1}", width, height) : text;
        }

        /// <summary>
        /// 获取屏幕宽度（像素）。
        /// </summary>
        public int Width { get; private set; }

        /// <summary>
        /// 获取屏幕高度（像素）。
        /// </summary>
        public int Height { get; private set; }

        /// <summary>
        /// 获取界面显示文本。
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

    /// <summary>
    /// 一条完整的自动化配置。
    /// 一个二进制配置文件可以保存多条 <see cref="CourseConfig"/>。
    /// </summary>
    public sealed class CourseConfig
    {
        /// <summary>
        /// 初始化一条空配置。
        /// </summary>
        public CourseConfig()
        {
            Id = Guid.NewGuid();
            Name = string.Empty;
            UmiOcrPath = string.Empty;
            EndTextRegions = new List<Rectangle>();
            VideoCount = 100;
            UpdatedAt = DateTime.Now;
        }

        /// <summary>
        /// 获取或设置配置唯一标识。
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// 获取或设置配置名称。
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 获取或设置配置所属屏幕宽度。
        /// </summary>
        public int ScreenWidth { get; set; }

        /// <summary>
        /// 获取或设置配置所属屏幕高度。
        /// </summary>
        public int ScreenHeight { get; set; }

        /// <summary>
        /// 获取或设置课程类型。
        /// </summary>
        public CourseType CourseType { get; set; }

        /// <summary>
        /// 获取或设置 OCR 识别方式。
        /// </summary>
        public OcrEngineType OcrEngine { get; set; }

        /// <summary>
        /// 获取或设置 Umi-OCR 程序路径。仅在 <see cref="OcrEngineType.UmiOcr"/> 下使用。
        /// </summary>
        public string UmiOcrPath { get; set; }

        /// <summary>
        /// 获取或设置视频结束语识别区域（屏幕坐标）。
        /// 可以配置多个区域，识别结果统一与同一个结束语规则集合比较。
        /// </summary>
        public List<Rectangle> EndTextRegions { get; set; }

        /// <summary>
        /// 获取或设置答题窗口区域（屏幕坐标）。
        /// </summary>
        public Rectangle QuestionRegion { get; set; }

        /// <summary>
        /// 获取或设置选项区域（屏幕坐标）。
        /// </summary>
        public Rectangle OptionRegion { get; set; }

        /// <summary>
        /// 获取或设置答题窗口中的空白位置（屏幕坐标）。
        /// </summary>
        public Point QuestionBlankPoint { get; set; }

        /// <summary>
        /// 获取或设置关闭答题窗口按钮位置（屏幕坐标）。
        /// </summary>
        public Point CloseQuestionPoint { get; set; }

        /// <summary>
        /// 获取或设置关闭提示窗口按钮位置（屏幕坐标）。
        /// </summary>
        public Point CloseTipsPoint { get; set; }

        /// <summary>
        /// 获取或设置“下一个视频”按钮位置（屏幕坐标）。
        /// </summary>
        public Point NextVideoPoint { get; set; }

        /// <summary>
        /// 获取或设置关闭视频按钮位置（屏幕坐标）。
        /// </summary>
        public Point CloseVideoPoint { get; set; }

        /// <summary>
        /// 获取或设置剩余要观看的视频数量。
        /// </summary>
        public int VideoCount { get; set; }

        /// <summary>
        /// 获取或设置最后更新时间。
        /// </summary>
        public DateTime UpdatedAt { get; set; }

        /// <summary>
        /// 获取用于界面显示的分辨率文本。
        /// </summary>
        public string ResolutionText
        {
            get
            {
                return ScreenWidth > 0 && ScreenHeight > 0
                    ? string.Format("{0} × {1}", ScreenWidth, ScreenHeight)
                    : "未指定";
            }
        }

        /// <summary>
        /// 复制当前配置（保留同一个 <see cref="Id"/>）。
        /// </summary>
        public CourseConfig Clone()
        {
            CourseConfig copy = (CourseConfig)MemberwiseClone();
            // 区域列表是可变的引用类型，必须复制，避免编辑副本时改到配置库中的原配置。
            copy.EndTextRegions = EndTextRegions != null
                ? new List<Rectangle>(EndTextRegions)
                : new List<Rectangle>();
            return copy;
        }

        /// <summary>
        /// 复制当前配置并生成新的 <see cref="Id"/>，用于“另存为副本”。
        /// </summary>
        public CourseConfig CloneAsNew()
        {
            CourseConfig copy = Clone();
            copy.Id = Guid.NewGuid();
            copy.Name = string.IsNullOrWhiteSpace(Name) ? "未命名配置" : Name + " - 副本";
            copy.UpdatedAt = DateTime.Now;
            return copy;
        }
    }
}
