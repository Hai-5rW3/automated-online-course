using System;
using System.IO;

namespace 全自动网课WPF.Services
{
    /// <summary>
    /// 应用路径解析。运行时会访问文件系统，设计器不会调用这些方法。
    /// </summary>
    public static class AppPaths
    {
        /// <summary>
        /// 程序所在目录。
        /// </summary>
        public static string BaseDirectory
        {
            get { return AppDomain.CurrentDomain.BaseDirectory; }
        }

        /// <summary>
        /// 解析 config.json 的默认位置。
        /// 优先使用程序目录；如果程序从 bin\Debug 启动，则向上查找解决方案中的 config.json，
        /// 让首次运行能够直接读取已有配置。
        /// </summary>
        public static string ResolveConfigPath()
        {
            string baseDirectory = BaseDirectory;
            DirectoryInfo directory = new DirectoryInfo(baseDirectory);

            for (int depth = 0; depth < 6 && directory != null; depth++)
            {
                string candidate = Path.Combine(directory.FullName, "config.json");
                if (File.Exists(candidate))
                {
                    return candidate;
                }

                directory = directory.Parent;
            }

            return Path.Combine(baseDirectory, "config.json");
        }

        /// <summary>
        /// 日志文件路径。
        /// </summary>
        public static string LogFilePath
        {
            get { return Path.Combine(BaseDirectory, "全自动网课.log"); }
        }

        /// <summary>
        /// 将相对路径转换为完整路径；转换失败时返回原始文本。
        /// </summary>
        public static string ResolveFullPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return string.Empty;
            }

            try
            {
                return Path.GetFullPath(Path.IsPathRooted(path)
                    ? path
                    : Path.Combine(BaseDirectory, path));
            }
            catch (Exception)
            {
                return path;
            }
        }

        /// <summary>
        /// 解析默认的 Umi-OCR 路径。
        /// 默认值 “.\Umi-OCR.exe” 相对于程序目录；只有文件真实存在时才返回完整路径。
        /// </summary>
        public static string ResolveDefaultUmiPath()
        {
            string candidate = ResolveFullPath(Models.AppOptions.DefaultUmiRelativePath);
            return File.Exists(candidate) ? candidate : null;
        }

        /// <summary>
        /// 获取主显示屏的物理分辨率。
        /// </summary>
        public static void GetPrimaryScreenSize(out int width, out int height)
        {
            width = 1920;
            height = 1080;

            try
            {
                全自动网课核心.Resolution resolution = 全自动网课核心.Resolution.GetPrimaryScreenResolution();
                if (resolution.Width > 0 && resolution.Height > 0)
                {
                    width = resolution.Width;
                    height = resolution.Height;
                }
            }
            catch (Exception)
            {
                // 没有可用的显示设备时保留 1920×1080，避免界面无法启动。
            }
        }
    }
}
