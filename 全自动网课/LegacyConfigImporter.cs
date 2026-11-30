using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;

namespace 全自动网课核心
{
    /// <summary>
    /// 旧版“配置.txt”导入器。
    /// 旧版通过一个纯文本文件描述单条配置，新版界面不再接受手工输入文本，
    /// 但首次运行且不存在二进制配置文件时，会自动把旧文件转换成一条配置，避免用户重新录入。
    /// </summary>
    public static class LegacyConfigImporter
    {
        /// <summary>
        /// 尝试读取旧版文本配置。
        /// </summary>
        /// <param name="path">旧版文本文件路径。</param>
        /// <param name="screenWidth">导入配置时使用的屏幕宽度。</param>
        /// <param name="screenHeight">导入配置时使用的屏幕高度。</param>
        /// <param name="config">导入成功时的配置对象。</param>
        /// <param name="error">导入失败时的错误描述。</param>
        /// <returns>导入成功返回 true。</returns>
        public static bool TryLoad(string path, int screenWidth, int screenHeight, out CourseConfig config, out string error)
        {
            config = null;
            error = null;

            try
            {
                if (!File.Exists(path))
                {
                    error = "旧版配置文件不存在。";
                    return false;
                }

                string[] rawLines = File.ReadAllLines(path, Encoding.UTF8);
                List<string> lines = new List<string>(rawLines.Length);
                foreach (string line in rawLines)
                {
                    if (!string.IsNullOrWhiteSpace(line))
                    {
                        lines.Add(line.Trim());
                    }
                }

                if (lines.Count < 13)
                {
                    error = string.Format("旧版配置至少需要 13 行有效内容，实际只有 {0} 行。", lines.Count);
                    return false;
                }

                int index = 0;
                string processFilePath = lines[index++];
                Rectangle questionRegion = ToRectangle(lines[index++], lines[index++]);
                Rectangle optionRegion = ToRectangle(lines[index++], lines[index++]);
                Point questionBlankPoint = ToPoint(lines[index++]);
                Point closeQuestionPoint = ToPoint(lines[index++]);
                Point closeTipsPoint = ToPoint(lines[index++]);
                Rectangle endTextRegion = ToRectangle(lines[index++], lines[index++]);

                int courseTypeIndex;
                if (!int.TryParse(lines[index++], NumberStyles.Integer, CultureInfo.InvariantCulture, out courseTypeIndex)
                    || !Enum.IsDefined(typeof(CourseType), courseTypeIndex))
                {
                    error = "旧版配置中的课程类型编号无效（应为 0、1 或 2）。";
                    return false;
                }

                Point nextVideoPoint = ToPoint(lines[index++]);
                Point closeVideoPoint = ToPoint(lines[index++]);

                bool useUmi = !string.Equals(processFilePath, "*", StringComparison.Ordinal);
                config = new CourseConfig
                {
                    Id = Guid.NewGuid(),
                    Name = "旧版配置（自动导入）",
                    ScreenWidth = screenWidth,
                    ScreenHeight = screenHeight,
                    CourseType = (CourseType)courseTypeIndex,
                    OcrEngine = useUmi ? OcrEngineType.UmiOcr : OcrEngineType.WindowsOcr,
                    UmiOcrPath = useUmi ? processFilePath : string.Empty,
                    EndTextRegions = new List<Rectangle> { endTextRegion },
                    QuestionRegion = questionRegion,
                    OptionRegion = optionRegion,
                    QuestionBlankPoint = questionBlankPoint,
                    CloseQuestionPoint = closeQuestionPoint,
                    CloseTipsPoint = closeTipsPoint,
                    NextVideoPoint = nextVideoPoint,
                    CloseVideoPoint = closeVideoPoint,
                    VideoCount = 100,
                    UpdatedAt = DateTime.Now
                };

                return true;
            }
            catch (Exception ex)
            {
                config = null;
                error = ex.Message;
                return false;
            }
        }

        private static Point ToPoint(string text)
        {
            string[] parts = (text ?? string.Empty).Split(new char[] { ',' }, StringSplitOptions.None);
            if (parts.Length < 2)
            {
                throw new FormatException("坐标格式应为“x,y”。");
            }

            int x;
            int y;
            if (!int.TryParse(parts[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out x)
                || !int.TryParse(parts[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out y))
            {
                throw new FormatException("坐标中包含无法识别的数字。");
            }

            return new Point(x, y);
        }

        private static Rectangle ToRectangle(string text1, string text2)
        {
            Point point1 = ToPoint(text1);
            Point point2 = ToPoint(text2);

            int left = Math.Min(point1.X, point2.X);
            int top = Math.Min(point1.Y, point2.Y);
            int right = Math.Max(point1.X, point2.X);
            int bottom = Math.Max(point1.Y, point2.Y);

            return new Rectangle(left, top, right - left, bottom - top);
        }
    }
}
