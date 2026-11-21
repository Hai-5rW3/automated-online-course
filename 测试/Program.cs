using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using 全自动网课核心;
using System.Drawing;
using System.IO;
using 全自动网课;
using System.Threading;

namespace 测试
{
    internal class Program
    {
        internal static void Main(string[] args)
        {
            //AutomateClassConfig config = new AutomateClassConfig();
            //config.ClassName = "职业生涯规划";
            //config.SetName = "Edge";
            //config.Point_NextVideo = new Point(108, 1437);
            //config.Point_ExitQuestion = new Point(1283, 1166);
            //config.Point_ExitTips = new Point(1507, 753);
            //config.Point_ExitVideo = new Point(159, 222);
            //config.GetOptionFunctionConfig.GetOptionFunctionType = GetOptionFunctionType.All;
            //config.GetOptionFunctionConfig.Point_QuestionNull = new Point(872, 625);
            //config.GetOptionFunctionConfig.Rectangle_OcrQuestion = new Rectangle(822, 648, 920, 550);
            //config.GetOptionFunctionConfig.Rectangle_Option = new Rectangle(991, 660, 42, 546);
            //config.OcrConfig.OcrType = OcrType.UmiOcr;
            //config.OcrConfig.UmiOcrProgramFilePath = @"D:\SoftwareA\Umi-OCR_Paddle_v2.1.5\Umi-OCR.exe";
            //config.OcrConfig.UmiHttpPort = 1224;
            //config.IsVideoEndFunctionConfig.IsVideoEndFunctionType = IsVideoEndFunctionType.All;
            //config.IsVideoEndFunctionConfig.Rectangle_OcrVideoTime = new Rectangle(192, 1411, 174, 42);
            //config.IsVideoEndFunctionConfig.VideoEndTexts = new string[] { "温情唯美理性", "温情唯美理性" };
            //config.IsVideoEndFunctionConfig.Rectangles_OcrVideoEndText = new Rectangle[] { new Rectangle(440, 1239, 276, 46), new Rectangle(789, 1088, 464, 53) };
            //config.Resolution = new Resolution(2560, 1600);
            //string json = AutomateClassConfigJson.ToConfigJson(config);
            //File.WriteAllText("config.json", json, new UTF8Encoding(false));

            string json = File.ReadAllText("config.json", Encoding.UTF8);
            AutomateClassConfig config = AutomateClassConfigJson.ToAutomateClassConfigs(json)[0];
            Logger logger = new Logger();
            logger.AddOutput(new ConsoleLogOutput());
            logger.AddOutput(new FileLogOutput("全自动网课.log"));
            AutomateClass automateClass = new AutomateClass(logger, config);
            Thread.Sleep(3000);
            automateClass.Run();
            Thread.Sleep(-1);
        }
    }
}
