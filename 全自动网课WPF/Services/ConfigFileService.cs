using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using 全自动网课WPF.Models;

namespace 全自动网课WPF.Services
{
    /// <summary>
    /// 配置文件读取结果。
    /// </summary>
    public sealed class ConfigLoadResult
    {
        /// <summary>
        /// 初始化 <see cref="ConfigLoadResult"/> 的新实例。
        /// </summary>
        public ConfigLoadResult()
        {
            Warnings = new List<string>();
        }

        /// <summary>
        /// 读取到的配置对象。
        /// </summary>
        public ConfigDocument Document { get; set; }

        /// <summary>
        /// 读取过程中的提示（不影响继续使用）。
        /// </summary>
        public List<string> Warnings { get; set; }

        /// <summary>
        /// 读取前文件是否存在。
        /// </summary>
        public bool Existed { get; set; }

        /// <summary>
        /// 实际使用的配置文件路径。
        /// </summary>
        public string Path { get; set; }
    }

    /// <summary>
    /// config.json 的读写服务。
    /// 保存时先备份为 config.json.bak，再写临时文件并原子替换，避免中断损坏原文件。
    /// </summary>
    public sealed class ConfigFileService
    {
        /// <summary>
        /// 初始化 <see cref="ConfigFileService"/> 的新实例。
        /// </summary>
        /// <param name="configPath">配置文件路径；为空时使用默认解析结果。</param>
        public ConfigFileService(string configPath = null)
        {
            ConfigPath = NormalizePath(string.IsNullOrWhiteSpace(configPath)
                ? AppPaths.ResolveConfigPath()
                : configPath);
        }

        /// <summary>
        /// 当前配置文件路径。
        /// </summary>
        public string ConfigPath { get; private set; }

        /// <summary>
        /// 备份文件路径。
        /// </summary>
        public string BackupPath
        {
            get { return ConfigPath + ".bak"; }
        }

        /// <summary>
        /// 配置文件是否存在。
        /// </summary>
        public bool Exists
        {
            get { return File.Exists(ConfigPath); }
        }

        /// <summary>
        /// 切换配置文件路径。
        /// </summary>
        public void SwitchPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("配置文件路径不能为空。", "path");
            }

            ConfigPath = NormalizePath(path);
        }

        /// <summary>
        /// 读取配置。文件不存在时创建默认配置，但不立即写盘。
        /// </summary>
        public ConfigLoadResult Load()
        {
            ConfigLoadResult result = new ConfigLoadResult();
            result.Path = ConfigPath;
            result.Existed = File.Exists(ConfigPath);

            if (!result.Existed)
            {
                result.Document = CreateDefaultDocument();
                result.Warnings.Add("没有找到已有配置，已创建默认配置。");
                return result;
            }

            string text = File.ReadAllText(ConfigPath, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(text))
            {
                result.Document = CreateDefaultDocument();
                result.Warnings.Add("配置文件为空，已使用默认配置；原文件保持不变。");
                return result;
            }

            ConfigDocument document;
            try
            {
                document = ConfigCoreSerializer.Deserialize(text, result.Warnings);
            }
            catch (InvalidDataException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new InvalidDataException(
                    "配置文件解析失败。原文件没有被修改，请检查文件内容或恢复备份。",
                    ex);
            }

            if (document == null)
            {
                result.Document = CreateDefaultDocument();
                result.Warnings.Add("配置文件中没有可用的课程配置，已使用默认配置。");
                return result;
            }

            Normalize(document, result.Warnings);
            result.Document = document;
            return result;
        }

        /// <summary>
        /// 保存配置。先备份，再原子替换。
        /// </summary>
        public void Save(ConfigDocument document)
        {
            if (document == null)
            {
                throw new ArgumentNullException("document");
            }

            string json = ConfigCoreSerializer.Serialize(document);
            string directory = Path.GetDirectoryName(ConfigPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            if (File.Exists(ConfigPath))
            {
                try
                {
                    File.Copy(ConfigPath, BackupPath, true);
                }
                catch (Exception ex)
                {
                    throw new IOException("备份原配置文件失败，已取消保存：" + ex.Message, ex);
                }
            }

            string tempPath = ConfigPath + ".tmp";
            try
            {
                using (FileStream stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                using (StreamWriter writer = new StreamWriter(stream, new UTF8Encoding(false)))
                {
                    writer.Write(json);
                    writer.Flush();
                    stream.Flush(true);
                }

                if (File.Exists(ConfigPath))
                {
                    try
                    {
                        File.Replace(tempPath, ConfigPath, null, true);
                    }
                    catch (Exception ex) when (ex is IOException || ex is PlatformNotSupportedException || ex is UnauthorizedAccessException)
                    {
                        // 某些文件系统不支持原子替换，退化为覆盖写入；备份已经存在。
                        File.Copy(tempPath, ConfigPath, true);
                    }
                }
                else
                {
                    File.Move(tempPath, ConfigPath);
                }
            }
            finally
            {
                try
                {
                    if (File.Exists(tempPath))
                    {
                        File.Delete(tempPath);
                    }
                }
                catch (Exception)
                {
                    // 临时文件清理失败不影响保存结果。
                }
            }
        }

        /// <summary>
        /// 在迁移旧版配置前创建带时间戳的备份。
        /// </summary>
        /// <returns>备份文件路径；配置文件不存在时返回 null。</returns>
        public string BackupBeforeMigration()
        {
            if (!File.Exists(ConfigPath))
            {
                return null;
            }

            string directory = Path.GetDirectoryName(ConfigPath);
            string fileName = Path.GetFileNameWithoutExtension(ConfigPath);
            string extension = Path.GetExtension(ConfigPath);
            string backupPath = Path.Combine(
                directory ?? AppPaths.BaseDirectory,
                string.Format("{0}.migration-{1:yyyyMMdd-HHmmss}{2}", fileName, DateTime.Now, extension));

            File.Copy(ConfigPath, backupPath, false);
            return backupPath;
        }

        /// <summary>
        /// 创建默认配置。
        /// </summary>
        public static ConfigDocument CreateDefaultDocument()
        {
            int width;
            int height;
            AppPaths.GetPrimaryScreenSize(out width, out height);
            string defaultUmiPath = AppPaths.ResolveDefaultUmiPath();
            return ConfigDocumentFactory.CreateDefault(width, height, defaultUmiPath);
        }

        /// <summary>
        /// 补齐配置的缺失结构，保证界面绑定不会遇到 null。
        /// </summary>
        public static void Normalize(ConfigDocument document, IList<string> warnings)
        {
            if (document == null)
            {
                return;
            }

            if (warnings == null)
            {
                warnings = new List<string>();
            }
            bool repaired = false;

            if (!string.Equals(document.Version, "1.0", StringComparison.Ordinal))
            {
                repaired = true;
                document.Version = "1.0";
            }

            if (document.Data == null)
            {
                document.Data = new ConfigData();
                repaired = true;
            }

            if (document.Data.Ocr == null)
            {
                document.Data.Ocr = new OcrSettings();
                repaired = true;
            }

            NormalizeOcr(document.Data.Ocr, warnings);

            if (document.Data.Configs == null)
            {
                document.Data.Configs = new ObservableCollection<ConfigSet>();
                repaired = true;
            }

            int width;
            int height;
            AppPaths.GetPrimaryScreenSize(out width, out height);

            for (int setIndex = 0; setIndex < document.Data.Configs.Count; setIndex++)
            {
                ConfigSet set = document.Data.Configs[setIndex];
                if (set == null)
                {
                    document.Data.Configs.RemoveAt(setIndex);
                    setIndex--;
                    repaired = true;
                    continue;
                }

                if (string.IsNullOrWhiteSpace(set.Name))
                {
                    set.Name = "配置集 " + (setIndex + 1);
                    repaired = true;
                }

                if (set.Resolution == null || !set.Resolution.IsValid)
                {
                    set.Resolution = new ConfigResolution { Width = width, Height = height };
                    repaired = true;
                }

                if (set.NextVideo == null)
                {
                    set.NextVideo = new ConfigPoint();
                }

                if (set.ExitQuestion == null)
                {
                    set.ExitQuestion = new ConfigPoint();
                }

                if (set.ExitTips == null)
                {
                    set.ExitTips = new ConfigPoint();
                }

                if (set.ExitVideo == null)
                {
                    set.ExitVideo = new ConfigPoint();
                }

                if (set.GetOptionFunctionConfig == null)
                {
                    set.GetOptionFunctionConfig = new GetOptionSettings();
                    repaired = true;
                }

                if (set.GetOptionFunctionConfig.QuestionNull == null)
                {
                    set.GetOptionFunctionConfig.QuestionNull = new ConfigPoint();
                }

                if (set.GetOptionFunctionConfig.OcrQuestionArea == null)
                {
                    set.GetOptionFunctionConfig.OcrQuestionArea = new ConfigRectangle();
                }

                if (set.GetOptionFunctionConfig.OptionArea == null)
                {
                    set.GetOptionFunctionConfig.OptionArea = new ConfigRectangle();
                }

                if (set.Classes == null)
                {
                    set.Classes = new ObservableCollection<ConfigClass>();
                }

                for (int classIndex = 0; classIndex < set.Classes.Count; classIndex++)
                {
                    ConfigClass item = set.Classes[classIndex];
                    if (item == null)
                    {
                        set.Classes.RemoveAt(classIndex);
                        classIndex--;
                        repaired = true;
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(item.Id))
                    {
                        item.Id = Guid.NewGuid().ToString("D");
                        repaired = true;
                    }

                    if (item.Name == null)
                    {
                        item.Name = AppOptions.CourseNames[0];
                        repaired = true;
                    }

                    if (item.Count < 0)
                    {
                        item.Count = 0;
                        repaired = true;
                    }

                    if (item.IsVideoEndFunctionConfig == null)
                    {
                        item.IsVideoEndFunctionConfig = new VideoEndSettings
                        {
                            Type = 1,
                            OcrVideoTime = new ConfigRectangle(),
                            Ends = new ObservableCollection<VideoEndEntry>
                            {
                                new VideoEndEntry
                                {
                                    Text = AppOptions.VideoEndTexts[0],
                                    RectOcr = new ConfigRectangle()
                                }
                            }
                        };
                        repaired = true;
                    }

                    if (item.IsVideoEndFunctionConfig.OcrVideoTime == null)
                    {
                        item.IsVideoEndFunctionConfig.OcrVideoTime = new ConfigRectangle();
                    }

                    if (item.IsVideoEndFunctionConfig.Ends == null)
                    {
                        item.IsVideoEndFunctionConfig.Ends = new ObservableCollection<VideoEndEntry>();
                    }

                    for (int endIndex = 0; endIndex < item.IsVideoEndFunctionConfig.Ends.Count; endIndex++)
                    {
                        VideoEndEntry entry = item.IsVideoEndFunctionConfig.Ends[endIndex];
                        if (entry == null)
                        {
                            item.IsVideoEndFunctionConfig.Ends.RemoveAt(endIndex);
                            endIndex--;
                            repaired = true;
                            continue;
                        }

                        if (entry.Text == null)
                        {
                            entry.Text = string.Empty;
                        }

                        if (entry.RectOcr == null)
                        {
                            entry.RectOcr = new ConfigRectangle();
                        }
                    }
                }
            }
            if (repaired)
            {
                warnings.Add("部分配置内容不完整，已自动补全。");
            }
        }

        private static void NormalizeOcr(OcrSettings ocr, IList<string> warnings)
        {
            if (ocr.Type != 0 && ocr.Type != 1)
            {
                warnings.Add("文字识别方式无效，已改用 Umi-OCR。");
                ocr.Type = 0;
            }

            if (ocr.UmiPath == null)
            {
                ocr.UmiPath = string.Empty;
            }

            if (ocr.Type == 0)
            {
                if (ocr.UmiHttpPort == null)
                {
                    ocr.UmiHttpPort = AppOptions.DefaultUmiPort;
                    warnings.Add("服务端口缺失，已使用 1224。");
                }

                if (string.IsNullOrWhiteSpace(ocr.UmiPath))
                {
                    string defaultPath = AppPaths.ResolveDefaultUmiPath();
                    if (!string.IsNullOrEmpty(defaultPath))
                    {
                        ocr.UmiPath = defaultPath;
                    }
                    else
                    {
                        warnings.Add("没有找到 Umi-OCR 程序，请点击“浏览”选择。");
                    }
                }
                else if (AppOptions.IsDefaultUmiPathLiteral(ocr.UmiPath))
                {
                    string defaultPath = AppPaths.ResolveDefaultUmiPath();
                    if (!string.IsNullOrEmpty(defaultPath))
                    {
                        ocr.UmiPath = defaultPath;
                    }
                    else
                    {
                        ocr.UmiPath = string.Empty;
                        warnings.Add("没有找到 Umi-OCR 程序，请点击“浏览”选择。");
                    }
                }
                else if (!Path.IsPathRooted(ocr.UmiPath))
                {
                    string fullPath = AppPaths.ResolveFullPath(ocr.UmiPath);
                    if (File.Exists(fullPath))
                    {
                        ocr.UmiPath = fullPath;
                    }
                }
            }
        }

        private static string NormalizePath(string path)
        {
            try
            {
                return Path.GetFullPath(path);
            }
            catch (Exception)
            {
                return path;
            }
        }
    }
}
