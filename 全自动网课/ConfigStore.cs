using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace 全自动网课核心
{
    /// <summary>
    /// 配置文件的二进制读写器。
    /// <para>
    /// 文件格式（自定义二进制流，不使用 BinaryFormatter）：
    /// 8 字节魔数 "QZDWCFG1" + Int32 版本号 + Int32 数据长度 + 数据 + UInt32 校验和。
    /// 数据区内部保存配置条数以及每条配置的全部字段，因此一个文件可以容纳多条配置。
    /// </para>
    /// <para>
    /// 与 BinaryFormatter 相比，自定义格式不会反序列化任意类型，因而没有反序列化执行代码的风险，
    /// 并且带魔数、版本号与校验和，便于识别损坏文件和后续升级格式。
    /// </para>
    /// </summary>
    public sealed class ConfigStore
    {
        /// <summary>
        /// 默认配置文件名。
        /// </summary>
        public const string DefaultFileName = "配置.dat";

        /// <summary>
        /// 旧版文本配置文件名，仅用于首次运行时的自动导入。
        /// </summary>
        public const string LegacyFileName = "配置.txt";

        private static readonly byte[] Magic = Encoding.ASCII.GetBytes("QZDWCFG1");
        /// <summary>
        /// 当前配置格式版本。版本 2 开始，结束语区域由单个矩形改为矩形列表。
        /// </summary>
        private const int CurrentVersion = 2;
        /// <summary>
        /// 仍可读取的最低配置格式版本。
        /// </summary>
        private const int MinSupportedVersion = 1;
        private const int MaxPayloadBytes = 16 * 1024 * 1024;
        private const int MaxConfigCount = 5000;
        private const int MaxEndTextRegionCount = 32;
        private const int MaxTextChars = 512;
        private const int MaxTextBytes = 4096;
        private const int MaxCoordinate = 1000000;

        /// <summary>
        /// 初始化 <see cref="ConfigStore"/> 的新实例。
        /// </summary>
        /// <param name="directory">
        /// 配置目录；为 null 或空时使用程序所在目录。
        /// </param>
        public ConfigStore(string directory = null)
        {
            if (string.IsNullOrWhiteSpace(directory))
            {
                directory = AppDomain.CurrentDomain.BaseDirectory;
            }

            DirectoryPath = directory;
            FilePath = Path.Combine(directory, DefaultFileName);
            LegacyTextPath = Path.Combine(directory, LegacyFileName);
        }

        /// <summary>
        /// 获取配置目录。
        /// </summary>
        public string DirectoryPath { get; private set; }

        /// <summary>
        /// 获取二进制配置文件的完整路径。
        /// </summary>
        public string FilePath { get; private set; }

        /// <summary>
        /// 获取旧版文本配置文件的完整路径。
        /// </summary>
        public string LegacyTextPath { get; private set; }

        /// <summary>
        /// 获取二进制配置文件是否已存在。
        /// </summary>
        public bool Exists
        {
            get { return File.Exists(FilePath); }
        }

        /// <summary>
        /// 读取全部配置。文件不存在时返回空集合；文件损坏时自动备份并返回空集合。
        /// </summary>
        /// <param name="error">读取失败时的错误描述；成功时为 null。</param>
        /// <returns>配置集合，永远不为 null。</returns>
        public List<CourseConfig> Load(out string error)
        {
            error = null;

            if (!File.Exists(FilePath))
            {
                return new List<CourseConfig>();
            }

            try
            {
                using (FileStream stream = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (BinaryReader reader = new BinaryReader(stream, Encoding.UTF8, true))
                {
                    byte[] magic = reader.ReadBytes(Magic.Length);
                    if (magic.Length != Magic.Length || !magic.SequenceEqual(Magic))
                    {
                        throw new InvalidDataException("文件标识不正确，不是本程序生成的配置文件。");
                    }

                    int version = reader.ReadInt32();
                    if (version < MinSupportedVersion || version > CurrentVersion)
                    {
                        throw new InvalidDataException(string.Format(
                            "不支持的配置版本：{0}（当前程序支持版本 {1} 到 {2}）。",
                            version,
                            MinSupportedVersion,
                            CurrentVersion));
                    }

                    int length = reader.ReadInt32();
                    if (length < 0 || length > MaxPayloadBytes)
                    {
                        throw new InvalidDataException("配置数据长度异常。");
                    }

                    byte[] payload = reader.ReadBytes(length);
                    if (payload.Length != length)
                    {
                        throw new EndOfStreamException("配置数据不完整，文件可能被截断。");
                    }

                    uint checksum = reader.ReadUInt32();
                    if (ComputeChecksum(payload) != checksum)
                    {
                        throw new InvalidDataException("配置数据校验失败，文件可能已损坏。");
                    }

                    return Deserialize(payload, version);
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                TryBackupBrokenFile();
                return new List<CourseConfig>();
            }
        }

        /// <summary>
        /// 保存全部配置（覆盖写入）。先写入临时文件，再原子替换，避免写入中断损坏原文件。
        /// </summary>
        /// <param name="configs">要保存的配置集合。</param>
        public void Save(IList<CourseConfig> configs)
        {
            if (configs == null)
            {
                throw new ArgumentNullException("configs");
            }

            if (configs.Count > MaxConfigCount)
            {
                throw new InvalidOperationException(string.Format("配置数量不能超过 {0} 条。", MaxConfigCount));
            }

            byte[] payload = Serialize(configs);

            if (!Directory.Exists(DirectoryPath))
            {
                Directory.CreateDirectory(DirectoryPath);
            }

            string tempPath = FilePath + ".tmp";

            using (FileStream stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            using (BinaryWriter writer = new BinaryWriter(stream, Encoding.UTF8, true))
            {
                writer.Write(Magic);
                writer.Write(CurrentVersion);
                writer.Write(payload.Length);
                writer.Write(payload);
                writer.Write(ComputeChecksum(payload));
                writer.Flush();
                stream.Flush(true);
            }

            try
            {
                if (File.Exists(FilePath))
                {
                    string backupPath = FilePath + ".bak";
                    try
                    {
                        File.Replace(tempPath, FilePath, backupPath, true);
                    }
                    catch (Exception ex) when (ex is IOException || ex is PlatformNotSupportedException)
                    {
                        // 某些文件系统不支持原子替换，退化为“先备份、再覆盖”。
                        try
                        {
                            File.Copy(FilePath, backupPath, true);
                        }
                        catch (Exception backupEx)
                        {
                            System.Diagnostics.Debug.WriteLine("备份配置文件失败：" + backupEx.Message);
                        }

                        File.Copy(tempPath, FilePath, true);
                    }
                }
                else
                {
                    File.Move(tempPath, FilePath);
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
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("清理临时配置文件失败：" + ex.Message);
                }
            }
        }

        private static byte[] Serialize(IList<CourseConfig> configs)
        {
            using (MemoryStream stream = new MemoryStream())
            using (BinaryWriter writer = new BinaryWriter(stream, Encoding.UTF8, true))
            {
                writer.Write(configs.Count);
                foreach (CourseConfig config in configs)
                {
                    WriteConfig(writer, config ?? new CourseConfig());
                }

                writer.Flush();
                return stream.ToArray();
            }
        }

        private static void WriteConfig(BinaryWriter writer, CourseConfig config)
        {
            writer.Write(config.Id.ToByteArray());
            WriteText(writer, config.Name);
            writer.Write(config.ScreenWidth);
            writer.Write(config.ScreenHeight);
            writer.Write((int)config.CourseType);
            writer.Write((int)config.OcrEngine);
            WriteText(writer, config.UmiOcrPath);
            WriteRegions(writer, config.EndTextRegions);
            WriteRectangle(writer, config.QuestionRegion);
            WriteRectangle(writer, config.OptionRegion);
            WritePoint(writer, config.QuestionBlankPoint);
            WritePoint(writer, config.CloseQuestionPoint);
            WritePoint(writer, config.CloseTipsPoint);
            WritePoint(writer, config.NextVideoPoint);
            WritePoint(writer, config.CloseVideoPoint);
            writer.Write(config.VideoCount);
            writer.Write(config.UpdatedAt.ToBinary());
        }

        private static List<CourseConfig> Deserialize(byte[] payload, int version)
        {
            using (MemoryStream stream = new MemoryStream(payload, false))
            using (BinaryReader reader = new BinaryReader(stream, Encoding.UTF8, true))
            {
                int count = reader.ReadInt32();
                if (count < 0 || count > MaxConfigCount)
                {
                    throw new InvalidDataException("配置条数异常。");
                }

                List<CourseConfig> configs = new List<CourseConfig>(count);
                for (int i = 0; i < count; i++)
                {
                    configs.Add(ReadConfig(reader, version));
                }

                // 修复异常数据造成的空 Id / 重复 Id。
                HashSet<Guid> ids = new HashSet<Guid>();
                foreach (CourseConfig config in configs)
                {
                    if (config.Id == Guid.Empty || !ids.Add(config.Id))
                    {
                        config.Id = Guid.NewGuid();
                        ids.Add(config.Id);
                    }
                }

                return configs;
            }
        }

        private static CourseConfig ReadConfig(BinaryReader reader, int version)
        {
            CourseConfig config = new CourseConfig();

            byte[] guidBytes = reader.ReadBytes(16);
            if (guidBytes.Length != 16)
            {
                throw new EndOfStreamException("配置数据不完整。");
            }

            config.Id = new Guid(guidBytes);
            config.Name = ReadText(reader);
            config.ScreenWidth = reader.ReadInt32();
            config.ScreenHeight = reader.ReadInt32();

            int courseType = reader.ReadInt32();
            if (!Enum.IsDefined(typeof(CourseType), courseType))
            {
                throw new InvalidDataException("课程类型数据无效。");
            }

            config.CourseType = (CourseType)courseType;

            int ocrEngine = reader.ReadInt32();
            if (!Enum.IsDefined(typeof(OcrEngineType), ocrEngine))
            {
                throw new InvalidDataException("OCR 识别方式数据无效。");
            }

            config.OcrEngine = (OcrEngineType)ocrEngine;
            config.UmiOcrPath = ReadText(reader);
            if (version >= 2)
            {
                config.EndTextRegions = ReadRegions(reader);
            }
            else
            {
                // 版本 1 只保存一个结束语区域，读取后转换为单元素列表。
                config.EndTextRegions = new List<System.Drawing.Rectangle> { ReadRectangle(reader) };
            }
            config.QuestionRegion = ReadRectangle(reader);
            config.OptionRegion = ReadRectangle(reader);
            config.QuestionBlankPoint = ReadPoint(reader);
            config.CloseQuestionPoint = ReadPoint(reader);
            config.CloseTipsPoint = ReadPoint(reader);
            config.NextVideoPoint = ReadPoint(reader);
            config.CloseVideoPoint = ReadPoint(reader);
            config.VideoCount = reader.ReadInt32();
            config.UpdatedAt = DateTime.FromBinary(reader.ReadInt64());

            Normalize(config);
            return config;
        }

        private static void Normalize(CourseConfig config)
        {
            if (config.Name == null)
            {
                config.Name = string.Empty;
            }

            if (config.UmiOcrPath == null)
            {
                config.UmiOcrPath = string.Empty;
            }

            if (config.EndTextRegions == null)
            {
                config.EndTextRegions = new List<System.Drawing.Rectangle>();
            }

            // 只保留有效区域，并限制数量，避免异常数据拖慢识别。
            config.EndTextRegions.RemoveAll(region => region.Width <= 0 || region.Height <= 0);
            if (config.EndTextRegions.Count > MaxEndTextRegionCount)
            {
                config.EndTextRegions.RemoveRange(MaxEndTextRegionCount, config.EndTextRegions.Count - MaxEndTextRegionCount);
            }

            if (config.ScreenWidth < 0 || config.ScreenWidth > 100000)
            {
                config.ScreenWidth = 0;
            }

            if (config.ScreenHeight < 0 || config.ScreenHeight > 100000)
            {
                config.ScreenHeight = 0;
            }

            if (config.VideoCount < 0)
            {
                config.VideoCount = 0;
            }

            if (config.VideoCount > MaxCoordinate)
            {
                config.VideoCount = MaxCoordinate;
            }
        }

        private static void WriteText(BinaryWriter writer, string value)
        {
            value = value ?? string.Empty;
            if (value.Length > MaxTextChars)
            {
                value = value.Substring(0, MaxTextChars);
            }

            byte[] bytes = Encoding.UTF8.GetBytes(value);
            writer.Write(bytes.Length);
            writer.Write(bytes);
        }

        private static string ReadText(BinaryReader reader)
        {
            int length = reader.ReadInt32();
            if (length < 0 || length > MaxTextBytes)
            {
                throw new InvalidDataException("配置文本长度异常。");
            }

            byte[] bytes = reader.ReadBytes(length);
            if (bytes.Length != length)
            {
                throw new EndOfStreamException("配置文本数据不完整。");
            }

            return Encoding.UTF8.GetString(bytes);
        }

        private static void WriteRegions(BinaryWriter writer, List<System.Drawing.Rectangle> regions)
        {
            regions = regions ?? new List<System.Drawing.Rectangle>();
            List<System.Drawing.Rectangle> valid = regions.FindAll(
                region => region.Width > 0 && region.Height > 0);

            int count = Math.Min(valid.Count, MaxEndTextRegionCount);
            writer.Write(count);
            for (int i = 0; i < count; i++)
            {
                WriteRectangle(writer, valid[i]);
            }
        }

        private static List<System.Drawing.Rectangle> ReadRegions(BinaryReader reader)
        {
            int count = reader.ReadInt32();
            if (count < 0 || count > MaxEndTextRegionCount)
            {
                throw new InvalidDataException("结束语区域数量异常。");
            }

            List<System.Drawing.Rectangle> regions = new List<System.Drawing.Rectangle>(count);
            for (int i = 0; i < count; i++)
            {
                regions.Add(ReadRectangle(reader));
            }

            return regions;
        }

        private static void WriteRectangle(BinaryWriter writer, System.Drawing.Rectangle rectangle)
        {
            writer.Write(rectangle.X);
            writer.Write(rectangle.Y);
            writer.Write(rectangle.Width);
            writer.Write(rectangle.Height);
        }

        private static System.Drawing.Rectangle ReadRectangle(BinaryReader reader)
        {
            int x = reader.ReadInt32();
            int y = reader.ReadInt32();
            int width = reader.ReadInt32();
            int height = reader.ReadInt32();

            if (width < 0 || height < 0 || width > MaxCoordinate || height > MaxCoordinate)
            {
                throw new InvalidDataException("区域坐标数据无效。");
            }

            return new System.Drawing.Rectangle(x, y, width, height);
        }

        private static void WritePoint(BinaryWriter writer, System.Drawing.Point point)
        {
            writer.Write(point.X);
            writer.Write(point.Y);
        }

        private static System.Drawing.Point ReadPoint(BinaryReader reader)
        {
            int x = reader.ReadInt32();
            int y = reader.ReadInt32();

            if (x < -MaxCoordinate || x > MaxCoordinate || y < -MaxCoordinate || y > MaxCoordinate)
            {
                throw new InvalidDataException("鼠标坐标数据无效。");
            }

            return new System.Drawing.Point(x, y);
        }

        private static uint ComputeChecksum(byte[] data)
        {
            unchecked
            {
                uint hash = 2166136261u;
                for (int i = 0; i < data.Length; i++)
                {
                    hash ^= data[i];
                    hash *= 16777619u;
                }

                return hash;
            }
        }

        private void TryBackupBrokenFile()
        {
            try
            {
                if (!File.Exists(FilePath))
                {
                    return;
                }

                string backupPath = Path.Combine(
                    DirectoryPath,
                    string.Format("配置.corrupt-{0:yyyyMMdd-HHmmssfff}.bak", DateTime.Now));
                File.Copy(FilePath, backupPath, false);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("备份损坏配置文件失败：" + ex.Message);
            }
        }
    }
}
