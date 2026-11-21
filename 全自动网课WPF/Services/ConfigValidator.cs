using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using 全自动网课WPF.Models;

namespace 全自动网课WPF.Services
{
    /// <summary>
    /// 校验问题级别。
    /// </summary>
    public enum ValidationSeverity
    {
        /// <summary>提示。</summary>
        Info = 0,
        /// <summary>警告，不阻止保存，但可能影响运行。</summary>
        Warning = 1,
        /// <summary>错误，阻止保存或运行。</summary>
        Error = 2
    }

    /// <summary>
    /// 一条校验问题。
    /// </summary>
    public sealed class ValidationIssue
    {
        /// <summary>
        /// 初始化 <see cref="ValidationIssue"/> 的新实例。
        /// </summary>
        public ValidationIssue(ValidationSeverity severity, string message, string location)
        {
            Severity = severity;
            Message = message ?? string.Empty;
            Location = location ?? string.Empty;
        }

        /// <summary>
        /// 问题级别。
        /// </summary>
        public ValidationSeverity Severity { get; private set; }

        /// <summary>
        /// 可读的问题描述。
        /// </summary>
        public string Message { get; private set; }

        /// <summary>
        /// config.json 中的位置，便于定位。
        /// </summary>
        public string Location { get; private set; }

        /// <summary>
        /// 返回用于显示的文本。
        /// </summary>
        public override string ToString()
        {
            return string.IsNullOrEmpty(Location)
                ? Message
                : string.Format("[{0}] {1}", Location, Message);
        }
    }

    /// <summary>
    /// 一次校验的结果。
    /// </summary>
    public sealed class ValidationResult
    {
        /// <summary>
        /// 初始化 <see cref="ValidationResult"/> 的新实例。
        /// </summary>
        public ValidationResult()
        {
            Issues = new List<ValidationIssue>();
        }

        /// <summary>
        /// 所有问题。
        /// </summary>
        public List<ValidationIssue> Issues { get; private set; }

        /// <summary>
        /// 是否存在错误。
        /// </summary>
        public bool HasErrors
        {
            get { return Issues.Any(item => item.Severity == ValidationSeverity.Error); }
        }

        /// <summary>
        /// 是否存在警告。
        /// </summary>
        public bool HasWarnings
        {
            get { return Issues.Any(item => item.Severity == ValidationSeverity.Warning); }
        }

        /// <summary>
        /// 错误数量。
        /// </summary>
        public int ErrorCount
        {
            get { return Issues.Count(item => item.Severity == ValidationSeverity.Error); }
        }

        /// <summary>
        /// 警告数量。
        /// </summary>
        public int WarningCount
        {
            get { return Issues.Count(item => item.Severity == ValidationSeverity.Warning); }
        }

        /// <summary>
        /// 校验摘要。
        /// </summary>
        public string Summary
        {
            get
            {
                if (HasErrors)
                {
                    return string.Format("配置检查：{0} 项错误需要修正", ErrorCount);
                }

                if (HasWarnings)
                {
                    return string.Format("配置检查：{0} 项提示，可保存并运行", WarningCount);
                }

                return "配置检查通过：可以保存并运行";
            }
        }

        /// <summary>
        /// 只包含错误的可读文本。
        /// </summary>
        public string ErrorText
        {
            get
            {
                StringBuilder text = new StringBuilder();
                foreach (ValidationIssue issue in Issues.Where(item => item.Severity == ValidationSeverity.Error))
                {
                    text.AppendLine("· " + issue);
                }

                return text.ToString().TrimEnd();
            }
        }

        /// <summary>
        /// 包含全部问题的可读文本。
        /// </summary>
        public string DetailedText
        {
            get
            {
                StringBuilder text = new StringBuilder();
                foreach (ValidationIssue issue in Issues)
                {
                    text.AppendLine("· " + issue);
                }

                return text.ToString().TrimEnd();
            }
        }
    }

    /// <summary>
    /// 配置校验。保存时只阻止结构性错误；运行时会把缺失的坐标、区域等内容也视为错误。
    /// </summary>
    public static class ConfigValidator
    {
        /// <summary>
        /// 校验配置。
        /// </summary>
        /// <param name="document">配置对象。</param>
        /// <param name="forRun">true 表示运行前校验，false 表示保存前校验。</param>
        /// <param name="checkFileSystem">是否检查 Umi-OCR 文件是否存在。设计时传 false，避免文件读写。</param>
        public static ValidationResult Validate(ConfigDocument document, bool forRun, bool checkFileSystem)
        {
            ValidationResult result = new ValidationResult();

            if (document == null)
            {
                Add(result, ValidationSeverity.Error, "配置对象为空。", "document");
                return result;
            }

            if (!string.Equals(document.Version, "1.0", StringComparison.Ordinal))
            {
                Add(result, ValidationSeverity.Warning, "配置格式版本不一致，保存时会自动更新。", "version");
            }

            if (document.Data == null)
            {
                Add(result, ValidationSeverity.Error, "配置内容不完整。", "data");
                return result;
            }

            if (document.Data.Ocr == null)
            {
                Add(result, ValidationSeverity.Error, "缺少文字识别设置。", "data.ocr");
            }
            else
            {
                ValidateOcr(document.Data.Ocr, result, forRun, checkFileSystem);
            }

            if (document.Data.Configs == null || document.Data.Configs.Count == 0)
            {
                Add(result, ValidationSeverity.Error, "至少需要一个配置集。", "data.configs");
                return result;
            }

            HashSet<string> setNames = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase);
            for (int setIndex = 0; setIndex < document.Data.Configs.Count; setIndex++)
            {
                ConfigSet set = document.Data.Configs[setIndex];
                string setPath = string.Format("data.configs[{0}]", setIndex);
                if (set != null && !string.IsNullOrWhiteSpace(set.Name) && !setNames.Add(set.Name.Trim()))
                {
                    Add(result, ValidationSeverity.Error, "配置集名称不能重复，请修改重复的名称。", setPath + ".name");
                }

                ValidateSet(set, setPath, result, forRun);
            }

            return result;
        }

        private static void ValidateOcr(OcrSettings ocr, ValidationResult result, bool forRun, bool checkFileSystem)
        {
            if (ocr.Type == 0)
            {
                if (string.IsNullOrWhiteSpace(ocr.UmiPath))
                {
                    Add(result,
                        forRun ? ValidationSeverity.Error : ValidationSeverity.Warning,
                        "使用 Umi-OCR 时需要选择 Umi-OCR 程序。",
                        "data.ocr.umiPath");
                }
                else if (checkFileSystem)
                {
                    string fullPath = AppPaths.ResolveFullPath(ocr.UmiPath);
                    if (!File.Exists(fullPath))
                    {
                        Add(result,
                            forRun ? ValidationSeverity.Error : ValidationSeverity.Warning,
                            "没有找到 Umi-OCR 程序，请重新选择。",
                            "data.ocr.umiPath");
                    }
                }

                if (!ocr.UmiHttpPort.HasValue)
                {
                    Add(result,
                        forRun ? ValidationSeverity.Error : ValidationSeverity.Warning,
                        "使用 Umi-OCR 时请填写服务端口，通常保持 1224 即可。程序不会检测端口是否被占用。",
                        "data.ocr.umiHttpPort");
                }
            }
            else if (ocr.Type == 1)
            {
                Add(result,
                    ValidationSeverity.Warning,
                    "当前使用 Windows 自带识别。它的中文准确率明显低于 Umi-OCR，可能导致选项识别错误或无法判断视频结束。建议优先使用 Umi-OCR。",
                    "data.ocr.type");
            }
            else
            {
                Add(result, ValidationSeverity.Error, "文字识别方式无效。", "data.ocr.type");
            }
        }

        private static void ValidateSet(ConfigSet set, string setPath, ValidationResult result, bool forRun)
        {
            if (set == null)
            {
                Add(result, ValidationSeverity.Error, "配置集为空。", setPath);
                return;
            }

            if (string.IsNullOrWhiteSpace(set.Name))
            {
                Add(result, ValidationSeverity.Error, "配置集名称不能为空。", setPath + ".name");
            }

            if (set.Resolution == null || !set.Resolution.IsValid)
            {
                Add(result, ValidationSeverity.Error, "屏幕分辨率的宽度和高度必须大于 0。", setPath + ".resolution");
            }

            if (set.NextVideo == null)
            {
                Add(result, ValidationSeverity.Error, "缺少“下一个视频”按钮坐标。", setPath + ".nextVideo");
            }

            if (set.ExitQuestion == null)
            {
                Add(result, ValidationSeverity.Error, "缺少关闭答题窗口按钮坐标。", setPath + ".exitQuestion");
            }

            if (set.ExitTips == null)
            {
                Add(result, ValidationSeverity.Error, "缺少关闭提示窗口按钮坐标。", setPath + ".exitTips");
            }

            if (set.ExitVideo == null)
            {
                Add(result, ValidationSeverity.Error, "缺少关闭视频按钮坐标。", setPath + ".exitVideo");
            }

            ValidateGetOption(set.GetOptionFunctionConfig, setPath + ".getOptionFunctionConfig", result, forRun);

            if (set.Classes == null || set.Classes.Count == 0)
            {
                Add(result, ValidationSeverity.Error, "每个配置集至少需要一门课程配置。", setPath + ".classes");
                return;
            }

            for (int classIndex = 0; classIndex < set.Classes.Count; classIndex++)
            {
                ConfigClass item = set.Classes[classIndex];
                string classPath = string.Format("{0}.classes[{1}]", setPath, classIndex);
                ValidateClass(item, classPath, result, forRun);
            }
        }

        private static void ValidateGetOption(GetOptionSettings option, string path, ValidationResult result, bool forRun)
        {
            ValidationSeverity missingSeverity = forRun ? ValidationSeverity.Error : ValidationSeverity.Warning;

            if (option == null)
            {
                Add(result, ValidationSeverity.Error, "缺少选项判断方式。", path);
                return;
            }

            if (option.Type != 0 && option.Type != 1 && option.Type != 255)
            {
                Add(result, ValidationSeverity.Error, "选项判断方式无效。", path + ".type");
                return;
            }

            if (option.UsesQuestionBlank)
            {
                if (option.QuestionNull == null)
                {
                    Add(result, missingSeverity, "当前取选项方式需要答题窗口空白位置坐标。", path + ".questionNull");
                }
            }

            if (option.UsesOcrQuestionArea)
            {
                ValidateArea(option.OcrQuestionArea, path + ".ocrQuestionArea", "答题区域", result, missingSeverity);
            }

            if (option.UsesOptionArea)
            {
                ValidateArea(option.OptionArea, path + ".optionArea", "选项区域", result, missingSeverity);
            }
        }

        private static void ValidateClass(ConfigClass item, string classPath, ValidationResult result, bool forRun)
        {
            ValidationSeverity missingSeverity = forRun ? ValidationSeverity.Error : ValidationSeverity.Warning;

            if (item == null)
            {
                Add(result, ValidationSeverity.Error, "课程配置为空。", classPath);
                return;
            }

            if (string.IsNullOrWhiteSpace(item.Id))
            {
                Add(result, ValidationSeverity.Warning, "课程配置信息不完整，保存时会自动补全。", classPath + ".id");
            }

            if (string.IsNullOrWhiteSpace(item.Name))
            {
                Add(result, ValidationSeverity.Error, "课程名称不能为空。", classPath + ".name");
            }

            if (item.Count < 0)
            {
                Add(result, ValidationSeverity.Error, "剩余视频数量不能小于 0。", classPath + ".count");
            }

            VideoEndSettings videoEnd = item.IsVideoEndFunctionConfig;
            if (videoEnd == null)
            {
                Add(result, ValidationSeverity.Error, "缺少视频结束判断设置。", classPath + ".isVideoEndFunctionConfig");
                return;
            }

            if (videoEnd.Type != 0 && videoEnd.Type != 1 && videoEnd.Type != 10 && videoEnd.Type != 255)
            {
                Add(result, ValidationSeverity.Error, "视频结束判断方式无效。", classPath + ".isVideoEndFunctionConfig.type");
                return;
            }

            if (videoEnd.UsesEnds)
            {
                if (videoEnd.Ends == null || videoEnd.Ends.Count == 0)
                {
                    Add(result, missingSeverity, "当前判断方式至少需要一条结束语及其识别区域。", classPath + ".isVideoEndFunctionConfig.ends");
                }
                else
                {
                    for (int endIndex = 0; endIndex < videoEnd.Ends.Count; endIndex++)
                    {
                        VideoEndEntry entry = videoEnd.Ends[endIndex];
                        string endPath = string.Format("{0}.isVideoEndFunctionConfig.ends[{1}]", classPath, endIndex);
                        if (entry == null)
                        {
                            Add(result, ValidationSeverity.Error, "结束语条目为空。", endPath);
                            continue;
                        }

                        if (string.IsNullOrWhiteSpace(entry.Text))
                        {
                            Add(result, missingSeverity, "结束语文本不能为空。", endPath + ".text");
                        }

                        ValidateArea(entry.RectOcr, endPath + ".rectOcr", "结束语识别区域", result, missingSeverity);
                    }
                }
            }

            if (videoEnd.UsesVideoTime)
            {
                ValidateArea(videoEnd.OcrVideoTime, classPath + ".isVideoEndFunctionConfig.ocrVideoTime", "视频左下角时间区域", result, missingSeverity);
            }
        }

        private static void ValidateArea(ConfigRectangle area, string path, string name, ValidationResult result, ValidationSeverity missingSeverity)
        {
            if (area == null)
            {
                Add(result, missingSeverity, "缺少" + name + "。", path);
                return;
            }

            if (!area.IsValid)
            {
                Add(result, missingSeverity, name + "的宽度和高度必须大于 0。", path);
            }
        }

        private static void Add(ValidationResult result, ValidationSeverity severity, string message, string location)
        {
            result.Issues.Add(new ValidationIssue(severity, message, location));
        }
    }
}
