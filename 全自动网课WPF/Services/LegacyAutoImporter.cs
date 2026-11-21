using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using 全自动网课WPF.Models;

namespace 全自动网课WPF.Services
{
    /// <summary>
    /// 自动导入旧版配置的结果。
    /// </summary>
    public sealed class LegacyAutoImportResult
    {
        /// <summary>
        /// 初始化 <see cref="LegacyAutoImportResult"/> 的新实例。
        /// </summary>
        public LegacyAutoImportResult()
        {
            Notices = new List<string>();
            Warnings = new List<string>();
        }

        /// <summary>
        /// 是否向当前配置写入了导入内容。
        /// </summary>
        public bool Changed { get; set; }

        /// <summary>
        /// 是否需要更新导入记录。
        /// </summary>
        public bool HasStateChanges { get; set; }

        /// <summary>
        /// 导入的配置集数量。
        /// </summary>
        public int ImportedSetCount { get; set; }

        /// <summary>
        /// 导入的课程配置数量。
        /// </summary>
        public int ImportedClassCount { get; set; }

        /// <summary>
        /// 第一个导入的配置集，便于导入后定位。
        /// </summary>
        public ConfigSet FirstImportedSet { get; set; }

        /// <summary>
        /// 面向用户的提示。
        /// </summary>
        public List<string> Notices { get; private set; }

        /// <summary>
        /// 面向用户的警告。
        /// </summary>
        public List<string> Warnings { get; private set; }

        internal LegacyImportState State { get; set; }

        /// <summary>
        /// 配置保存成功后写入导入记录，避免下次启动重复导入。
        /// </summary>
        public void CommitState(string configPath)
        {
            if (State != null)
            {
                LegacyAutoImporter.WriteState(configPath, State);
            }
        }
    }

    /// <summary>
    /// 启动或加载配置时自动检查并导入旧版配置。
    /// 导入采用追加方式，绝不覆盖用户已有配置；同名配置集会自动改名。
    /// </summary>
    public static class LegacyAutoImporter
    {
        private const string StateFileName = ".legacy-import-state.txt";
        private const string StatusImported = "imported";
        private const string StatusFailed = "failed";
        private static readonly string[] LegacyFileNames = { "配置.dat", "配置.txt" };

        /// <summary>
        /// 自动发现并导入可用旧版配置。
        /// </summary>
        /// <param name="document">当前配置对象，会被追加导入内容。</param>
        /// <param name="configPath">当前配置文件路径。</param>
        /// <param name="hadUserConfiguration">当前是否已有用户配置集；为 false 时用导入内容替换默认占位配置。</param>
        public static LegacyAutoImportResult Discover(ConfigDocument document, string configPath, bool hadUserConfiguration)
        {
            LegacyAutoImportResult result = new LegacyAutoImportResult();
            if (document == null || document.Data == null)
            {
                return result;
            }

            if (document.Data.Configs == null)
            {
                document.Data.Configs = new System.Collections.ObjectModel.ObservableCollection<ConfigSet>();
            }

            LegacyImportState state = LoadState(configPath);
            result.State = state;
            result.HasStateChanges = false;
            bool clearedPlaceholder = false;
            bool ocrApplied = false;
            bool renamed = false;
            HashSet<string> existingNames = new HashSet<string>(
                document.Data.Configs.Where(item => item != null).Select(item => item.Name ?? string.Empty),
                StringComparer.CurrentCultureIgnoreCase);

            foreach (string candidate in FindCandidates(configPath))
            {
                string hash;
                try
                {
                    hash = ComputeHash(candidate);
                }
                catch (Exception)
                {
                    result.Warnings.Add("发现一个旧版配置，但无法读取；已跳过，现有配置保持不变。");
                    continue;
                }

                LegacyImportEntry previous = state.Entries.FirstOrDefault(
                    item => string.Equals(item.Path, candidate, StringComparison.OrdinalIgnoreCase));
                if (hadUserConfiguration
                    && previous != null
                    && string.Equals(previous.Hash, hash, StringComparison.OrdinalIgnoreCase)
                    && (string.Equals(previous.Status, StatusImported, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(previous.Status, StatusFailed, StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                LegacyMigrationResult migration = LegacyConfigMigrator.Read(candidate);
                if (!migration.Success)
                {
                    result.Warnings.Add("发现一个旧版配置，但无法自动导入；文件可能已损坏，现有配置保持不变。");
                    SetStateEntry(state, candidate, hash, StatusFailed, migration.Error);
                    result.HasStateChanges = true;
                    continue;
                }

                if (!hadUserConfiguration && !clearedPlaceholder)
                {
                    document.Data.Configs.Clear();
                    existingNames.Clear();
                    clearedPlaceholder = true;
                }

                bool hasExistingSets = document.Data.Configs.Count > 0;
                if (!ocrApplied && !hasExistingSets && migration.Ocr != null)
                {
                    document.Data.Ocr = CloneOcr(migration.Ocr);
                    ocrApplied = true;
                }
                else if (migration.Ocr != null && !OcrEquivalent(document.Data.Ocr, migration.Ocr))
                {
                    result.Warnings.Add("旧版配置使用的文字识别方式与当前设置不同。为避免覆盖现有设置，已保留当前文字识别方式；请确认它适合导入的课程。");
                }

                foreach (ConfigSet source in migration.Sets)
                {
                    ConfigSet copy = ConfigDocumentFactory.CloneSet(source);
                    if (copy == null)
                    {
                        continue;
                    }

                    string desiredName = string.IsNullOrWhiteSpace(copy.Name) ? "旧版配置" : copy.Name.Trim();
                    string uniqueName = MakeUniqueName(desiredName, existingNames);
                    if (!string.Equals(desiredName, uniqueName, StringComparison.Ordinal))
                    {
                        renamed = true;
                    }

                    copy.Name = uniqueName;
                    copy.IsExpanded = true;
                    copy.IsSelected = false;
                    if (copy.Classes != null)
                    {
                        foreach (ConfigClass item in copy.Classes)
                        {
                            if (item != null)
                            {
                                item.Id = Guid.NewGuid().ToString("D");
                                item.IsSelected = false;
                            }
                        }
                    }

                    document.Data.Configs.Add(copy);
                    existingNames.Add(uniqueName);
                    result.ImportedSetCount++;
                    result.ImportedClassCount += copy.Classes == null ? 0 : copy.Classes.Count;
                    if (result.FirstImportedSet == null)
                    {
                        result.FirstImportedSet = copy;
                    }
                }

                foreach (string warning in migration.Warnings)
                {
                    result.Warnings.Add(warning);
                }

                SetStateEntry(state, candidate, hash, StatusImported, null);
                result.HasStateChanges = true;
                result.Changed = true;
            }

            if (result.Changed)
            {
                foreach (ConfigSet set in document.Data.Configs)
                {
                    if (set != null)
                    {
                        set.IsExpanded = true;
                    }
                }

                result.Notices.Add(string.Format(
                    "已自动导入 {0} 个配置集、{1} 门课程配置。",
                    result.ImportedSetCount,
                    result.ImportedClassCount));
                if (renamed)
                {
                    result.Notices.Add("遇到同名配置集时已自动改名，未覆盖现有配置。");
                }
            }

            return result;
        }

        /// <summary>
        /// 写入导入状态文件。
        /// </summary>
        public static void WriteState(string configPath, LegacyImportState state)
        {
            if (state == null)
            {
                return;
            }

            try
            {
                string path = GetStatePath(configPath);
                string directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                StringBuilder text = new StringBuilder();
                text.AppendLine("version=1");
                if (state.Entries != null)
                {
                    foreach (LegacyImportEntry entry in state.Entries)
                    {
                        if (entry == null)
                        {
                            continue;
                        }

                        text.Append(EncodeStateField(entry.Path)).Append('|')
                            .Append(EncodeStateField(entry.Hash)).Append('|')
                            .Append(EncodeStateField(entry.Status)).Append('|')
                            .Append(EncodeStateField(entry.Message)).Append('|')
                            .AppendLine(EncodeStateField(entry.CheckedAt));
                    }
                }

                File.WriteAllText(path, text.ToString(), new UTF8Encoding(false));
            }
            catch (Exception)
            {
                // 状态记录失败不应影响配置导入本身。
            }
        }

        private static LegacyImportState LoadState(string configPath)
        {
            try
            {
                string path = GetStatePath(configPath);
                if (File.Exists(path))
                {
                    LegacyImportState state = new LegacyImportState();
                    foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
                    {
                        if (string.IsNullOrWhiteSpace(line) || line.StartsWith("version=", StringComparison.Ordinal))
                        {
                            continue;
                        }

                        string[] parts = line.Split(new[] { '|' }, 5);
                        if (parts.Length != 5)
                        {
                            continue;
                        }

                        state.Entries.Add(new LegacyImportEntry
                        {
                            Path = DecodeStateField(parts[0]),
                            Hash = DecodeStateField(parts[1]),
                            Status = DecodeStateField(parts[2]),
                            Message = DecodeStateField(parts[3]),
                            CheckedAt = DecodeStateField(parts[4])
                        });
                    }

                    return state;
                }
            }
            catch (Exception)
            {
            }

            return new LegacyImportState();
        }

        private static string GetStatePath(string configPath)
        {
            string directory = string.IsNullOrWhiteSpace(configPath) ? AppPaths.BaseDirectory : Path.GetDirectoryName(configPath);
            if (string.IsNullOrEmpty(directory))
            {
                directory = AppPaths.BaseDirectory;
            }

            return Path.Combine(directory, StateFileName);
        }

        private static string EncodeStateField(string value)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(value ?? string.Empty));
        }

        private static string DecodeStateField(string value)
        {
            try
            {
                return Encoding.UTF8.GetString(Convert.FromBase64String(value ?? string.Empty));
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        private static void SetStateEntry(LegacyImportState state, string path, string hash, string status, string message)
        {
            LegacyImportEntry entry = state.Entries.FirstOrDefault(
                item => string.Equals(item.Path, path, StringComparison.OrdinalIgnoreCase));
            if (entry == null)
            {
                entry = new LegacyImportEntry();
                state.Entries.Add(entry);
            }

            entry.Path = path;
            entry.Hash = hash;
            entry.Status = status;
            entry.Message = message ?? string.Empty;
            entry.CheckedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        }

        private static IEnumerable<string> FindCandidates(string configPath)
        {
            List<string> directories = new List<string>();
            AddDirectory(directories, string.IsNullOrWhiteSpace(configPath) ? null : Path.GetDirectoryName(configPath));
            AddDirectory(directories, AppPaths.BaseDirectory);

            string configDirectory = string.IsNullOrWhiteSpace(configPath) ? AppPaths.BaseDirectory : Path.GetDirectoryName(configPath);
            AddAncestors(directories, configDirectory);
            AddAncestors(directories, AppPaths.BaseDirectory);

            List<string> expanded = new List<string>(directories);
            foreach (string directory in directories)
            {
                AddDirectory(expanded, Path.Combine(directory, "全自动网课"));
                AddDirectory(expanded, Path.Combine(directory, "全自动网课", "bin", "Debug"));
                AddDirectory(expanded, Path.Combine(directory, "全自动网课", "bin", "Release"));
            }

            HashSet<string> seenDirectories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<string> files = new List<string>();
            foreach (string directory in expanded)
            {
                if (!seenDirectories.Add(directory))
                {
                    continue;
                }

                // 同一目录同时存在二进制配置和文本配置时，优先使用较新的二进制配置，避免重复导入。
                string binary = Path.Combine(directory, LegacyFileNames[0]);
                string text = Path.Combine(directory, LegacyFileNames[1]);
                if (File.Exists(binary))
                {
                    files.Add(Path.GetFullPath(binary));
                }
                else if (File.Exists(text))
                {
                    files.Add(Path.GetFullPath(text));
                }
            }

            return files;
        }

        private static void AddAncestors(List<string> directories, string directory)
        {
            if (string.IsNullOrWhiteSpace(directory))
            {
                return;
            }

            try
            {
                DirectoryInfo info = new DirectoryInfo(directory);
                for (int depth = 0; depth < 6 && info != null; depth++)
                {
                    AddDirectory(directories, info.FullName);
                    info = info.Parent;
                }
            }
            catch (Exception)
            {
            }
        }

        private static void AddDirectory(List<string> directories, string directory)
        {
            if (string.IsNullOrWhiteSpace(directory))
            {
                return;
            }

            string fullPath;
            try
            {
                fullPath = Path.GetFullPath(directory);
            }
            catch (Exception)
            {
                return;
            }

            if (!directories.Any(item => string.Equals(item, fullPath, StringComparison.OrdinalIgnoreCase)))
            {
                directories.Add(fullPath);
            }
        }

        private static string ComputeHash(string path)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                byte[] hash = sha.ComputeHash(stream);
                StringBuilder text = new StringBuilder(hash.Length * 2);
                foreach (byte value in hash)
                {
                    text.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                }

                return text.ToString();
            }
        }

        private static string MakeUniqueName(string baseName, HashSet<string> existingNames)
        {
            string name = string.IsNullOrWhiteSpace(baseName) ? "旧版配置" : baseName.Trim();
            string candidate = name;
            int suffix = 2;
            while (existingNames.Contains(candidate))
            {
                candidate = string.Format(CultureInfo.CurrentCulture, "{0} ({1})", name, suffix);
                suffix++;
            }

            return candidate;
        }

        private static bool OcrEquivalent(OcrSettings first, OcrSettings second)
        {
            if (first == null || second == null)
            {
                return first == null && second == null;
            }

            if (first.Type != second.Type)
            {
                return false;
            }

            if (first.Type == 1)
            {
                return true;
            }

            string firstPath = AppPaths.ResolveFullPath(first.UmiPath);
            string secondPath = AppPaths.ResolveFullPath(second.UmiPath);
            return string.Equals(firstPath, secondPath, StringComparison.OrdinalIgnoreCase)
                && first.UmiHttpPort == second.UmiHttpPort;
        }

        private static OcrSettings CloneOcr(OcrSettings source)
        {
            if (source == null)
            {
                return new OcrSettings();
            }

            return new OcrSettings
            {
                Type = source.Type,
                UmiPath = source.UmiPath,
                UmiHttpPort = source.UmiHttpPort
            };
        }
    }

    /// <summary>
    /// 旧版配置自动导入记录。
    /// </summary>
    public sealed class LegacyImportState
    {
        /// <summary>
        /// 初始化 <see cref="LegacyImportState"/> 的新实例。
        /// </summary>
        public LegacyImportState()
        {
            Entries = new List<LegacyImportEntry>();
        }

        /// <summary>
        /// 已检查的文件记录。
        /// </summary>
        public List<LegacyImportEntry> Entries { get; set; }
    }

    /// <summary>
    /// 单个旧版配置文件的导入记录。
    /// </summary>
    public sealed class LegacyImportEntry
    {
        /// <summary>文件完整路径。</summary>
        public string Path { get; set; }

        /// <summary>文件内容哈希。</summary>
        public string Hash { get; set; }

        /// <summary>导入状态。</summary>
        public string Status { get; set; }

        /// <summary>附加说明。</summary>
        public string Message { get; set; }

        /// <summary>检查时间。</summary>
        public string CheckedAt { get; set; }
    }
}
