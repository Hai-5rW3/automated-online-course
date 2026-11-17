using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 全自动网课核心
{
    /// <summary>
    /// 多个 <see cref="AutomateClassConfigs"/> 的集合
    /// </summary>
    public class AutomateClassConfigss
    {
        public AutomateClassConfigss() => AutomateClassConfigsList = new List<AutomateClassConfigs>();
        /// <summary>
        /// Umi-OCR 程序路径
        /// </summary>
        public string UmiOcrProcessFilePath { get; set; }
        /// <summary>
        /// Umi-OCR 本地HTTP端口号
        /// </summary>
        public int UmiOcrHttpPort { get; set; }
        public OcrType OcrType { get; set; }
        public GetOptionFunctionType GetOptionFunctionType { get; set; }
        public List<AutomateClassConfigs> AutomateClassConfigsList { get; private set; }
    }

    /// <summary>
    /// 包含了多种课程的集合
    /// </summary>
    public class AutomateClassConfigs
    {
        public AutomateClassConfigs() => AutomateClassConfigList = new List<AutomateClassConfig>();
        public List<AutomateClassConfig> AutomateClassConfigList { get; private set; }
        /// <summary>
        /// 屏幕分辨率信息
        /// </summary>
        public Resolution Resolution { get; set; }
        /// <summary>
        /// 答题窗口区域，左上、右下角点
        /// </summary>
        public Point[] PointOcr_Question { get; set; }
        /// <summary>
        /// 答题窗口区域
        /// </summary>
        public Rectangle? RectangleOcr_Question { get; set; }
        /// <summary>
        /// 下一视频按钮
        /// </summary>
        public Point PointNextVideo { get; set; }
        /// <summary>
        /// 关闭答题窗口按钮
        /// </summary>
        public Point PointExitQuestion { get; set; }
        /// <summary>
        /// 答题窗口空白区域
        /// </summary>
        public Point PointQuestionNull { get; set; }
        /// <summary>
        /// 关闭提示窗口按钮
        /// </summary>
        public Point PointExitTips { get; set; }
        /// <summary>
        /// 关闭视频按钮
        /// </summary>
        public Point PointExitVideo { get; set; }
        /// <summary>
        /// 选项所在区域，左上、右下角点
        /// </summary>
        public Point[] PointOptions { get; set; }
        /// <summary>
        /// 选项所在区域
        /// </summary>
        public Rectangle? RectangleOption { get; set; }

        /// <summary>
        /// 某种课程配置
        /// </summary>
        public class AutomateClassConfig
        {
            public AutomateClassConfig(string className)
            {
                ClassName = className;
                NextVideoConfigList = NextVideoConfigList ?? new List<NextVideoConfig>();
            }

            /// <summary>
            /// 课程类型名称
            /// </summary>
            public string ClassName { get; set; }
            public List<NextVideoConfig> NextVideoConfigList { get; set; }
        }
    }

    /// <summary>
    /// 跳转到下一个视频所需配置
    /// </summary>
    public struct NextVideoConfig
    {
        public NextVideoConfig(string nextVideoTexts, Point[] pointOCR_NextVideo, Rectangle rectangleOCR_NextVideo)
        {
            NextVideoTexts = nextVideoTexts;
            PointOCR_NextVideo = pointOCR_NextVideo;
            RectangleOCR_NextVideo = rectangleOCR_NextVideo;
        }

        /// <summary>
        /// 结束语
        /// </summary>
        public string NextVideoTexts;
        /// <summary>
        /// 视频结束语OCR区域，左上、右下角点
        /// </summary>
        public Point[] PointOCR_NextVideo;
        /// <summary>
        /// 视频结束语OCR区域
        /// </summary>
        public Rectangle RectangleOCR_NextVideo;
    }

    /// <summary>
    /// 屏幕分辨率下拉项。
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
    }

    public enum OcrType
    {
        UmiOcr,
        WinOcr,
    }

    public enum GetOptionFunctionType
    {
        Ocr,
        CursorType,
    }
}
