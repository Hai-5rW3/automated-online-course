using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace 全自动网课核心
{
    /// <summary>
    /// 主窗口：配置库管理、配置编辑、区域/坐标拾取以及监视器启停。
    /// </summary>
    public partial class FormMain : Form
    {
        private const string LogFileName = "全自动网课.log";
        private const string AllResolutionsText = "全部分辨率";
        private const string AllCoursesText = "全部课程类型";
        private const int DesignClientWidth = 1280;
        private const int DesignSplitterDistance = 380;
        private const int MaxEndTextRegionCount = 32;

        private readonly ConfigStore configStore;
        private readonly List<CourseConfig> configs;
        private readonly Logger logger;
        private readonly AutomateClass automateClass;

        private CourseConfig editingConfig;
        private List<Rectangle> endTextRegions = new List<Rectangle>();
        private Rectangle? questionRegion;
        private Rectangle? optionRegion;
        private Point? blankPoint;
        private Point? closeQuestionPoint;
        private Point? closeTipsPoint;
        private Point? nextVideoPoint;
        private Point? closeVideoPoint;

        private bool suppressEditorEvents;
        private bool suppressListEvents;
        private bool suppressFilterEvents;
        private bool isDirty;
        private bool isRunning;
        private bool isPicking;
        private bool isInitialized;
        private DateTime lastInputErrorShown = DateTime.MinValue;

        /// <summary>
        /// 初始化 <see cref="FormMain"/> 的新实例。
        /// </summary>
        public FormMain()
        {
            InitializeComponent();

            configStore = new ConfigStore();
            configs = new List<CourseConfig>();

            logger = new Logger();
            logger.AddOutput(new TextBoxLogOutput(textBoxLogText));
            try
            {
                logger.AddOutput(new FileLogOutput(Path.Combine(configStore.DirectoryPath, LogFileName)));
            }
            catch (Exception ex)
            {
                logger.Error("创建文件日志失败，日志只会显示在界面中。", ex);
            }

            logger.Info("程序启动");

            automateClass = new AutomateClass(logger);
            automateClass.InputError += AutomateClass_InputError;

            InitializeComboBoxes();
            textBoxHelp.Text = BuildHelpText();
            LoadConfigs();
            RefreshFilterOptions();

            if (configs.Count > 0)
            {
                CourseConfig first = GetFilteredConfigs().FirstOrDefault() ?? configs[0];
                RefreshConfigList(first.Id);
                LoadConfigToEditor(first.Clone());
            }
            else
            {
                StartNewEditor();
            }

            isInitialized = true;
            UpdateUiState();
            logger.Info(string.Format("配置库已载入，共 {0} 条配置。配置文件：{1}", configs.Count, configStore.FilePath));
        }

        #region 初始化与配置载入

        /// <summary>
        /// 窗体加载时按当前 DPI 调整分隔条与列表列宽。
        /// SplitContainer.SplitterDistance 与 ListView 列宽不会随 AutoScaleMode.Dpi 自动缩放，
        /// 因此这里以设计宽度为基准手动换算，避免高 DPI 下左侧配置库被压窄、列文字被截断。
        /// </summary>
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            ApplyDpiLayout();
        }

        private void ApplyDpiLayout()
        {
            Rectangle workingArea = Screen.FromControl(this).WorkingArea;
            int maxWidth = Math.Max(800, workingArea.Width - 8);
            int maxHeight = Math.Max(600, workingArea.Height - 8);
            bool resized = false;

            if (Width > maxWidth)
            {
                Width = maxWidth;
                resized = true;
            }

            if (Height > maxHeight)
            {
                Height = maxHeight;
                resized = true;
            }

            if (resized)
            {
                // 窗体大于屏幕可用区域时收缩并重新居中，避免标题栏按钮或底部状态栏跑到屏幕外。
                Location = new Point(
                    workingArea.Left + (workingArea.Width - Width) / 2,
                    workingArea.Top + (workingArea.Height - Height) / 2);
            }

            float scale = ClientSize.Width / (float)DesignClientWidth;
            if (scale <= 0F)
            {
                return;
            }

            int desiredDistance = (int)Math.Round(DesignSplitterDistance * scale);
            int maxDistance = splitMain.Width - splitMain.Panel2MinSize - splitMain.SplitterWidth;
            if (desiredDistance > maxDistance)
            {
                desiredDistance = maxDistance;
            }

            if (desiredDistance > splitMain.Panel1MinSize && desiredDistance != splitMain.SplitterDistance)
            {
                splitMain.SplitterDistance = desiredDistance;
            }

            // 状态文字的 Width 在部分 DPI 环境下会被重复缩放，这里按按钮位置显式对齐，避免压住“开始”按钮。
            int runLabelWidth = (int)Math.Round(150 * scale);
            int runLabelHeight = (int)Math.Round(24 * scale);
            int runLabelGap = (int)Math.Round(16 * scale);
            int runLabelLeft = btnToggleRun.Left - runLabelGap - runLabelWidth;
            int runLabelTop = btnToggleRun.Top + (btnToggleRun.Height - runLabelHeight) / 2;
            labelRunState.SetBounds(runLabelLeft, runLabelTop, runLabelWidth, runLabelHeight);

            splitMain.PerformLayout();
            ApplyConfigListColumnWidths();
        }

        private void ApplyConfigListColumnWidths()
        {
            int available = listViewConfigs.ClientSize.Width - 4;
            if (available <= 120)
            {
                return;
            }

            const int designName = 136;
            const int designResolution = 96;
            const int designCourse = 100;
            const int designTotal = designName + designResolution + designCourse;

            int nameWidth = available * designName / designTotal;
            int resolutionWidth = available * designResolution / designTotal;
            int courseWidth = available - nameWidth - resolutionWidth;

            if (courseWidth < 60)
            {
                return;
            }

            columnName.Width = nameWidth;
            columnResolution.Width = resolutionWidth;
            columnCourse.Width = courseWidth;
        }

        private void InitializeComboBoxes()
        {
            comboCourseType.Items.Clear();
            foreach (EnumOption<CourseType> option in EnumOptions.CourseTypes)
            {
                comboCourseType.Items.Add(option);
            }

            comboOcrEngine.Items.Clear();
            foreach (EnumOption<OcrEngineType> option in EnumOptions.OcrEngines)
            {
                comboOcrEngine.Items.Add(option);
            }

            comboResolution.Items.Clear();
            AddResolutionOption(Screen.PrimaryScreen.Bounds.Width, Screen.PrimaryScreen.Bounds.Height);
            AddResolutionOption(3840, 2160);
            AddResolutionOption(2560, 1440);
            AddResolutionOption(1920, 1080);
            AddResolutionOption(1600, 900);
            AddResolutionOption(1366, 768);
            AddResolutionOption(1280, 720);

            Rectangle bounds = Screen.PrimaryScreen.Bounds;
            comboResolution.Text = string.Format("{0} × {1}", bounds.Width, bounds.Height);
        }

        private void LoadConfigs()
        {
            bool fileExisted = configStore.Exists;
            string error;
            List<CourseConfig> loaded = configStore.Load(out error);

            configs.Clear();
            configs.AddRange(loaded);

            if (!string.IsNullOrEmpty(error))
            {
                logger.Error("读取二进制配置失败：" + error);
                MessageBox.Show(
                    "配置文件读取失败，损坏的文件已自动备份，程序将使用空配置库。\r\n\r\n" + error,
                    "配置读取失败",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }

            if (!fileExisted && File.Exists(configStore.LegacyTextPath))
            {
                TryImportLegacyConfig();
            }
        }

        private void TryImportLegacyConfig()
        {
            Rectangle bounds = Screen.PrimaryScreen.Bounds;
            CourseConfig imported;
            string error;

            if (!LegacyConfigImporter.TryLoad(
                configStore.LegacyTextPath,
                bounds.Width,
                bounds.Height,
                out imported,
                out error))
            {
                logger.Warn("旧版配置（配置.txt）自动导入失败：" + error);
                return;
            }

            configs.Add(imported);
            try
            {
                configStore.Save(configs);
                logger.Info("已从旧版 配置.txt 自动导入 1 条配置。");
            }
            catch (Exception ex)
            {
                logger.Error("旧版配置导入后保存失败", ex);
            }
        }

        private void StartNewEditor()
        {
            suppressListEvents = true;
            try
            {
                listViewConfigs.SelectedItems.Clear();
            }
            finally
            {
                suppressListEvents = false;
            }

            editingConfig = CreateDefaultConfig();
            LoadConfigToEditor(editingConfig);
            SetDirty(false);
            tabMain.SelectedTab = tabConfig;

            if (textBoxName.CanFocus)
            {
                textBoxName.Focus();
                textBoxName.SelectAll();
            }
        }

        private CourseConfig CreateDefaultConfig()
        {
            Rectangle bounds = Screen.PrimaryScreen.Bounds;
            return new CourseConfig
            {
                Id = Guid.NewGuid(),
                Name = string.Format("新配置 {0}", configs.Count + 1),
                ScreenWidth = bounds.Width,
                ScreenHeight = bounds.Height,
                CourseType = CourseType.PsychologicalHealth,
                OcrEngine = OcrEngineType.WindowsOcr,
                UmiOcrPath = string.Empty,
                VideoCount = 100,
                UpdatedAt = DateTime.Now
            };
        }

        private void LoadConfigToEditor(CourseConfig config)
        {
            if (config == null)
            {
                return;
            }

            suppressEditorEvents = true;
            try
            {
                editingConfig = config;

                textBoxName.Text = config.Name ?? string.Empty;

                if (config.ScreenWidth > 0 && config.ScreenHeight > 0)
                {
                    AddResolutionOption(config.ScreenWidth, config.ScreenHeight);
                    comboResolution.Text = config.ResolutionText;
                }
                else
                {
                    Rectangle bounds = Screen.PrimaryScreen.Bounds;
                    comboResolution.Text = string.Format("{0} × {1}", bounds.Width, bounds.Height);
                }

                comboCourseType.SelectedItem = EnumOptions.GetCourseOption(config.CourseType);
                comboOcrEngine.SelectedItem = EnumOptions.GetOcrOption(config.OcrEngine);
                textBoxUmiPath.Text = config.UmiOcrPath ?? string.Empty;
                numericVideoCount.Value = ClampVideoCount(config.VideoCount);

                endTextRegions = FilterEndTextRegions(config.EndTextRegions);
                questionRegion = ToNullableRegion(config.QuestionRegion);
                optionRegion = ToNullableRegion(config.OptionRegion);
                blankPoint = ToNullablePoint(config.QuestionBlankPoint);
                closeQuestionPoint = ToNullablePoint(config.CloseQuestionPoint);
                closeTipsPoint = ToNullablePoint(config.CloseTipsPoint);
                nextVideoPoint = ToNullablePoint(config.NextVideoPoint);
                closeVideoPoint = ToNullablePoint(config.CloseVideoPoint);

                UpdateCoordinateDisplays();
                UpdateUmiButtonState();
            }
            finally
            {
                suppressEditorEvents = false;
            }

            SetDirty(false);
            UpdateUiState();
        }

        private void AddResolutionOption(int width, int height)
        {
            if (width <= 0 || height <= 0)
            {
                return;
            }

            foreach (object item in comboResolution.Items)
            {
                ResolutionOption option = item as ResolutionOption;
                if (option != null && option.Width == width && option.Height == height)
                {
                    return;
                }
            }

            comboResolution.Items.Add(new ResolutionOption(width, height));
        }

        #endregion

        #region 配置库列表与筛选

        private IEnumerable<CourseConfig> GetFilteredConfigs()
        {
            ResolutionOption resolution = comboFilterResolution.SelectedItem as ResolutionOption;
            EnumOption<CourseType> course = comboFilterCourse.SelectedItem as EnumOption<CourseType>;

            return configs
                .Where(config =>
                    (resolution == null || (config.ScreenWidth == resolution.Width && config.ScreenHeight == resolution.Height))
                    && (course == null || config.CourseType == course.Value))
                .OrderByDescending(config => config.UpdatedAt)
                .ThenBy(config => config.Name, StringComparer.CurrentCulture);
        }

        private void RefreshFilterOptions()
        {
            suppressFilterEvents = true;
            try
            {
                string previousResolution = comboFilterResolution.SelectedItem != null
                    ? comboFilterResolution.SelectedItem.ToString()
                    : null;
                string previousCourse = comboFilterCourse.SelectedItem != null
                    ? comboFilterCourse.SelectedItem.ToString()
                    : null;

                comboFilterResolution.Items.Clear();
                comboFilterResolution.Items.Add(AllResolutionsText);

                List<ResolutionOption> resolutions = new List<ResolutionOption>();
                foreach (CourseConfig config in configs)
                {
                    if (config.ScreenWidth <= 0 || config.ScreenHeight <= 0)
                    {
                        continue;
                    }

                    bool exists = resolutions.Any(option =>
                        option.Width == config.ScreenWidth && option.Height == config.ScreenHeight);
                    if (!exists)
                    {
                        resolutions.Add(new ResolutionOption(config.ScreenWidth, config.ScreenHeight));
                    }
                }

                foreach (ResolutionOption option in resolutions
                    .OrderByDescending(item => item.Width)
                    .ThenByDescending(item => item.Height))
                {
                    comboFilterResolution.Items.Add(option);
                }

                comboFilterResolution.SelectedIndex = FindComboIndex(comboFilterResolution, previousResolution, 0);

                comboFilterCourse.Items.Clear();
                comboFilterCourse.Items.Add(AllCoursesText);
                foreach (EnumOption<CourseType> option in EnumOptions.CourseTypes)
                {
                    comboFilterCourse.Items.Add(option);
                }

                comboFilterCourse.SelectedIndex = FindComboIndex(comboFilterCourse, previousCourse, 0);
            }
            finally
            {
                suppressFilterEvents = false;
            }
        }

        private static int FindComboIndex(ComboBox comboBox, string text, int fallback)
        {
            if (!string.IsNullOrEmpty(text))
            {
                for (int i = 0; i < comboBox.Items.Count; i++)
                {
                    if (string.Equals(comboBox.Items[i].ToString(), text, StringComparison.Ordinal))
                    {
                        return i;
                    }
                }
            }

            return comboBox.Items.Count > fallback ? fallback : -1;
        }

        private void RefreshConfigList(Guid? selectId)
        {
            if (!selectId.HasValue && editingConfig != null)
            {
                selectId = editingConfig.Id;
            }

            suppressListEvents = true;
            try
            {
                listViewConfigs.BeginUpdate();
                listViewConfigs.Items.Clear();

                foreach (CourseConfig config in GetFilteredConfigs())
                {
                    ListViewItem item = new ListViewItem(config.Name ?? string.Empty);
                    item.SubItems.Add(config.ResolutionText);
                    item.SubItems.Add(EnumText.GetDisplayName(config.CourseType));
                    item.Tag = config;
                    item.ToolTipText = string.Format("更新于 {0:yyyy-MM-dd HH:mm:ss}", config.UpdatedAt);
                    listViewConfigs.Items.Add(item);

                    if (selectId.HasValue && config.Id == selectId.Value)
                    {
                        item.Selected = true;
                        item.Focused = true;
                    }
                }
            }
            finally
            {
                listViewConfigs.EndUpdate();
                suppressListEvents = false;
            }
        }

        private void SelectListItem(Guid? id)
        {
            suppressListEvents = true;
            try
            {
                foreach (ListViewItem item in listViewConfigs.Items)
                {
                    CourseConfig config = item.Tag as CourseConfig;
                    bool match = id.HasValue && config != null && config.Id == id.Value;
                    item.Selected = match;
                    if (match)
                    {
                        item.Focused = true;
                    }
                }
            }
            finally
            {
                suppressListEvents = false;
            }
        }

        private void ResetFiltersIfHidden(CourseConfig config)
        {
            suppressFilterEvents = true;
            try
            {
                ResolutionOption resolution = comboFilterResolution.SelectedItem as ResolutionOption;
                if (resolution != null
                    && (resolution.Width != config.ScreenWidth || resolution.Height != config.ScreenHeight))
                {
                    comboFilterResolution.SelectedIndex = 0;
                }

                EnumOption<CourseType> course = comboFilterCourse.SelectedItem as EnumOption<CourseType>;
                if (course != null && course.Value != config.CourseType)
                {
                    comboFilterCourse.SelectedIndex = 0;
                }
            }
            finally
            {
                suppressFilterEvents = false;
            }
        }

        private void Filter_Changed(object sender, EventArgs e)
        {
            if (!isInitialized || suppressFilterEvents)
            {
                return;
            }

            RefreshConfigList(editingConfig != null ? editingConfig.Id : (Guid?)null);
        }

        private void BtnFilterReset_Click(object sender, EventArgs e)
        {
            suppressFilterEvents = true;
            try
            {
                if (comboFilterResolution.Items.Count > 0)
                {
                    comboFilterResolution.SelectedIndex = 0;
                }

                if (comboFilterCourse.Items.Count > 0)
                {
                    comboFilterCourse.SelectedIndex = 0;
                }
            }
            finally
            {
                suppressFilterEvents = false;
            }

            RefreshConfigList(editingConfig != null ? editingConfig.Id : (Guid?)null);
        }

        private void ListViewConfigs_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!isInitialized || suppressListEvents || listViewConfigs.SelectedItems.Count == 0)
            {
                return;
            }

            CourseConfig selected = listViewConfigs.SelectedItems[0].Tag as CourseConfig;
            if (selected == null || (editingConfig != null && selected.Id == editingConfig.Id))
            {
                return;
            }

            if (!ConfirmSaveOrDiscard())
            {
                SelectListItem(editingConfig != null ? editingConfig.Id : (Guid?)null);
                return;
            }

            LoadConfigToEditor(selected.Clone());
            SelectListItem(selected.Id);
        }

        #endregion

        #region 配置编辑、保存与删除

        private void Editor_Changed(object sender, EventArgs e)
        {
            if (!isInitialized || suppressEditorEvents)
            {
                return;
            }

            if (sender == comboOcrEngine)
            {
                UpdateUmiButtonState();
            }

            SetDirty(true);
        }

        private void UpdateUmiButtonState()
        {
            EnumOption<OcrEngineType> option = comboOcrEngine.SelectedItem as EnumOption<OcrEngineType>;
            bool useUmi = option != null && option.Value == OcrEngineType.UmiOcr;

            btnBrowseUmi.Enabled = useUmi;
            textBoxUmiPath.BackColor = useUmi
                ? Color.White
                : Color.FromArgb(243, 244, 246);
        }

        private void BtnBrowseUmi_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "选择 Umi-OCR 程序文件";
                dialog.Filter = "可执行程序 (*.exe)|*.exe|所有文件 (*.*)|*.*";
                dialog.CheckFileExists = true;
                dialog.Multiselect = false;

                string current = textBoxUmiPath.Text.Trim();
                if (current.Length > 0)
                {
                    try
                    {
                        string directory = Path.GetDirectoryName(current);
                        if (!string.IsNullOrEmpty(directory) && Directory.Exists(directory))
                        {
                            dialog.InitialDirectory = directory;
                        }
                    }
                    catch (Exception)
                    {
                        // 路径格式异常时忽略初始目录，不影响选择。
                    }
                }

                try
                {
                    if (dialog.ShowDialog(this) == DialogResult.OK)
                    {
                        textBoxUmiPath.Text = dialog.FileName;
                    }
                }
                catch (Exception ex)
                {
                    logger.Error("选择 Umi-OCR 程序失败", ex);
                    MessageBox.Show(this, "选择文件失败：\r\n" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private CourseConfig TryReadEditor(out string error)
        {
            error = null;

            if (editingConfig == null)
            {
                editingConfig = CreateDefaultConfig();
            }

            int width;
            int height;
            if (!TryParseResolution(comboResolution.Text, out width, out height))
            {
                error = "屏幕分辨率格式无效。请从下拉列表中选择，或按“1920 × 1080”的格式输入。";
                return editingConfig;
            }

            EnumOption<CourseType> course = comboCourseType.SelectedItem as EnumOption<CourseType>;
            EnumOption<OcrEngineType> ocr = comboOcrEngine.SelectedItem as EnumOption<OcrEngineType>;

            CourseConfig config = editingConfig;
            config.Name = string.IsNullOrWhiteSpace(textBoxName.Text) ? "未命名配置" : textBoxName.Text.Trim();
            config.ScreenWidth = width;
            config.ScreenHeight = height;
            config.CourseType = course != null ? course.Value : CourseType.PsychologicalHealth;
            config.OcrEngine = ocr != null ? ocr.Value : OcrEngineType.WindowsOcr;
            config.UmiOcrPath = textBoxUmiPath.Text.Trim();
            config.EndTextRegions = new List<Rectangle>(endTextRegions);
            config.QuestionRegion = questionRegion ?? Rectangle.Empty;
            config.OptionRegion = optionRegion ?? Rectangle.Empty;
            config.QuestionBlankPoint = blankPoint ?? Point.Empty;
            config.CloseQuestionPoint = closeQuestionPoint ?? Point.Empty;
            config.CloseTipsPoint = closeTipsPoint ?? Point.Empty;
            config.NextVideoPoint = nextVideoPoint ?? Point.Empty;
            config.CloseVideoPoint = closeVideoPoint ?? Point.Empty;
            config.VideoCount = (int)numericVideoCount.Value;
            config.UpdatedAt = DateTime.Now;

            return config;
        }

        private static bool TryParseResolution(string text, out int width, out int height)
        {
            width = 0;
            height = 0;

            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            string normalized = text
                .Replace("×", "x")
                .Replace("X", "x")
                .Replace("*", "x")
                .Replace(" ", string.Empty)
                .Replace("\t", string.Empty);

            string[] parts = normalized.Split(new char[] { 'x' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2)
            {
                return false;
            }

            return int.TryParse(parts[0], out width)
                && int.TryParse(parts[1], out height)
                && width > 0 && width <= 20000
                && height > 0 && height <= 20000;
        }

        private bool SaveCurrentConfig()
        {
            string error;
            CourseConfig config = TryReadEditor(out error);

            if (!string.IsNullOrEmpty(error))
            {
                MessageBox.Show(this, error, "无法保存", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (string.IsNullOrWhiteSpace(textBoxName.Text))
            {
                suppressEditorEvents = true;
                try
                {
                    textBoxName.Text = config.Name;
                }
                finally
                {
                    suppressEditorEvents = false;
                }
            }

            int index = configs.FindIndex(item => item.Id == config.Id);
            CourseConfig previous = index >= 0 ? configs[index] : null;

            if (index >= 0)
            {
                configs[index] = config;
            }
            else
            {
                configs.Add(config);
            }

            try
            {
                configStore.Save(configs);
            }
            catch (Exception ex)
            {
                if (index >= 0)
                {
                    configs[index] = previous;
                }
                else
                {
                    configs.Remove(config);
                }

                logger.Error("保存配置失败", ex);
                MessageBox.Show(
                    this,
                    "保存配置失败：\r\n" + ex.Message + "\r\n\r\n配置文件：" + configStore.FilePath,
                    "保存失败",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return false;
            }

            editingConfig = config;
            SetDirty(false);

            RefreshFilterOptions();
            ResetFiltersIfHidden(config);
            RefreshConfigList(config.Id);
            SelectListItem(config.Id);

            logger.Info("配置已保存：" + config.Name);
            return true;
        }

        private bool ConfirmSaveOrDiscard()
        {
            if (!isDirty)
            {
                return true;
            }

            DialogResult result = MessageBox.Show(
                this,
                "当前配置尚未保存，是否保存？",
                "未保存的配置",
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question);

            if (result == DialogResult.Cancel)
            {
                return false;
            }

            if (result == DialogResult.Yes)
            {
                return SaveCurrentConfig();
            }

            return true;
        }

        private void BtnNew_Click(object sender, EventArgs e)
        {
            if (!ConfirmSaveOrDiscard())
            {
                return;
            }

            StartNewEditor();
            logger.Info("新建配置");
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (SaveCurrentConfig())
            {
                logger.Info("配置已保存");
            }
        }

        private void BtnCopy_Click(object sender, EventArgs e)
        {
            string error;
            CourseConfig source = TryReadEditor(out error);

            if (!string.IsNullOrEmpty(error))
            {
                MessageBox.Show(this, error, "无法复制", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // 复制前先把当前修改保存到原配置，避免“原配置未保存、副本却保存了”的歧义。
            bool needsSave = isDirty || !configs.Any(item => item.Id == source.Id);
            if (needsSave)
            {
                if (!SaveCurrentConfig())
                {
                    return;
                }

                source = editingConfig;
            }

            CourseConfig copy = source.CloneAsNew();
            copy.Name = MakeUniqueConfigName(copy.Name);
            copy.UpdatedAt = DateTime.Now;
            configs.Add(copy);

            try
            {
                configStore.Save(configs);
            }
            catch (Exception ex)
            {
                configs.Remove(copy);
                logger.Error("复制配置失败", ex);
                MessageBox.Show(
                    this,
                    "复制配置失败：\r\n" + ex.Message,
                    "复制失败",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }

            logger.Info(string.Format("已复制配置：{0} -> {1}", source.Name, copy.Name));

            RefreshFilterOptions();
            ResetFiltersIfHidden(copy);
            RefreshConfigList(copy.Id);
            LoadConfigToEditor(copy.Clone());
            SelectListItem(copy.Id);
            UpdateUiState();
        }

        private string MakeUniqueConfigName(string baseName)
        {
            string name = string.IsNullOrWhiteSpace(baseName) ? "未命名配置 - 副本" : baseName.Trim();
            int suffix = 2;
            string candidate = name;

            while (configs.Any(config => string.Equals(config.Name, candidate, StringComparison.CurrentCultureIgnoreCase)))
            {
                candidate = string.Format("{0} ({1})", name, suffix);
                suffix++;
            }

            return candidate;
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            if (editingConfig == null)
            {
                return;
            }

            int index = configs.FindIndex(item => item.Id == editingConfig.Id);
            if (index < 0)
            {
                MessageBox.Show(
                    this,
                    "当前配置尚未保存到配置库，无需删除。",
                    "删除配置",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            CourseConfig target = configs[index];
            DialogResult result = MessageBox.Show(
                this,
                string.Format("确定要删除配置“{0}”吗？此操作不可撤销。", target.Name),
                "删除配置",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (result != DialogResult.Yes)
            {
                return;
            }

            configs.RemoveAt(index);
            try
            {
                configStore.Save(configs);
            }
            catch (Exception ex)
            {
                configs.Insert(index, target);
                logger.Error("删除配置失败", ex);
                MessageBox.Show(this, "删除配置失败：\r\n" + ex.Message, "删除失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            logger.Info("配置已删除：" + target.Name);
            isDirty = false;
            RefreshFilterOptions();

            if (configs.Count > 0)
            {
                CourseConfig next = configs[Math.Min(index, configs.Count - 1)];
                RefreshConfigList(next.Id);
                LoadConfigToEditor(next.Clone());
                SelectListItem(next.Id);
            }
            else
            {
                RefreshConfigList(null);
                StartNewEditor();
            }

            UpdateUiState();
        }

        #endregion

        #region 区域与坐标拾取

        private async void BtnPickEndRegion_Click(object sender, EventArgs e)
        {
            Rectangle? region = await PickRegionAsync();
            if (region.HasValue)
            {
                if (endTextRegions.Count >= MaxEndTextRegionCount)
                {
                    MessageBox.Show(
                        this,
                        string.Format("结束语区域最多只能配置 {0} 个。", MaxEndTextRegionCount),
                        "提示",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                // 允许多个结束语区域：每次选择都追加到列表，重复的区域只保留一个。
                if (endTextRegions.Contains(region.Value))
                {
                    logger.Warn("结束语区域已在列表中，已忽略重复选择。");
                    return;
                }

                endTextRegions.Add(region.Value);
                UpdateCoordinateDisplays();
                SetDirty(true);
            }
        }

        private void BtnRemoveEndRegion_Click(object sender, EventArgs e)
        {
            int index = listBoxEndRegions.SelectedIndex;
            if (index < 0 || index >= endTextRegions.Count)
            {
                MessageBox.Show(this, "请先在列表中选择要删除的结束语区域。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            endTextRegions.RemoveAt(index);
            UpdateCoordinateDisplays();
            SetDirty(true);
        }

        private async void BtnPickQuestionRegion_Click(object sender, EventArgs e)
        {
            Rectangle? region = await PickRegionAsync();
            if (region.HasValue)
            {
                questionRegion = region;
                UpdateCoordinateDisplays();
                SetDirty(true);
            }
        }

        private async void BtnPickOptionRegion_Click(object sender, EventArgs e)
        {
            Rectangle? region = await PickRegionAsync();
            if (region.HasValue)
            {
                optionRegion = region;
                UpdateCoordinateDisplays();
                SetDirty(true);
            }
        }

        private void BtnClearEndRegion_Click(object sender, EventArgs e)
        {
            if (endTextRegions.Count > 0)
            {
                endTextRegions.Clear();
                UpdateCoordinateDisplays();
                SetDirty(true);
            }
        }

        private void BtnClearQuestionRegion_Click(object sender, EventArgs e)
        {
            if (questionRegion.HasValue)
            {
                questionRegion = null;
                UpdateCoordinateDisplays();
                SetDirty(true);
            }
        }

        private void BtnClearOptionRegion_Click(object sender, EventArgs e)
        {
            if (optionRegion.HasValue)
            {
                optionRegion = null;
                UpdateCoordinateDisplays();
                SetDirty(true);
            }
        }

        private async void BtnPickBlankPoint_Click(object sender, EventArgs e)
        {
            Point? point = await PickPointAsync();
            if (point.HasValue)
            {
                blankPoint = point;
                UpdateCoordinateDisplays();
                SetDirty(true);
            }
        }

        private async void BtnPickCloseQuestionPoint_Click(object sender, EventArgs e)
        {
            Point? point = await PickPointAsync();
            if (point.HasValue)
            {
                closeQuestionPoint = point;
                UpdateCoordinateDisplays();
                SetDirty(true);
            }
        }

        private async void BtnPickCloseTipsPoint_Click(object sender, EventArgs e)
        {
            Point? point = await PickPointAsync();
            if (point.HasValue)
            {
                closeTipsPoint = point;
                UpdateCoordinateDisplays();
                SetDirty(true);
            }
        }

        private async void BtnPickNextVideoPoint_Click(object sender, EventArgs e)
        {
            Point? point = await PickPointAsync();
            if (point.HasValue)
            {
                nextVideoPoint = point;
                UpdateCoordinateDisplays();
                SetDirty(true);
            }
        }

        private async void BtnPickCloseVideoPoint_Click(object sender, EventArgs e)
        {
            Point? point = await PickPointAsync();
            if (point.HasValue)
            {
                closeVideoPoint = point;
                UpdateCoordinateDisplays();
                SetDirty(true);
            }
        }

        private void BtnClearBlankPoint_Click(object sender, EventArgs e)
        {
            if (blankPoint.HasValue)
            {
                blankPoint = null;
                UpdateCoordinateDisplays();
                SetDirty(true);
            }
        }

        private void BtnClearCloseQuestionPoint_Click(object sender, EventArgs e)
        {
            if (closeQuestionPoint.HasValue)
            {
                closeQuestionPoint = null;
                UpdateCoordinateDisplays();
                SetDirty(true);
            }
        }

        private void BtnClearCloseTipsPoint_Click(object sender, EventArgs e)
        {
            if (closeTipsPoint.HasValue)
            {
                closeTipsPoint = null;
                UpdateCoordinateDisplays();
                SetDirty(true);
            }
        }

        private void BtnClearNextVideoPoint_Click(object sender, EventArgs e)
        {
            if (nextVideoPoint.HasValue)
            {
                nextVideoPoint = null;
                UpdateCoordinateDisplays();
                SetDirty(true);
            }
        }

        private void BtnClearCloseVideoPoint_Click(object sender, EventArgs e)
        {
            if (closeVideoPoint.HasValue)
            {
                closeVideoPoint = null;
                UpdateCoordinateDisplays();
                SetDirty(true);
            }
        }

        private async Task<Rectangle?> PickRegionAsync()
        {
            if (isPicking)
            {
                return null;
            }

            isPicking = true;
            try
            {
                WindowState = FormWindowState.Minimized;
                await Task.Delay(300);

                using (RegionSelectorForm form = new RegionSelectorForm())
                {
                    DialogResult result = form.ShowDialog();
                    if (result == DialogResult.OK
                        && form.SelectedRegion.Width > 0
                        && form.SelectedRegion.Height > 0)
                    {
                        logger.Info(string.Format(
                            "已选择屏幕区域：({0}, {1}) - ({2}, {3})，大小 {4} × {5}",
                            form.SelectedRegion.Left,
                            form.SelectedRegion.Top,
                            form.SelectedRegion.Right,
                            form.SelectedRegion.Bottom,
                            form.SelectedRegion.Width,
                            form.SelectedRegion.Height));
                        return form.SelectedRegion;
                    }
                }
            }
            catch (Exception ex)
            {
                RestoreMainWindow();
                logger.Error("选择屏幕区域失败", ex);
                MessageBox.Show(this, "选择屏幕区域失败：\r\n" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                isPicking = false;
                RestoreMainWindow();
            }

            return null;
        }

        private async Task<Point?> PickPointAsync()
        {
            if (isPicking)
            {
                return null;
            }

            isPicking = true;
            try
            {
                WindowState = FormWindowState.Minimized;
                await Task.Delay(300);

                using (PointPickerForm form = new PointPickerForm())
                {
                    DialogResult result = form.ShowDialog();
                    if (result == DialogResult.OK)
                    {
                        logger.Info(string.Format("已获取鼠标坐标：({0}, {1})", form.SelectedPoint.X, form.SelectedPoint.Y));
                        return form.SelectedPoint;
                    }
                }
            }
            catch (Exception ex)
            {
                RestoreMainWindow();
                logger.Error("获取鼠标坐标失败", ex);
                MessageBox.Show(this, "获取鼠标坐标失败：\r\n" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                isPicking = false;
                RestoreMainWindow();
            }

            return null;
        }

        private void RestoreMainWindow()
        {
            if (IsDisposed || Disposing)
            {
                return;
            }

            if (WindowState == FormWindowState.Minimized)
            {
                WindowState = FormWindowState.Normal;
            }

            Show();
            Activate();
            BringToFront();
        }

        private void UpdateCoordinateDisplays()
        {
            listBoxEndRegions.BeginUpdate();
            try
            {
                int previousIndex = listBoxEndRegions.SelectedIndex;
                listBoxEndRegions.Items.Clear();
                for (int i = 0; i < endTextRegions.Count; i++)
                {
                    listBoxEndRegions.Items.Add(string.Format(
                        "{0}. {1}",
                        i + 1,
                        FormatRegion(endTextRegions[i])));
                }

                if (previousIndex >= 0 && previousIndex < listBoxEndRegions.Items.Count)
                {
                    listBoxEndRegions.SelectedIndex = previousIndex;
                }
            }
            finally
            {
                listBoxEndRegions.EndUpdate();
            }

            textBoxQuestionRegion.Text = FormatRegion(questionRegion);
            textBoxOptionRegion.Text = FormatRegion(optionRegion);

            textBoxBlankPoint.Text = FormatPoint(blankPoint);
            textBoxCloseQuestionPoint.Text = FormatPoint(closeQuestionPoint);
            textBoxCloseTipsPoint.Text = FormatPoint(closeTipsPoint);
            textBoxNextVideoPoint.Text = FormatPoint(nextVideoPoint);
            textBoxCloseVideoPoint.Text = FormatPoint(closeVideoPoint);
        }

        private static string FormatRegion(Rectangle? region)
        {
            if (!region.HasValue || region.Value.Width <= 0 || region.Value.Height <= 0)
            {
                return "未设置";
            }

            Rectangle value = region.Value;
            return string.Format(
                "{0}, {1}  →  {2}, {3}    ({4} × {5})",
                value.Left,
                value.Top,
                value.Right,
                value.Bottom,
                value.Width,
                value.Height);
        }

        private static string FormatPoint(Point? point)
        {
            return point.HasValue ? string.Format("{0}, {1}", point.Value.X, point.Value.Y) : "未设置";
        }

        private static Rectangle? ToNullableRegion(Rectangle rectangle)
        {
            return rectangle.Width > 0 && rectangle.Height > 0 ? rectangle : (Rectangle?)null;
        }

        /// <summary>
        /// 过滤无效或重复的结束语区域，保证界面列表与识别逻辑一致。
        /// </summary>
        private static List<Rectangle> FilterEndTextRegions(IEnumerable<Rectangle> regions)
        {
            List<Rectangle> result = new List<Rectangle>();
            if (regions == null)
            {
                return result;
            }

            foreach (Rectangle region in regions)
            {
                if (region.Width > 0 && region.Height > 0 && !result.Contains(region))
                {
                    result.Add(region);
                }
            }

            return result;
        }

        private static Point? ToNullablePoint(Point point)
        {
            return point.IsEmpty ? (Point?)null : point;
        }

        #endregion

        #region 运行控制

        private void BtnToggleRun_Click(object sender, EventArgs e)
        {
            if (isRunning)
            {
                StopRunning();
            }
            else
            {
                StartRunning();
            }
        }

        private void StartRunning()
        {
            string error;
            CourseConfig config = TryReadEditor(out error);

            if (!string.IsNullOrEmpty(error))
            {
                MessageBox.Show(this, error, "配置无效", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            List<string> missing = CollectValidationErrors(config);
            if (missing.Count > 0)
            {
                StringBuilder message = new StringBuilder();
                message.AppendLine("开始前请先完成以下配置：");
                foreach (string item in missing)
                {
                    message.AppendLine("- " + item);
                }

                MessageBox.Show(this, message.ToString(), "配置不完整", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!SaveCurrentConfig())
            {
                return;
            }

            try
            {
                bool accepted = automateClass.SetData(
                    config.OcrEngine == OcrEngineType.UmiOcr ? config.UmiOcrPath : null,
                    config.EndTextRegions.ToArray(),
                    config.QuestionRegion,
                    config.OptionRegion,
                    config.NextVideoPoint,
                    config.CloseQuestionPoint,
                    config.QuestionBlankPoint,
                    config.CloseTipsPoint,
                    config.CloseVideoPoint,
                    (int)config.CourseType,
                    config.VideoCount);

                if (!accepted)
                {
                    MessageBox.Show(this, "监视器正在运行，无法重新应用配置。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                lastInputErrorShown = DateTime.MinValue;
                WindowState = FormWindowState.Minimized;
                automateClass.Run();
                isRunning = true;
                UpdateRunningUi();
                logger.Info("启动监视器");
            }
            catch (Exception ex)
            {
                isRunning = false;
                UpdateRunningUi();
                RestoreMainWindow();
                logger.Error("启动监视器失败", ex);
                MessageBox.Show(this, "启动监视器失败：\r\n" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void StopRunning()
        {
            try
            {
                automateClass.Stop();
            }
            catch (Exception ex)
            {
                logger.Error("停止监视器失败", ex);
            }

            isRunning = false;
            UpdateRunningUi();
            logger.Info("关闭监视器");
        }

        private void UpdateRunningUi()
        {
            btnToggleRun.Text = isRunning ? "停止运行" : "开始";
            btnToggleRun.BackColor = isRunning
                ? Color.FromArgb(220, 38, 38)
                : Color.FromArgb(22, 163, 74);
            btnToggleRun.FlatAppearance.MouseOverBackColor = isRunning
                ? Color.FromArgb(185, 28, 28)
                : Color.FromArgb(21, 128, 61);

            labelRunState.Text = isRunning ? "监视器运行中" : "监视器已停止";
            labelRunState.ForeColor = isRunning
                ? Color.FromArgb(74, 222, 128)
                : Color.FromArgb(248, 113, 113);

            UpdateStatusText();
        }

        private void UpdateUiState()
        {
            UpdateRunningUi();
            UpdateUmiButtonState();
        }

        private static List<string> CollectValidationErrors(CourseConfig config)
        {
            List<string> errors = new List<string>();

            if (config.EndTextRegions == null || config.EndTextRegions.Count == 0)
            {
                errors.Add("结束语识别区域（至少添加一个区域）");
            }
            else if (config.EndTextRegions.Exists(region => !IsValidRegion(region)))
            {
                errors.Add("结束语识别区域（存在无效区域，请删除后重新选择）");
            }

            if (!IsValidRegion(config.QuestionRegion))
            {
                errors.Add("答题窗口区域（选择区域）");
            }

            if (!IsValidRegion(config.OptionRegion))
            {
                errors.Add("选项区域（选择区域）");
            }

            if (config.QuestionBlankPoint.IsEmpty)
            {
                errors.Add("答题窗口空白区域坐标（获取坐标）");
            }

            if (config.CloseQuestionPoint.IsEmpty)
            {
                errors.Add("关闭答题窗口按钮坐标（获取坐标）");
            }

            if (config.CloseTipsPoint.IsEmpty)
            {
                errors.Add("关闭提示窗口按钮坐标（获取坐标）");
            }

            if (config.NextVideoPoint.IsEmpty)
            {
                errors.Add("下一个视频按钮坐标（获取坐标）");
            }

            if (config.CloseVideoPoint.IsEmpty)
            {
                errors.Add("关闭视频按钮坐标（获取坐标）");
            }

            if (config.OcrEngine == OcrEngineType.UmiOcr)
            {
                if (string.IsNullOrWhiteSpace(config.UmiOcrPath))
                {
                    errors.Add("Umi-OCR 程序路径（点击“浏览...”选择）");
                }
                else if (!File.Exists(config.UmiOcrPath))
                {
                    errors.Add("Umi-OCR 程序文件不存在：" + config.UmiOcrPath);
                }
            }

            if (!Enum.IsDefined(typeof(CourseType), config.CourseType))
            {
                errors.Add("课程类型");
            }

            return errors;
        }

        private static bool IsValidRegion(Rectangle region)
        {
            return region.Width > 0 && region.Height > 0;
        }

        #endregion

        #region 状态、日志与窗口事件

        private void SetDirty(bool dirty)
        {
            isDirty = dirty;
            UpdateStatusText();
        }

        private void UpdateStatusText()
        {
            string name = textBoxName != null ? textBoxName.Text.Trim() : string.Empty;
            if (name.Length == 0)
            {
                name = "未命名";
            }

            toolStripStatusLabelConfig.Text = string.Format(
                "当前配置：{0}{1}",
                name,
                isDirty ? "（未保存）" : string.Empty);
            toolStripStatusLabelState.Text = isRunning ? "监视器运行中" : "就绪";
        }

        private void TextBoxLogText_TextChanged(object sender, EventArgs e)
        {
            if (!checkBoxAutoScroll.Checked)
            {
                return;
            }

            ScrollLogToEnd();
        }

        private void TextBoxLogText_Enter(object sender, EventArgs e)
        {
            if (checkBoxAutoScroll.Checked)
            {
                if (IsHandleCreated)
                {
                    BeginInvoke(new Action(ScrollLogToEnd));
                }
            }
            else
            {
                textBoxLogText.SelectionLength = 0;
            }
        }

        private void ScrollLogToEnd()
        {
            textBoxLogText.SelectionStart = textBoxLogText.TextLength;
            textBoxLogText.SelectionLength = 0;
            textBoxLogText.ScrollToCaret();
        }

        private void TextBoxHelp_Enter(object sender, EventArgs e)
        {
            if (!IsHandleCreated)
            {
                return;
            }

            // 只读 TextBox 获得焦点时会自动全选，这里取消选中，避免整页文字显示为蓝色。
            BeginInvoke(new Action(() =>
            {
                textBoxHelp.SelectionStart = 0;
                textBoxHelp.SelectionLength = 0;
            }));
        }

        private void BtnClearLog_Click(object sender, EventArgs e)
        {
            textBoxLogText.Clear();
        }

        private void AutomateClass_InputError(string message)
        {
            if (IsDisposed || Disposing)
            {
                return;
            }

            if (InvokeRequired)
            {
                try
                {
                    BeginInvoke(new Action<string>(AutomateClass_InputError), message);
                }
                catch (InvalidOperationException)
                {
                    // 窗口正在关闭，忽略即可。
                }

                return;
            }

            if (DateTime.Now - lastInputErrorShown < TimeSpan.FromSeconds(30))
            {
                return;
            }

            lastInputErrorShown = DateTime.Now;

            MessageBox.Show(
                message + "\r\n\r\n请确认：\r\n" +
                "1. 浏览器窗口处于前台，课程页面已获得焦点；\r\n" +
                "2. 程序和浏览器均以相同权限运行（建议都使用非管理员权限）；\r\n" +
                "3. 没有被其他全屏窗口或高权限窗口遮挡。",
                "按键发送失败",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        private void FormMain_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (isRunning)
            {
                DialogResult result = MessageBox.Show(
                    this,
                    "监视器正在运行，退出程序将停止监视。是否继续退出？",
                    "退出程序",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (result != DialogResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }

                try
                {
                    automateClass.Stop();
                }
                catch (Exception ex)
                {
                    logger.Error("退出时停止监视器失败", ex);
                }

                isRunning = false;
            }

            if (isDirty)
            {
                DialogResult result = MessageBox.Show(
                    this,
                    "当前配置尚未保存，是否保存后退出？",
                    "未保存的配置",
                    MessageBoxButtons.YesNoCancel,
                    MessageBoxIcon.Question);

                if (result == DialogResult.Cancel)
                {
                    e.Cancel = true;
                    return;
                }

                if (result == DialogResult.Yes && !SaveCurrentConfig())
                {
                    e.Cancel = true;
                    return;
                }
            }

            automateClass.InputError -= AutomateClass_InputError;
            logger.Info("程序退出");
            logger.Flush();
        }

        private static int ClampVideoCount(int value)
        {
            return Math.Max(0, Math.Min(value, 999999));
        }

        private string BuildHelpText()
        {
            StringBuilder text = new StringBuilder();
            text.AppendLine("全自动网课 · 使用说明");
            text.AppendLine("================================");
            text.AppendLine();
            text.AppendLine("一、基本流程");
            text.AppendLine("1. 在左侧“配置库”中新建或选择一条配置。");
            text.AppendLine("2. 在“基本配置”页填写配置名称、屏幕分辨率、课程类型与剩余视频数。");
            text.AppendLine("   在“坐标设置”页选择三个屏幕区域和五个鼠标坐标。");
            text.AppendLine("3. 选择 OCR 识别方式：");
            text.AppendLine("   - Windows OCR：使用系统内置 OCR，需要在 Windows 设置中安装对应的语言与“光学字符识别”功能。");
            text.AppendLine("   - Umi-OCR：点击“浏览...”选择 Umi-OCR 程序文件（.exe），路径显示在只读文本框中。");
            text.AppendLine("4. 依次选择三个屏幕区域和五个鼠标坐标。");
            text.AppendLine("5. 点击“保存”把当前配置写入配置库；点击“复制”把当前配置另存为一条副本。");
            text.AppendLine("   复制前会先保存未保存的修改，副本名称自动增加“ - 副本”，重名时追加序号。");
            text.AppendLine("6. 点击右上角“开始”启动监视器；启动前请先打开课程页面（Edge/Chrome 等）。");
            text.AppendLine("   程序会自动把浏览器窗口切到前台，并向网页发送 Ctrl+A / Ctrl+C。");
            text.AppendLine("7. 若提示“按键发送失败”，请确认浏览器与程序权限级别一致，并手动点击一次课程页面。");
            text.AppendLine();
            text.AppendLine("二、选择屏幕区域");
            text.AppendLine("- 点击某一行的“选择区域”，主窗口会最小化并进入全屏截图选择模式。");
            text.AppendLine("- 结束语区域支持配置多个：每次点击“添加区域”都会追加一条，选中后可以“删除选中”或“清空”。");
            text.AppendLine("  程序会逐个识别所有结束语区域，识别结果共用同一套结束语规则，任一区域命中即视为视频结束。");
            text.AppendLine("- 鼠标指针为绿色十字，十字参考线一直延伸到屏幕边缘。");
            text.AppendLine("- 按下左键前全屏只有半透明深色遮罩，不会出现任何默认选区或亮色矩形。");
            text.AppendLine("- 按住鼠标左键拖拽绘制矩形，选区内部恢复正常亮度，选区之外显示半透明深色遮罩。");
            text.AppendLine("- 松开鼠标后记录选区屏幕坐标，主窗口自动恢复并回填坐标。");
            text.AppendLine("- 按 Esc 或单击鼠标右键取消选择；误拖出过小的选区时可以重新拖拽。");
            text.AppendLine();
            text.AppendLine("三、获取鼠标坐标");
            text.AppendLine("- 点击“获取坐标”后主窗口最小化，屏幕顶部显示 3 秒倒计时。");
            text.AppendLine("- 把鼠标移到目标位置，倒计时结束后自动记录当前屏幕坐标。");
            text.AppendLine("- 按空格可以立即记录；按 Esc 或点击“取消”放弃。");
            text.AppendLine();
            text.AppendLine("四、配置筛选");
            text.AppendLine("- “屏幕分辨率”和“课程类型”两个下拉框可以同时筛选配置库。");
            text.AppendLine("- 点击“重置筛选”恢复显示全部配置。");
            text.AppendLine();
            text.AppendLine("五、配置文件（二进制）");
            text.AppendLine("- 位置：程序目录下的“配置.dat”。");
            text.AppendLine("- 格式：自定义二进制流，不使用 BinaryFormatter。");
            text.AppendLine("  文件头为 8 字节魔数 QZDWCFG1、版本号、数据长度，数据区后附校验和。");
            text.AppendLine("- 一个文件可以保存多条配置，支持新增、修改、删除和筛选。");
            text.AppendLine("- 保存时先写临时文件，再原子替换为正式文件，并保留上一版本“配置.dat.bak”。");
            text.AppendLine("- 如果文件损坏，程序会自动备份为“配置.corrupt-时间.bak”，然后使用空配置库。");
            text.AppendLine("- 首次运行时若存在旧版“配置.txt”，会自动导入一条配置。");
            text.AppendLine();
            text.AppendLine("六、其他");
            text.AppendLine("- 程序已启用 DPI 感知，窗口使用 Dpi 自动缩放，高 DPI 下文字与控件不会缩小。");
            text.AppendLine("- 运行日志显示在“运行日志”页，同时追加写入程序目录的“全自动网课.log”。");
            text.AppendLine("- 关闭程序时如有未保存的配置，会提示保存。");
            text.AppendLine();
            text.AppendLine("课程类型对应关系：");
            text.AppendLine("- 大学生心理健康");
            text.AppendLine("- 职业生涯规划");
            text.AppendLine("- 太极之从零开始");

            return text.ToString();
        }

        #endregion
    }
}
