using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using 全自动网课WPF.Models;

namespace 全自动网课WPF.Services
{
    /// <summary>
    /// 把界面配置转换为核心项目使用的 <see cref="全自动网课核心.AutomateClassConfig"/>。
    /// 只在启动监视器时调用，不参与设计器预览。
    /// </summary>
    public static class CoreRuntimeAdapter
    {
        /// <summary>
        /// 为指定配置集和课程配置构建核心配置。
        /// </summary>
        /// <param name="document">完整配置。</param>
        /// <param name="set">配置集。</param>
        /// <param name="item">具体课程。</param>
        /// <param name="error">失败时的错误描述。</param>
        /// <returns>核心配置；失败时返回 null。</returns>
        public static 全自动网课核心.AutomateClassConfig Build(
            ConfigDocument document,
            ConfigSet set,
            ConfigClass item,
            out string error)
        {
            error = null;

            if (document == null || document.Data == null || document.Data.Ocr == null)
            {
                error = "全局配置不完整，无法启动。";
                return null;
            }

            if (set == null || item == null)
            {
                error = "请先在左侧选择一个配置集和一门具体课程。";
                return null;
            }

            List<string> errors = new List<string>();
            OcrSettings ocr = document.Data.Ocr;

            if (ocr.Type != 0 && ocr.Type != 1)
            {
                errors.Add("OCR 类型无效。");
            }

            if (ocr.Type == 0)
            {
                if (string.IsNullOrWhiteSpace(ocr.UmiPath))
                {
                    errors.Add("使用 Umi-OCR 时需要选择 Umi-OCR 程序。");
                }
                else
                {
                    string fullPath = AppPaths.ResolveFullPath(ocr.UmiPath);
                    if (!System.IO.File.Exists(fullPath))
                    {
                        errors.Add("没有找到 Umi-OCR 程序，请重新选择。");
                    }
                }

                if (!ocr.UmiHttpPort.HasValue)
                {
                    errors.Add("使用 Umi-OCR 时需要填写服务端口。");
                }
            }

            if (set.Resolution == null || !set.Resolution.IsValid)
            {
                errors.Add("屏幕分辨率无效。");
            }

            if (item.IsVideoEndFunctionConfig == null)
            {
                errors.Add("缺少视频结束判断配置。");
            }

            if (errors.Count > 0)
            {
                error = string.Join(Environment.NewLine, errors);
                return null;
            }

            全自动网课核心.AutomateClassConfig config = new 全自动网课核心.AutomateClassConfig();
            config.ID = item.Id;
            config.ClassName = item.Name;
            config.SetName = set.Name;
            config.RemainingVideoCount = Math.Max(0, item.Count);
            config.Point_NextVideo = ToDrawingPoint(set.NextVideo);
            config.Point_ExitQuestion = ToDrawingPoint(set.ExitQuestion);
            config.Point_ExitTips = ToDrawingPoint(set.ExitTips);
            config.Point_ExitVideo = ToDrawingPoint(set.ExitVideo);
            config.Resolution = new 全自动网课核心.Resolution(set.Resolution.Width, set.Resolution.Height);

            GetOptionSettings option = set.GetOptionFunctionConfig ?? new GetOptionSettings();
            config.GetOptionFunctionConfig = new 全自动网课核心.GetOptionFunctionConfig();
            config.GetOptionFunctionConfig.GetOptionFunctionType = (全自动网课核心.GetOptionFunctionType)option.Type;
            config.GetOptionFunctionConfig.Point_QuestionNull = ToDrawingPoint(option.QuestionNull);
            config.GetOptionFunctionConfig.Rectangle_OcrQuestion = ToDrawingRectangle(option.OcrQuestionArea);
            config.GetOptionFunctionConfig.Rectangle_Option = ToDrawingRectangle(option.OptionArea);

            config.OcrConfig = new 全自动网课核心.OcrConfig();
            config.OcrConfig.OcrType = (全自动网课核心.OcrType)ocr.Type;
            config.OcrConfig.UmiOcrProgramFilePath = ocr.Type == 0 ? ocr.UmiPath : null;
            config.OcrConfig.UmiHttpPort = ocr.Type == 0 ? ocr.UmiHttpPort : null;

            VideoEndSettings videoEnd = item.IsVideoEndFunctionConfig;
            config.IsVideoEndFunctionConfig = new 全自动网课核心.IsVideoEndFunctionConfig();
            config.IsVideoEndFunctionConfig.IsVideoEndFunctionType = (全自动网课核心.IsVideoEndFunctionType)videoEnd.Type;
            config.IsVideoEndFunctionConfig.Rectangle_OcrVideoTime = ToDrawingRectangle(videoEnd.OcrVideoTime);

            if (videoEnd.Type == 1 || videoEnd.Type == 255)
            {
                List<VideoEndEntry> entries = videoEnd.Ends == null
                    ? new List<VideoEndEntry>()
                    : videoEnd.Ends
                        .Where(entry => entry != null
                            && !string.IsNullOrWhiteSpace(entry.Text)
                            && entry.RectOcr != null
                            && entry.RectOcr.IsValid)
                        .ToList();

                if (entries.Count == 0)
                {
                    error = "当前结束判断方式至少需要一条有效的结束语及其识别区域。";
                    return null;
                }

                config.IsVideoEndFunctionConfig.VideoEndTexts = entries.Select(entry => entry.Text).ToArray();
                config.IsVideoEndFunctionConfig.Rectangles_OcrVideoEndText =
                    entries.Select(entry => ToDrawingRectangle(entry.RectOcr)).ToArray();
            }
            else
            {
                config.IsVideoEndFunctionConfig.VideoEndTexts = null;
                config.IsVideoEndFunctionConfig.Rectangles_OcrVideoEndText = null;
            }

            try
            {
                if (!config.IsLegal())
                {
                    error = "配置内容不完整，请检查屏幕分辨率、按钮位置和识别区域。";
                    return null;
                }
            }
            catch (Exception)
            {
                error = "配置检查失败，请检查各项设置后重试。";
                return null;
            }

            return config;
        }

        /// <summary>
        /// 构建错误消息。
        /// </summary>
        public static string BuildError(ValidationResult result)
        {
            if (result == null || !result.HasErrors)
            {
                return string.Empty;
            }

            StringBuilder text = new StringBuilder();
            text.AppendLine("启动前请先完成以下配置：");
            foreach (ValidationIssue issue in result.Issues.Where(item => item.Severity == ValidationSeverity.Error))
            {
                text.AppendLine("· " + issue);
            }

            return text.ToString().TrimEnd();
        }

        private static System.Drawing.Point ToDrawingPoint(ConfigPoint point)
        {
            return point == null
                ? new System.Drawing.Point()
                : new System.Drawing.Point(point.X, point.Y);
        }

        private static System.Drawing.Rectangle ToDrawingRectangle(ConfigRectangle rectangle)
        {
            return rectangle == null
                ? new System.Drawing.Rectangle()
                : new System.Drawing.Rectangle(rectangle.X, rectangle.Y, rectangle.Width, rectangle.Height);
        }
    }
}
