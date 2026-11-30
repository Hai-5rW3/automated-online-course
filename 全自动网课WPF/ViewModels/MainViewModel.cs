using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using 全自动网课WPF.Models;
using 全自动网课WPF.Services;

namespace 全自动网课WPF.ViewModels
{
    /// <summary>
    /// 主窗口视图模型。
    /// 负责配置的加载、编辑、保存、校验、迁移以及核心监视器的启停。
    /// 构造函数只准备数据，不访问文件系统；运行时加载由 <see cref="Initialize"/> 在窗口显示后执行。
    /// </summary>
    public sealed class MainViewModel : ObservableObject
    {
        private const int MaxLogCharacters = 200000;

        private readonly bool isDesignMode;
        private readonly HashSet<INotifyPropertyChanged> trackedObjects = new HashSet<INotifyPropertyChanged>();
        private readonly List<KeyValuePair<INotifyCollectionChanged, NotifyCollectionChangedEventHandler>> trackedCollections =
            new List<KeyValuePair<INotifyCollectionChanged, NotifyCollectionChangedEventHandler>>();
        private readonly ObservableCollection<ValidationIssue> validationIssues = new ObservableCollection<ValidationIssue>();
        private readonly ObservableCollection<string> startupWarnings = new ObservableCollection<string>();

        private ConfigFileService fileService;
        private ConfigDocument document;
        private ConfigSet selectedSet;
        private ConfigClass selectedClass;
        private object selectedNode;
        private int selectedSection;
        private bool isDirty;
        private bool isRunning;
        private bool suppressDirty;
        private bool suppressNodeSelection;
        private bool isInitialized;
        private bool startupNoticeShown;
        private bool startupHasWarning;
        private bool isPicking;
        private bool handlingOcrType;
        private DateTime lastInputErrorShown = DateTime.MinValue;
        private string statusText = "就绪";
        private string configPath = string.Empty;
        private string lastSavedText = "尚未保存";
        private string resolutionInput = string.Empty;
        private string resolutionInputError = string.Empty;
        private string logText = string.Empty;
        private bool autoScrollLog = true;
        private string umiPathStatusText = "尚未检查 Umi-OCR 程序位置。";
        private bool isUmiPathValid;
        private bool isUmiPathMissing;
        private ValidationResult runValidation = new ValidationResult();
        private 全自动网课核心.AutomateClass automateClass;
        private 全自动网课核心.Logger logger;

        /// <summary>
        /// 设计器使用的无参构造函数。
        /// 设计时只创建内存中的示例数据，不读取文件、不访问网络。
        /// </summary>
        public MainViewModel()
            : this(IsInDesigner())
        {
        }

        private MainViewModel(bool designMode)
        {
            isDesignMode = designMode;
            InitializeCommands();

            if (isDesignMode)
            {
                BuildDesignData();
            }
            else
            {
                document = ConfigFileService.CreateDefaultDocument();
                configPath = string.Empty;
                AttachDocument();
                SelectFirstItem();
                RefreshValidation();
                RefreshUmiPathStatus();
            }
        }

        /// <summary>
        /// 创建运行时视图模型。配置文件在窗口显示后通过 <see cref="Initialize"/> 读取。
        /// </summary>
        public static MainViewModel CreateRuntime(string configPath = null)
        {
            MainViewModel viewModel = new MainViewModel(false);
            viewModel.fileService = new ConfigFileService(configPath);
            viewModel.configPath = viewModel.fileService.ConfigPath;
            viewModel.document = ConfigFileService.CreateDefaultDocument();
            viewModel.AttachDocument();
            viewModel.SelectFirstItem();
            viewModel.RefreshValidation();
            viewModel.RefreshUmiPathStatus();
            return viewModel;
        }

        /// <summary>
        /// 是否处于 Visual Studio 设计器。
        /// </summary>
        public bool IsDesignMode
        {
            get { return isDesignMode; }
        }

        /// <summary>
        /// 读取运行时配置文件。应在窗口显示后调用，以便错误提示有窗口所有者。
        /// </summary>
        public void Initialize()
        {
            if (isDesignMode || isInitialized)
            {
                return;
            }

            isInitialized = true;
            LoadCurrentFile();
        }

        /// <summary>
        /// 窗口加载完成后的提示。
        /// </summary>
        public void OnViewLoaded()
        {
            if (isDesignMode || startupNoticeShown || startupWarnings.Count == 0)
            {
                return;
            }

            startupNoticeShown = true;
            StringBuilder message = new StringBuilder();
            bool hasWarning = startupHasWarning;
            foreach (string warning in startupWarnings)
            {
                message.AppendLine("· " + warning);
                if (warning.Contains("失败") || warning.Contains("无法") || warning.Contains("警告")
                    || warning.Contains("异常") || warning.Contains("不存在") || warning.Contains("未找到"))
                {
                    hasWarning = true;
                }
            }

            if (hasWarning)
            {
                WpfDialogService.ShowWarning(GetOwnerWindow(), "提示", message.ToString().TrimEnd());
            }
            else
            {
                WpfDialogService.ShowInfo(GetOwnerWindow(), "提示", message.ToString().TrimEnd());
            }
        }

        /// <summary>
        /// 全部配置。
        /// </summary>
        public ConfigDocument Document
        {
            get { return document; }
            private set
            {
                if (SetField(ref document, value))
                {
                    OnPropertyChanged("Ocr");
                    OnPropertyChanged("Sets");
                    OnPropertyChanged("SelectedNode");
                }
            }
        }

        /// <summary>
        /// 全局 OCR 配置（data.ocr）。
        /// </summary>
        public OcrSettings Ocr
        {
            get { return document == null || document.Data == null ? null : document.Data.Ocr; }
        }

        /// <summary>
        /// 全部配置集（data.configs）。
        /// </summary>
        public ObservableCollection<ConfigSet> Sets
        {
            get
            {
                return document == null || document.Data == null || document.Data.Configs == null
                    ? null
                    : document.Data.Configs;
            }
        }

        /// <summary>
        /// 当前配置集的课程配置。
        /// </summary>
        public ObservableCollection<ConfigClass> Classes
        {
            get { return selectedSet == null ? null : selectedSet.Classes; }
        }

        /// <summary>
        /// 当前选中的配置集。
        /// </summary>
        public ConfigSet SelectedSet
        {
            get { return selectedSet; }
            set { SetSelectedSet(value, true); }
        }

        /// <summary>
        /// 当前选中的课程配置。
        /// </summary>
        public ConfigClass SelectedClass
        {
            get { return selectedClass; }
            set { SetSelectedClass(value, true); }
        }

        /// <summary>
        /// 分辨率输入框的文本。支持预设值和自定义“宽×高”格式。
        /// </summary>
        public string ResolutionInput
        {
            get { return resolutionInput; }
            set
            {
                string text = value ?? string.Empty;
                if (!SetField(ref resolutionInput, text))
                {
                    return;
                }

                int width;
                int height;
                if (TryParseResolution(text, out width, out height))
                {
                    SetResolutionInputError(string.Empty);
                    if (selectedSet != null)
                    {
                        ConfigResolution resolution = selectedSet.Resolution;
                        if (resolution == null)
                        {
                            resolution = new ConfigResolution();
                            selectedSet.Resolution = resolution;
                        }

                        resolution.Width = width;
                        resolution.Height = height;
                    }
                }
                else
                {
                    SetResolutionInputError("请输入正确的分辨率，例如 1920 × 1080。");
                    IsDirty = true;
                }
            }
        }

        /// <summary>
        /// 分辨率输入是否有格式错误。
        /// </summary>
        public bool HasResolutionInputError
        {
            get { return !string.IsNullOrEmpty(resolutionInputError); }
        }

        /// <summary>
        /// 分辨率输入错误提示。
        /// </summary>
        public string ResolutionInputError
        {
            get { return resolutionInputError; }
        }

        /// <summary>
        /// 当前在左侧树中选中的对象，可能是配置集或课程配置。
        /// </summary>
        public object SelectedNode
        {
            get { return selectedNode; }
            private set
            {
                if (SetField(ref selectedNode, value))
                {
                    OnPropertyChanged("HasSelectedNode");
                    OnPropertyChanged("CanCopySelected");
                    OnPropertyChanged("CanDeleteSelected");
                    OnPropertyChanged("SelectionDescription");
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        /// <summary>
        /// 左侧是否选中了节点。
        /// </summary>
        public bool HasSelectedNode
        {
            get { return selectedNode != null; }
        }

        /// <summary>
        /// 是否可以复制选中项。
        /// </summary>
        public bool CanCopySelected
        {
            get { return !isDesignMode && selectedNode != null; }
        }

        /// <summary>
        /// 是否可以删除选中项。
        /// </summary>
        public bool CanDeleteSelected
        {
            get { return !isDesignMode && selectedNode != null; }
        }

        /// <summary>
        /// 当前选中项的描述，用于状态提示。
        /// </summary>
        public string SelectionDescription
        {
            get
            {
                ConfigClass item = selectedNode as ConfigClass;
                if (item != null)
                {
                    return "课程配置：" + item.DisplayName;
                }

                ConfigSet set = selectedNode as ConfigSet;
                if (set != null)
                {
                    return "配置集：" + set.DisplayName;
                }

                return "尚未选择配置";
            }
        }

        /// <summary>
        /// 当前配置编辑区：0 = 全局配置，1 = 配置集，2 = 课程配置。
        /// </summary>
        public int SelectedSection
        {
            get { return selectedSection; }
            set
            {
                int section = Math.Max(0, Math.Min(2, value));
                if (section == 1 && selectedSet == null)
                {
                    SetSelectedSet(GetFirstSet(), false);
                }

                if (section == 2 && selectedClass == null)
                {
                    if (selectedSet != null)
                    {
                        SetSelectedClass(selectedSet.Classes == null ? null : selectedSet.Classes.FirstOrDefault(), false);
                    }

                    if (selectedClass == null)
                    {
                        section = 0;
                    }
                }

                SetField(ref selectedSection, section);
            }
        }

        /// <summary>
        /// 是否选中了配置集。
        /// </summary>
        public bool HasSelectedSet
        {
            get { return selectedSet != null; }
        }

        /// <summary>
        /// 是否选中了课程配置。
        /// </summary>
        public bool HasSelectedClass
        {
            get { return selectedClass != null; }
        }

        /// <summary>
        /// 是否有未保存的修改。
        /// </summary>
        public bool IsDirty
        {
            get { return isDirty; }
            private set
            {
                if (SetField(ref isDirty, value))
                {
                    OnPropertyChanged("SaveStateText");
                    OnPropertyChanged("WindowStateText");
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        /// <summary>
        /// 保存状态文本。
        /// </summary>
        public string SaveStateText
        {
            get { return isDirty ? "有未保存修改" : "配置已保存"; }
        }

        /// <summary>
        /// 窗口标题附加状态。
        /// </summary>
        public string WindowStateText
        {
            get { return isDirty ? " · 未保存" : string.Empty; }
        }

        /// <summary>
        /// 操作状态文本。
        /// </summary>
        public string StatusText
        {
            get { return statusText; }
            private set { SetField(ref statusText, value); }
        }

        /// <summary>
        /// 实际配置文件路径。
        /// </summary>
        public string ConfigPath
        {
            get { return configPath; }
            private set { SetField(ref configPath, value); }
        }

        /// <summary>
        /// 最后保存状态。
        /// </summary>
        public string LastSavedText
        {
            get { return lastSavedText; }
            private set { SetField(ref lastSavedText, value); }
        }

        /// <summary>
        /// Umi-OCR 路径状态说明。
        /// </summary>
        public string UmiPathStatusText
        {
            get { return umiPathStatusText; }
            private set { SetField(ref umiPathStatusText, value); }
        }

        /// <summary>
        /// Umi-OCR 路径是否有效。
        /// </summary>
        public bool IsUmiPathValid
        {
            get { return isUmiPathValid; }
            private set { SetField(ref isUmiPathValid, value); }
        }

        /// <summary>
        /// Umi-OCR 路径是否存在问题。
        /// </summary>
        public bool IsUmiPathMissing
        {
            get { return isUmiPathMissing; }
            private set { SetField(ref isUmiPathMissing, value); }
        }

        /// <summary>
        /// 是否正在运行监视器。
        /// </summary>
        public bool IsRunning
        {
            get { return isRunning; }
            private set
            {
                if (SetField(ref isRunning, value))
                {
                    OnPropertyChanged("CanRun");
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        /// <summary>
        /// 日志文本。
        /// </summary>
        public string LogText
        {
            get { return logText; }
            private set { SetField(ref logText, value); }
        }

        /// <summary>
        /// 日志是否自动滚动到底部。
        /// </summary>
        public bool AutoScrollLog
        {
            get { return autoScrollLog; }
            set { SetField(ref autoScrollLog, value); }
        }

        /// <summary>
        /// 全部校验问题（按运行时标准）。
        /// </summary>
        public ObservableCollection<ValidationIssue> ValidationIssues
        {
            get { return validationIssues; }
        }

        /// <summary>
        /// 配置载入提示。
        /// </summary>
        public ObservableCollection<string> StartupWarnings
        {
            get { return startupWarnings; }
        }

        /// <summary>
        /// 校验摘要。
        /// </summary>
        public string ValidationSummary
        {
            get { return runValidation.Summary; }
        }

        /// <summary>
        /// 是否存在阻止运行的错误。
        /// </summary>
        public bool HasValidationErrors
        {
            get { return runValidation.HasErrors; }
        }

        /// <summary>
        /// 是否存在提示。
        /// </summary>
        public bool HasValidationWarnings
        {
            get { return runValidation.HasWarnings; }
        }

        /// <summary>
        /// 错误数量。
        /// </summary>
        public int ValidationErrorCount
        {
            get { return runValidation.ErrorCount; }
        }

        /// <summary>
        /// 提示数量。
        /// </summary>
        public int ValidationWarningCount
        {
            get { return runValidation.WarningCount; }
        }

        /// <summary>
        /// 当前配置是否可以启动监视器。
        /// </summary>
        public bool CanRun
        {
            get { return !isDesignMode && !IsRunning && selectedClass != null && !runValidation.HasErrors; }
        }

        /// <summary>
        /// 配置是否已初始化。
        /// </summary>
        public bool IsInitialized
        {
            get { return isInitialized; }
        }

        #region 命令

        /// <summary>保存配置。</summary>
        public ICommand SaveCommand { get; private set; }

        /// <summary>复制左侧选中的配置集或课程配置。</summary>
        public ICommand CopySelectedCommand { get; private set; }

        /// <summary>删除左侧选中的配置集或课程配置。</summary>
        public ICommand DeleteSelectedCommand { get; private set; }

        /// <summary>合并多个配置集。</summary>
        public ICommand MergeSetsCommand { get; private set; }

        /// <summary>浏览 Umi-OCR 程序。</summary>
        public ICommand BrowseUmiCommand { get; private set; }

        /// <summary>填入默认 Umi-OCR 路径。</summary>
        public ICommand UseDefaultUmiPathCommand { get; private set; }

        /// <summary>新增配置集。</summary>
        public ICommand AddSetCommand { get; private set; }

        /// <summary>新增课程配置。</summary>
        public ICommand AddClassCommand { get; private set; }

        /// <summary>新增结束语条目。</summary>
        public ICommand AddVideoEndCommand { get; private set; }

        /// <summary>删除结束语条目。</summary>
        public ICommand RemoveVideoEndCommand { get; private set; }

        /// <summary>屏幕取点。参数为字段名。</summary>
        public ICommand PickPointCommand { get; private set; }

        /// <summary>矩形选区。参数为区域字段名。</summary>
        public ICommand PickRegionCommand { get; private set; }

        /// <summary>为一条结束语选择矩形区域。</summary>
        public ICommand PickEndRegionCommand { get; private set; }

        /// <summary>选择视频左下角时间区域。</summary>
        public ICommand PickVideoTimeRegionCommand { get; private set; }

        /// <summary>启动监视器。</summary>
        public ICommand StartCommand { get; private set; }

        /// <summary>停止监视器。</summary>
        public ICommand StopCommand { get; private set; }

        /// <summary>清空日志。</summary>
        public ICommand ClearLogCommand { get; private set; }

        /// <summary>打开使用说明。</summary>
        public ICommand HelpCommand { get; private set; }

        /// <summary>切换到全局配置页。</summary>
        public ICommand ShowGlobalCommand { get; private set; }

        /// <summary>切换到配置集页。</summary>
        public ICommand ShowSetCommand { get; private set; }

        /// <summary>切换到课程配置页。</summary>
        public ICommand ShowClassCommand { get; private set; }

        private void InitializeCommands()
        {
            SaveCommand = new RelayCommand(parameter => Save(), parameter => !isDesignMode);
            CopySelectedCommand = new RelayCommand(parameter => CopySelected(), parameter => CanCopySelected);
            DeleteSelectedCommand = new RelayCommand(parameter => DeleteSelected(), parameter => CanDeleteSelected);
            MergeSetsCommand = new RelayCommand(
                parameter => MergeSets(),
                parameter => !isDesignMode && Sets != null && Sets.Count >= 2);
            BrowseUmiCommand = new RelayCommand(parameter => BrowseUmi(), parameter => !isDesignMode);
            UseDefaultUmiPathCommand = new RelayCommand(parameter => UseDefaultUmiPath(), parameter => !isDesignMode);
            AddSetCommand = new RelayCommand(parameter => AddSet(), parameter => !isDesignMode);
            AddClassCommand = new RelayCommand(parameter => AddClass(), parameter => !isDesignMode && GetActiveSet() != null);
            AddVideoEndCommand = new RelayCommand(parameter => AddVideoEnd(), parameter => !isDesignMode && selectedClass != null);
            RemoveVideoEndCommand = new RelayCommand(
                parameter => RemoveVideoEnd(parameter as VideoEndEntry),
                parameter => !isDesignMode && selectedClass != null && parameter is VideoEndEntry);
            PickPointCommand = new RelayCommand(
                parameter => PickPoint(parameter as string),
                parameter => !isDesignMode && selectedSet != null && parameter is string);
            PickRegionCommand = new RelayCommand(
                parameter => PickRegion(parameter as string),
                parameter => !isDesignMode && selectedSet != null && parameter is string);
            PickEndRegionCommand = new RelayCommand(
                parameter => PickEndRegion(parameter as VideoEndEntry),
                parameter => !isDesignMode && selectedClass != null && parameter is VideoEndEntry);
            PickVideoTimeRegionCommand = new RelayCommand(
                parameter => PickVideoTimeRegion(),
                parameter => !isDesignMode && selectedClass != null);
            StartCommand = new RelayCommand(parameter => Start(), parameter => CanRun);
            StopCommand = new RelayCommand(parameter => Stop(), parameter => !isDesignMode && IsRunning);
            ClearLogCommand = new RelayCommand(parameter => ClearLog());
            HelpCommand = new RelayCommand(parameter => OpenHelp());
            ShowGlobalCommand = new RelayCommand(parameter => SelectedSection = 0);
            ShowSetCommand = new RelayCommand(parameter => SelectedSection = 1, parameter => selectedSet != null);
            ShowClassCommand = new RelayCommand(parameter => SelectedSection = 2, parameter => selectedClass != null);
        }

        #endregion

        #region 设计时数据

        private static bool IsInDesigner()
        {
            try
            {
                return DesignerProperties.GetIsInDesignMode(new DependencyObject());
            }
            catch (Exception)
            {
                return true;
            }
        }

        private void BuildDesignData()
        {
            document = ConfigDocumentFactory.CreateDesignDocument();
            configPath = @"D:\项目\新全自动网课\config.json";
            statusText = "设计时预览 · 示例配置，不会读写文件";
            lastSavedText = "设计时预览";
            AttachDocument();
            SelectFirstItem();
            selectedSection = 0;
            isDirty = false;
            RefreshValidation();
            RefreshUmiPathStatus();
        }

        #endregion

        #region 配置载入与保存

        private void LoadCurrentFile()
        {
            if (fileService == null)
            {
                return;
            }

            try
            {
                ConfigLoadResult result = fileService.Load();
                suppressDirty = true;
                try
                {
                    Document = result.Document;
                    ConfigPath = result.Path;
                    AttachDocument();
                    SelectFirstItem();
                }
                finally
                {
                    suppressDirty = false;
                }

                IsDirty = false;
                LastSavedText = result.Existed ? "已载入 " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") : "尚未保存";
                StatusText = result.Existed
                    ? "配置已载入"
                    : "没有找到已有配置，已创建默认配置";

                startupWarnings.Clear();
                startupHasWarning = false;
                foreach (string warning in result.Warnings)
                {
                    startupWarnings.Add(warning);
                    AppendLog("载入提示：" + warning);
                }

                bool hadUserConfiguration = result.Existed
                    && Document.Data != null
                    && Document.Data.Configs != null
                    && Document.Data.Configs.Count > 0;

                LegacyAutoImportResult import = LegacyAutoImporter.Discover(
                    Document,
                    ConfigPath,
                    hadUserConfiguration);

                if (import.Changed)
                {
                    AttachDocument();
                    ConfigSet first = import.FirstImportedSet ?? GetFirstSet();
                    ConfigClass firstCourse = first == null || first.Classes == null ? null : first.Classes.FirstOrDefault();
                    SelectNode(first, firstCourse, false, 1);
                    IsDirty = true;
                    if (Save())
                    {
                        import.CommitState(ConfigPath);
                        StatusText = "已自动导入旧版配置";
                    }
                    else
                    {
                        import.Warnings.Add("自动导入的内容暂时没有保存，请检查配置后手动保存。");
                    }
                }
                else if (import.HasStateChanges)
                {
                    import.CommitState(ConfigPath);
                }

                foreach (string notice in import.Notices)
                {
                    startupWarnings.Add(notice);
                    AppendLog(notice);
                }

                foreach (string warning in import.Warnings)
                {
                    startupWarnings.Add(warning);
                    startupHasWarning = true;
                    AppendLog("导入提示：" + warning);
                }

                RefreshValidation();
                RefreshUmiPathStatus();
                RaiseStructureProperties();
                CommandManager.InvalidateRequerySuggested();
            }
            catch (Exception ex)
            {
                startupWarnings.Clear();
                startupWarnings.Add("读取配置失败，已改用默认配置。");
                startupWarnings.Add("原文件没有被修改，请检查文件内容或恢复备份。");
                startupHasWarning = true;
                StatusText = "读取失败，已使用默认配置";

                suppressDirty = true;
                try
                {
                    Document = ConfigFileService.CreateDefaultDocument();
                    AttachDocument();
                    SelectFirstItem();
                    selectedSection = 0;
                }
                finally
                {
                    suppressDirty = false;
                }

                LastSavedText = "尚未保存";
                IsDirty = true;
                AppendLog("读取配置失败：" + ex.Message);
                RefreshValidation();
                RefreshUmiPathStatus();
                RaiseStructureProperties();
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private bool Save()
        {
            if (isDesignMode || fileService == null)
            {
                return false;
            }

            if (HasResolutionInputError)
            {
                WpfDialogService.ShowWarning(
                    GetOwnerWindow(),
                    "分辨率格式不正确",
                    ResolutionInputError + Environment.NewLine + Environment.NewLine +
                    "请修改后再保存，例如：1920 × 1080。");
                StatusText = "保存失败：分辨率格式不正确";
                return false;
            }

            ValidationResult saveValidation = ConfigValidator.Validate(Document, false, true);
            if (saveValidation.HasErrors)
            {
                WpfDialogService.ShowWarning(
                    GetOwnerWindow(),
                    "无法保存",
                    "以下内容需要修正后才能保存：" + Environment.NewLine + Environment.NewLine + saveValidation.ErrorText);
                StatusText = "保存失败：配置存在错误";
                return false;
            }

            try
            {
                EnsureSaveReady();
                fileService.Save(Document);
                IsDirty = false;
                LastSavedText = "最后保存 " + DateTime.Now.ToString("HH:mm:ss");
                StatusText = saveValidation.HasWarnings
                    ? string.Format("配置已保存（{0} 项提示）", saveValidation.WarningCount)
                    : "配置已保存";
                AppendLog("配置已保存。");
                RefreshValidation();
                return true;
            }
            catch (Exception ex)
            {
                AppendLog("保存配置失败：" + ex.Message);
                string detail = ex is InvalidDataException
                    ? ex.Message
                    : "保存配置时遇到问题，原配置不会被覆盖。请确认文件没有被其他程序占用。";
                WpfDialogService.ShowError(
                    GetOwnerWindow(),
                    "保存失败",
                    detail);
                StatusText = "保存失败";
                return false;
            }
        }

        #endregion

        #region OCR 与路径

        private void BrowseUmi()
        {
            if (isDesignMode || Ocr == null)
            {
                return;
            }

            OpenFileDialog dialog = new OpenFileDialog
            {
                Title = "选择 Umi-OCR 程序",
                Filter = "可执行程序 (*.exe)|*.exe|所有文件 (*.*)|*.*",
                CheckFileExists = true,
                Multiselect = false
            };

            string current = AppPaths.ResolveFullPath(Ocr.UmiPath);
            if (!string.IsNullOrEmpty(current))
            {
                string directory = Path.GetDirectoryName(current);
                if (!string.IsNullOrEmpty(directory) && Directory.Exists(directory))
                {
                    dialog.InitialDirectory = directory;
                }
            }

            if (dialog.ShowDialog(GetOwnerWindow()) == true)
            {
                Ocr.UseUmiOcr = true;
                Ocr.UmiPath = dialog.FileName;
                if (!Ocr.UmiHttpPort.HasValue)
                {
                    Ocr.UmiHttpPort = AppOptions.DefaultUmiPort;
                }

                RefreshUmiPathStatus();
                StatusText = "已选择 Umi-OCR 程序。";
            }
        }

        private void UseDefaultUmiPath()
        {
            if (isDesignMode || Ocr == null)
            {
                return;
            }

            string defaultPath = AppPaths.ResolveDefaultUmiPath();
            if (string.IsNullOrEmpty(defaultPath))
            {
                WpfDialogService.ShowInfo(
                    GetOwnerWindow(),
                    "未找到程序",
                    "程序所在目录中没有找到 Umi-OCR 程序，因此没有自动填入。" + Environment.NewLine + Environment.NewLine +
                    "请把 Umi-OCR 程序放到程序目录，或点击“浏览”选择其他位置。");
                StatusText = "没有找到 Umi-OCR 程序";
                return;
            }

            Ocr.UseUmiOcr = true;
            Ocr.UmiPath = defaultPath;
            if (!Ocr.UmiHttpPort.HasValue)
            {
                Ocr.UmiHttpPort = AppOptions.DefaultUmiPort;
            }

            RefreshUmiPathStatus();
            StatusText = "已填入程序所在目录中的 Umi-OCR 程序。";
        }

        private void RefreshUmiPathStatus()
        {
            if (isDesignMode)
            {
                bool valid = Ocr != null && Ocr.UseUmiOcr && !string.IsNullOrWhiteSpace(Ocr.UmiPath);
                IsUmiPathValid = valid;
                IsUmiPathMissing = false;
                UmiPathStatusText = valid
                    ? "已找到 Umi-OCR 程序。"
                    : "当前使用 Windows 自带识别，Umi-OCR 程序位置不参与运行。";
                return;
            }

            if (Ocr == null)
            {
                IsUmiPathValid = false;
                IsUmiPathMissing = true;
                UmiPathStatusText = "缺少文字识别设置。";
                return;
            }

            if (Ocr.IsWinOcr)
            {
                IsUmiPathValid = false;
                IsUmiPathMissing = false;
                UmiPathStatusText = "当前使用 Windows 自带识别，Umi-OCR 程序位置和端口不参与运行。";
                return;
            }

            if (string.IsNullOrWhiteSpace(Ocr.UmiPath))
            {
                IsUmiPathValid = false;
                IsUmiPathMissing = true;
                UmiPathStatusText = "尚未设置 Umi-OCR 程序位置。程序只会自动使用已经存在的 Umi-OCR 程序。";
                return;
            }

            string fullPath = AppPaths.ResolveFullPath(Ocr.UmiPath);
            if (File.Exists(fullPath))
            {
                IsUmiPathValid = true;
                IsUmiPathMissing = false;
                UmiPathStatusText = "已找到 Umi-OCR 程序。";
            }
            else
            {
                IsUmiPathValid = false;
                IsUmiPathMissing = true;
                UmiPathStatusText = AppOptions.IsDefaultUmiPathLiteral(Ocr.UmiPath)
                    ? "没有找到 Umi-OCR 程序，请点击“浏览”选择。"
                    : "没有找到 Umi-OCR 程序，请点击“浏览”重新选择。";
            }
        }

        private void HandleOcrTypeChanged()
        {
            if (isDesignMode || Ocr == null || handlingOcrType)
            {
                return;
            }

            handlingOcrType = true;
            try
            {
                if (Ocr.UseUmiOcr)
                {
                    if (!Ocr.UmiHttpPort.HasValue)
                    {
                        Ocr.UmiHttpPort = AppOptions.DefaultUmiPort;
                    }

                    if (string.IsNullOrWhiteSpace(Ocr.UmiPath))
                    {
                        string defaultPath = AppPaths.ResolveDefaultUmiPath();
                        if (!string.IsNullOrEmpty(defaultPath))
                        {
                            Ocr.UmiPath = defaultPath;
                            StatusText = "已切换到 Umi-OCR，并自动找到程序。";
                        }
                        else
                        {
                            StatusText = "已切换到 Umi-OCR，但没有找到默认程序，请点击“浏览”选择。";
                        }
                    }
                    else
                    {
                        StatusText = "已切换到 Umi-OCR。";
                    }
                }
                else
                {
                    StatusText = "已切换到 Windows 自带识别，请阅读准确率警告。";
                }
            }
            finally
            {
                handlingOcrType = false;
            }

            RefreshUmiPathStatus();
        }

        #endregion

        #region 配置集与课程配置

        private void AddSet()
        {
            if (isDesignMode)
            {
                return;
            }

            int width;
            int height;
            AppPaths.GetPrimaryScreenSize(out width, out height);
            ConfigSet set = ConfigDocumentFactory.CreateConfigSet(
                MakeUniqueSetName("新建配置集"),
                width,
                height);
            set.Classes.Add(ConfigDocumentFactory.CreateConfigClass(MakeUniqueClassName(set, "大学生心理健康")));

            Sets.Add(set);
            ConfigClass first = set.Classes.FirstOrDefault();
            SelectNode(set, first, false, 1);
            StatusText = "已新增配置集：" + set.Name;
        }

        private void AddClass()
        {
            if (isDesignMode)
            {
                return;
            }

            ConfigSet set = GetActiveSet();
            if (set == null)
            {
                return;
            }

            ConfigClass item = ConfigDocumentFactory.CreateConfigClass(MakeUniqueClassName(set, "大学生心理健康"));
            set.Classes.Add(item);
            SelectNode(set, item, true, 2);
            StatusText = "已新增课程配置：" + item.DisplayName;
        }

        private void CopySelected()
        {
            if (isDesignMode)
            {
                return;
            }

            ConfigClass course = selectedNode as ConfigClass;
            if (course != null)
            {
                CopyCourse(course);
                return;
            }

            ConfigSet set = selectedNode as ConfigSet;
            if (set != null)
            {
                CopySet(set);
            }
        }

        private void CopySet(ConfigSet source)
        {
            if (source == null || Sets == null)
            {
                return;
            }

            ConfigSet copy = ConfigDocumentFactory.CloneSet(source);
            copy.Name = MakeUniqueSetName(string.IsNullOrWhiteSpace(source.Name) ? "配置集副本" : source.Name + " - 副本");
            copy.IsExpanded = true;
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

            int index = Sets.IndexOf(source);
            Sets.Insert(Math.Min(index + 1, Sets.Count), copy);
            ConfigClass first = copy.Classes == null ? null : copy.Classes.FirstOrDefault();
            SelectNode(copy, first, false, 1);
            IsDirty = true;
            StatusText = "已复制配置集：" + copy.Name;
        }

        private void CopyCourse(ConfigClass source)
        {
            ConfigSet set = GetParentSet(source) ?? selectedSet;
            if (set == null || set.Classes == null)
            {
                return;
            }

            ConfigClass copy = ConfigDocumentFactory.CloneClass(source);
            copy.Id = Guid.NewGuid().ToString("D");
            copy.Name = MakeUniqueClassName(set, string.IsNullOrWhiteSpace(source.Name) ? "课程配置副本" : source.Name + " - 副本");
            int index = set.Classes.IndexOf(source);
            set.Classes.Insert(Math.Min(index + 1, set.Classes.Count), copy);
            SelectNode(set, copy, true, 2);
            IsDirty = true;
            StatusText = "已复制课程配置：" + copy.DisplayName;
        }

        private void DeleteSelected()
        {
            if (isDesignMode)
            {
                return;
            }

            ConfigClass course = selectedNode as ConfigClass;
            if (course != null)
            {
                DeleteCourse(course);
                return;
            }

            ConfigSet set = selectedNode as ConfigSet;
            if (set != null)
            {
                DeleteSetWithConfirm(set);
            }
        }

        private void DeleteSetWithConfirm(ConfigSet set)
        {
            if (set == null)
            {
                return;
            }

            int count = set.Classes == null ? 0 : set.Classes.Count;
            bool confirmed = WpfDialogService.Confirm(
                GetOwnerWindow(),
                "删除配置集",
                string.Format("确定删除配置集“{0}”及其中的 {1} 门课程配置吗？此操作不可撤销。", set.DisplayName, count));
            if (!confirmed)
            {
                return;
            }

            RemoveSet(set);
        }

        private void DeleteCourse(ConfigClass course)
        {
            ConfigSet set = GetParentSet(course);
            if (set == null)
            {
                return;
            }

            if (set.Classes == null || set.Classes.Count <= 1)
            {
                bool confirmed = WpfDialogService.Confirm(
                    GetOwnerWindow(),
                    "删除课程配置",
                    string.Format(
                        "“{0}”是该配置集中最后一门课程配置。删除后整个配置集也会被删除，是否继续？",
                        course.DisplayName));
                if (confirmed)
                {
                    RemoveSet(set);
                }

                return;
            }

            bool remove = WpfDialogService.Confirm(
                GetOwnerWindow(),
                "删除课程配置",
                string.Format("确定删除课程配置“{0}”吗？此操作不可撤销。", course.DisplayName));
            if (!remove)
            {
                return;
            }

            int index = set.Classes.IndexOf(course);
            set.Classes.Remove(course);
            if (set.Classes.Count > 0)
            {
                SelectNode(set, set.Classes[Math.Min(index, set.Classes.Count - 1)], true, 2);
            }
            else
            {
                SelectNode(set, null, false, 1);
            }

            IsDirty = true;
            RefreshValidation();
            StatusText = "已删除课程配置";
        }

        private void RemoveSet(ConfigSet set)
        {
            if (set == null || Sets == null)
            {
                return;
            }

            int index = Sets.IndexOf(set);
            Sets.Remove(set);

            if (Sets.Count == 0)
            {
                int width;
                int height;
                AppPaths.GetPrimaryScreenSize(out width, out height);
                ConfigSet fallback = ConfigDocumentFactory.CreateConfigSet("新建配置集", width, height);
                fallback.Classes.Add(ConfigDocumentFactory.CreateConfigClass("大学生心理健康"));
                Sets.Add(fallback);
                SelectNode(fallback, fallback.Classes.FirstOrDefault(), false, 1);
            }
            else
            {
                ConfigSet next = Sets[Math.Min(index, Sets.Count - 1)];
                SelectNode(next, next.Classes == null ? null : next.Classes.FirstOrDefault(), false, 1);
            }

            IsDirty = true;
            RefreshValidation();
            StatusText = "已删除配置集";
        }

        private void MergeSets()
        {
            if (isDesignMode || Sets == null || Sets.Count < 2)
            {
                return;
            }

            Views.MergeSetsWindow dialog = new Views.MergeSetsWindow(Sets, selectedSet);
            dialog.Owner = GetOwnerWindow();
            if (dialog.ShowDialog() != true || dialog.ViewModel == null)
            {
                return;
            }

            IList<ConfigSet> selected = dialog.ViewModel.SelectedSets;
            ConfigSet primary = dialog.ViewModel.PrimarySet;
            if (selected.Count < 2 || primary == null)
            {
                return;
            }

            ConfigSet merged;
            try
            {
                merged = ConfigMergeService.Merge(selected, primary);
            }
            catch (Exception ex)
            {
                WpfDialogService.ShowError(
                    GetOwnerWindow(),
                    "无法合并",
                    "合并配置集时遇到问题，请检查所选配置集后重试。");
                AppendLog("合并配置集失败：" + ex.Message);
                return;
            }

            int index = Sets.IndexOf(primary);
            suppressDirty = true;
            try
            {
                foreach (ConfigSet set in selected)
                {
                    Sets.Remove(set);
                }

                Sets.Insert(Math.Min(Math.Max(0, index), Sets.Count), merged);
            }
            finally
            {
                suppressDirty = false;
            }

            ConfigClass first = merged.Classes == null ? null : merged.Classes.FirstOrDefault();
            SelectNode(merged, first, false, 1);
            IsDirty = true;
            RefreshValidation();
            StatusText = "已合并配置集，请保存";
            AppendLog(string.Format("已将 {0} 个配置集合并为“{1}”。", selected.Count, merged.DisplayName));
        }

        private void AddVideoEnd()
        {
            if (isDesignMode || selectedClass == null || selectedClass.IsVideoEndFunctionConfig == null)
            {
                return;
            }

            VideoEndEntry entry = new VideoEndEntry
            {
                Text = AppOptions.VideoEndTexts[0],
                RectOcr = new ConfigRectangle { X = 0, Y = 0, Width = 100, Height = 40 }
            };
            selectedClass.IsVideoEndFunctionConfig.Ends.Add(entry);
            StatusText = "已新增结束语条目，请检查区域坐标。";
        }

        private void RemoveVideoEnd(VideoEndEntry entry)
        {
            if (isDesignMode || selectedClass == null || selectedClass.IsVideoEndFunctionConfig == null || entry == null)
            {
                return;
            }

            selectedClass.IsVideoEndFunctionConfig.Ends.Remove(entry);
            StatusText = "已删除结束语条目。";
        }

        private void PickPoint(string field)
        {
            if (isDesignMode || selectedSet == null || string.IsNullOrEmpty(field) || isPicking)
            {
                return;
            }

            PickPointAsync(field);
        }

        private async void PickPointAsync(string field)
        {
            isPicking = true;
            Window owner = GetOwnerWindow();
            WindowState previousState = owner == null ? WindowState.Normal : owner.WindowState;
            Views.CountdownWindow countdown = null;
            try
            {
                if (owner != null)
                {
                    owner.WindowState = WindowState.Minimized;
                }

                countdown = new Views.CountdownWindow();
                countdown.Show();
                for (int step = 30; step >= 1; step--)
                {
                    countdown.SetCountdown((step + 9) / 10);
                    await Task.Delay(100);
                    if (countdown.IsCancelled)
                    {
                        return;
                    }

                    if (countdown.IsConfirmed)
                    {
                        break;
                    }
                }

                if (countdown.IsCancelled)
                {
                    return;
                }

                System.Drawing.Point point = 全自动网课核心.InputSimulator.GetMousePosition();
                if (countdown.IsVisible)
                {
                    countdown.Close();
                }

                countdown = null;
                ApplyPickedPoint(field, point);
            }
            catch (Exception ex)
            {
                AppendLog("获取鼠标坐标失败：" + ex.Message);
                WpfDialogService.ShowError(
                    GetOwnerWindow(),
                    "获取坐标失败",
                    "获取鼠标位置时遇到问题，请重试。");
            }
            finally
            {
                if (countdown != null && countdown.IsVisible)
                {
                    countdown.Close();
                }

                if (owner != null)
                {
                    owner.WindowState = previousState;
                    owner.Activate();
                }

                isPicking = false;
            }
        }

        private void ApplyPickedPoint(string field, System.Drawing.Point point)
        {
            ConfigSet set = selectedSet;
            if (set == null)
            {
                return;
            }

            switch (field)
            {
                case "nextVideo":
                    set.NextVideo = new ConfigPoint { X = point.X, Y = point.Y };
                    break;
                case "exitQuestion":
                    set.ExitQuestion = new ConfigPoint { X = point.X, Y = point.Y };
                    break;
                case "exitTips":
                    set.ExitTips = new ConfigPoint { X = point.X, Y = point.Y };
                    break;
                case "exitVideo":
                    set.ExitVideo = new ConfigPoint { X = point.X, Y = point.Y };
                    break;
                case "questionNull":
                    if (set.GetOptionFunctionConfig != null)
                    {
                        set.GetOptionFunctionConfig.QuestionNull = new ConfigPoint { X = point.X, Y = point.Y };
                    }
                    break;
                default:
                    return;
            }

            StatusText = string.Format("已获取坐标：({0}, {1})", point.X, point.Y);
        }

        private void PickRegion(string field)
        {
            if (isDesignMode || selectedSet == null || string.IsNullOrEmpty(field) || isPicking)
            {
                return;
            }

            PickRegionCore(delegate (System.Drawing.Rectangle region)
            {
                ConfigSet set = selectedSet;
                if (set == null || set.GetOptionFunctionConfig == null)
                {
                    return;
                }

                if (string.Equals(field, "questionArea", StringComparison.Ordinal))
                {
                    set.GetOptionFunctionConfig.OcrQuestionArea = ToConfigRectangle(region);
                }
                else if (string.Equals(field, "optionArea", StringComparison.Ordinal))
                {
                    set.GetOptionFunctionConfig.OptionArea = ToConfigRectangle(region);
                }

                StatusText = string.Format("已选择区域：宽 {0}，高 {1}", region.Width, region.Height);
            });
        }

        private void PickEndRegion(VideoEndEntry entry)
        {
            if (isDesignMode || entry == null || isPicking)
            {
                return;
            }

            PickRegionCore(delegate (System.Drawing.Rectangle region)
            {
                entry.RectOcr = ToConfigRectangle(region);
                StatusText = string.Format("已选择结束语区域：宽 {0}，高 {1}", region.Width, region.Height);
            });
        }

        private void PickVideoTimeRegion()
        {
            if (isDesignMode || selectedClass == null || selectedClass.IsVideoEndFunctionConfig == null || isPicking)
            {
                return;
            }

            PickRegionCore(delegate (System.Drawing.Rectangle region)
            {
                selectedClass.IsVideoEndFunctionConfig.OcrVideoTime = ToConfigRectangle(region);
                StatusText = string.Format("已选择时间区域：宽 {0}，高 {1}", region.Width, region.Height);
            });
        }

        private async void PickRegionCore(Action<System.Drawing.Rectangle> apply)
        {
            isPicking = true;
            Window owner = GetOwnerWindow();
            WindowState previousState = owner == null ? WindowState.Normal : owner.WindowState;
            System.Drawing.Bitmap screenshot = null;
            try
            {
                if (owner != null)
                {
                    owner.WindowState = WindowState.Minimized;
                }

                // 等待窗口最小化动画完成，再对桌面截图，避免截到程序自身。
                await Task.Delay(320);
                if (owner != null && !owner.IsLoaded)
                {
                    return;
                }

                screenshot = CapturePrimaryScreen();
                Views.RegionPickerWindow picker = new Views.RegionPickerWindow();
                picker.SetSnapshot(screenshot);
                bool? accepted = picker.ShowDialog();
                if (accepted == true && picker.SelectedRegion.Width > 0 && picker.SelectedRegion.Height > 0 && apply != null)
                {
                    apply(picker.SelectedRegion);
                }
            }
            catch (Exception ex)
            {
                AppendLog("选择屏幕区域失败：" + ex.Message);
                WpfDialogService.ShowError(
                    GetOwnerWindow(),
                    "选择区域失败",
                    "选择屏幕区域时遇到问题，请重试。");
            }
            finally
            {
                if (screenshot != null)
                {
                    screenshot.Dispose();
                }

                if (owner != null && owner.IsLoaded)
                {
                    owner.WindowState = previousState;
                    owner.Activate();
                }

                isPicking = false;
            }
        }

        private static System.Drawing.Bitmap CapturePrimaryScreen()
        {
            System.Drawing.Rectangle bounds = System.Windows.Forms.Screen.PrimaryScreen.Bounds;
            System.Drawing.Bitmap bitmap = new System.Drawing.Bitmap(bounds.Width, bounds.Height);
            using (System.Drawing.Graphics graphics = System.Drawing.Graphics.FromImage(bitmap))
            {
                graphics.CopyFromScreen(
                    bounds.Left,
                    bounds.Top,
                    0,
                    0,
                    bounds.Size,
                    System.Drawing.CopyPixelOperation.SourceCopy);
            }

            return bitmap;
        }

        private static ConfigRectangle ToConfigRectangle(System.Drawing.Rectangle rectangle)
        {
            return new ConfigRectangle
            {
                X = rectangle.X,
                Y = rectangle.Y,
                Width = rectangle.Width,
                Height = rectangle.Height
            };
        }

        #endregion


        #region 运行监视器

        private void Start()
        {
            if (isDesignMode || IsRunning)
            {
                return;
            }

            ValidationResult runCheck = ConfigValidator.Validate(Document, true, true);
            if (runCheck.HasErrors)
            {
                WpfDialogService.ShowWarning(GetOwnerWindow(), "无法开始", CoreRuntimeAdapter.BuildError(runCheck));
                StatusText = "无法开始：配置内容不完整";
                return;
            }

            if (IsDirty && !Save())
            {
                return;
            }

            ConfigSet set = selectedSet ?? GetFirstSet();
            ConfigClass item = selectedClass;
            if (item == null && set != null && set.Classes != null)
            {
                item = set.Classes.FirstOrDefault();
            }

            string error;
            全自动网课核心.AutomateClassConfig coreConfig = CoreRuntimeAdapter.Build(Document, set, item, out error);
            if (coreConfig == null)
            {
                WpfDialogService.ShowWarning(
                    GetOwnerWindow(),
                    "无法开始",
                    string.IsNullOrEmpty(error) ? "当前配置不完整，请检查后再开始。" : error);
                StatusText = "无法开始：配置内容不完整";
                return;
            }

            全自动网课核心.Logger newLogger = new 全自动网课核心.Logger("应用");
            newLogger.AddOutput(new ObservableLogOutput(AppendLog));
            try
            {
                newLogger.AddOutput(new 全自动网课核心.FileLogOutput(AppPaths.LogFilePath));
            }
            catch (Exception ex)
            {
                AppendLog("文件日志不可用：" + ex.Message);
            }

            try
            {
                全自动网课核心.AutomateClass newAutomateClass = new 全自动网课核心.AutomateClass(newLogger, coreConfig);
                newAutomateClass.InputError += AutomateClass_InputError;
                logger = newLogger;
                automateClass = newAutomateClass;
                newAutomateClass.Run();
                IsRunning = true;
                StatusText = string.Format("监视器已启动：{0} / {1}", set.Name, item.Name);
                AppendLog(string.Format("启动监视器：配置集“{0}”，课程“{1}”。", set.Name, item.Name));
                if (Document.Data.Ocr != null && Document.Data.Ocr.IsWinOcr)
                {
                    AppendLog("警告：当前使用 Windows 自带识别，中文识别准确率较低，请留意题目选项和视频结束判断结果。");
                }

                AppendLog("请切换到课程页面。程序会定时读取页面内容并识别屏幕。");
            }
            catch (Exception ex)
            {
                AppendLog("启动监视器失败：" + ex.Message);
                WpfDialogService.ShowError(
                    GetOwnerWindow(),
                    "启动失败",
                    "启动监视器时遇到问题，请稍后重试。");
                StatusText = "启动监视器失败";
                try
                {
                    newLogger.Dispose();
                }
                catch (Exception)
                {
                }
            }
        }

        private void Stop()
        {
            if (automateClass != null)
            {
                try
                {
                    automateClass.Stop();
                }
                catch (Exception ex)
                {
                    AppendLog("停止监视器失败：" + ex.Message);
                }
            }

            IsRunning = false;
            StatusText = "监视器已停止";
            AppendLog("停止监视器。");
        }

        private void AutomateClass_InputError(string message)
        {
            Application application = Application.Current;
            if (application == null)
            {
                return;
            }

            application.Dispatcher.BeginInvoke(new Action(() =>
            {
                AppendLog("输入错误：" + message);
                StatusText = "输入错误：" + message;

                if (DateTime.Now - lastInputErrorShown < TimeSpan.FromSeconds(30))
                {
                    return;
                }

                lastInputErrorShown = DateTime.Now;
                WpfDialogService.ShowWarning(
                    GetOwnerWindow(),
                    "按键发送失败",
                    message + Environment.NewLine + Environment.NewLine +
                    "请确认：" + Environment.NewLine +
                    "1. 浏览器窗口处于前台，课程页面已获得焦点；" + Environment.NewLine +
                    "2. 程序与浏览器使用相同的权限级别；" + Environment.NewLine +
                    "3. 没有被其他全屏窗口或高权限窗口遮挡。");
            }));
        }

        #endregion

        #region 关闭与日志

        /// <summary>
        /// 关闭窗口前确认。返回 false 表示取消关闭。
        /// </summary>
        public bool ConfirmClose()
        {
            if (isDesignMode)
            {
                return true;
            }

            if (IsRunning)
            {
                bool stop = WpfDialogService.Confirm(
                    GetOwnerWindow(),
                    "退出程序",
                    "监视器正在运行。退出程序将停止监视，是否继续？");
                if (!stop)
                {
                    return false;
                }

                Stop();
            }

            if (IsDirty)
            {
                WpfDialogChoice choice = WpfDialogService.ConfirmWithCancel(
                    GetOwnerWindow(),
                    "未保存的配置",
                    "当前配置有未保存的修改。是否保存后退出？");
                if (choice == WpfDialogChoice.Cancel)
                {
                    return false;
                }

                if (choice == WpfDialogChoice.Yes && !Save())
                {
                    return false;
                }
            }

            return true;
        }

        private void ClearLog()
        {
            LogText = string.Empty;
            StatusText = "日志已清空";
        }

        private void OpenHelp()
        {
            Views.HelpWindow window = new Views.HelpWindow();
            window.Owner = GetOwnerWindow();
            window.ShowDialog();
        }

        private void AppendLog(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }

            Application application = Application.Current;
            if (application != null && application.Dispatcher != null && !application.Dispatcher.CheckAccess())
            {
                application.Dispatcher.BeginInvoke(new Action<string>(AppendLog), message);
                return;
            }

            string line = "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + message;
            string newText = string.IsNullOrEmpty(LogText) ? line : LogText + Environment.NewLine + line;
            if (newText.Length > MaxLogCharacters)
            {
                newText = newText.Substring(newText.Length - MaxLogCharacters);
            }

            LogText = newText;
        }

        #endregion

        #region 属性跟踪

        private void AttachDocument()
        {
            DetachDocument();
            if (Document == null)
            {
                return;
            }

            Track(Document);
            Track(Document.Data);
            if (Document.Data != null)
            {
                Track(Document.Data.Ocr);
                if (Document.Data.Configs != null)
                {
                    TrackCollection(Document.Data.Configs, Configs_CollectionChanged);
                    foreach (ConfigSet set in Document.Data.Configs)
                    {
                        TrackSet(set);
                    }
                }
            }
        }

        private void TrackSet(ConfigSet set)
        {
            if (set == null)
            {
                return;
            }

            Track(set);
            Track(set.Resolution);
            Track(set.NextVideo);
            Track(set.ExitQuestion);
            Track(set.ExitTips);
            Track(set.ExitVideo);

            GetOptionSettings option = set.GetOptionFunctionConfig;
            if (option != null)
            {
                Track(option);
                Track(option.QuestionNull);
                Track(option.OcrQuestionArea);
                Track(option.OptionArea);
            }

            if (set.Classes != null)
            {
                TrackCollection(set.Classes, Classes_CollectionChanged);
                foreach (ConfigClass item in set.Classes)
                {
                    TrackClass(item);
                }
            }
        }

        private void TrackClass(ConfigClass item)
        {
            if (item == null)
            {
                return;
            }

            Track(item);
            VideoEndSettings videoEnd = item.IsVideoEndFunctionConfig;
            if (videoEnd == null)
            {
                return;
            }

            Track(videoEnd);
            Track(videoEnd.OcrVideoTime);
            if (videoEnd.Ends != null)
            {
                TrackCollection(videoEnd.Ends, Ends_CollectionChanged);
                foreach (VideoEndEntry entry in videoEnd.Ends)
                {
                    if (entry != null)
                    {
                        Track(entry);
                        Track(entry.RectOcr);
                    }
                }
            }
        }

        private void Track(INotifyPropertyChanged item)
        {
            if (item == null || trackedObjects.Contains(item))
            {
                return;
            }

            trackedObjects.Add(item);
            item.PropertyChanged += TrackedObject_PropertyChanged;
        }

        private void TrackCollection(INotifyCollectionChanged collection, NotifyCollectionChangedEventHandler handler)
        {
            if (collection == null)
            {
                return;
            }

            collection.CollectionChanged += handler;
            trackedCollections.Add(new KeyValuePair<INotifyCollectionChanged, NotifyCollectionChangedEventHandler>(collection, handler));
        }

        private void DetachDocument()
        {
            foreach (INotifyPropertyChanged item in trackedObjects)
            {
                item.PropertyChanged -= TrackedObject_PropertyChanged;
            }

            trackedObjects.Clear();

            foreach (KeyValuePair<INotifyCollectionChanged, NotifyCollectionChangedEventHandler> pair in trackedCollections)
            {
                pair.Key.CollectionChanged -= pair.Value;
            }

            trackedCollections.Clear();
        }

        private void TrackedObject_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (string.Equals(e.PropertyName, "IsSelected", StringComparison.Ordinal))
            {
                if (!suppressNodeSelection)
                {
                    HandleNodeSelection(sender);
                }

                return;
            }

            if (string.Equals(e.PropertyName, "IsExpanded", StringComparison.Ordinal))
            {
                return;
            }

            if (suppressDirty)
            {
                return;
            }

            IsDirty = true;

            if (ReferenceEquals(sender, Ocr))
            {
                if (string.Equals(e.PropertyName, "Type", StringComparison.Ordinal))
                {
                    HandleOcrTypeChanged();
                }

                if (string.Equals(e.PropertyName, "Type", StringComparison.Ordinal)
                    || string.Equals(e.PropertyName, "UmiPath", StringComparison.Ordinal))
                {
                    RefreshUmiPathStatus();
                }
            }

            RefreshValidation();
        }

        private void Configs_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            AttachDocument();
            if (suppressDirty)
            {
                return;
            }

            if (selectedSet == null || Sets == null || !Sets.Contains(selectedSet))
            {
                ConfigSet first = GetFirstSet();
                SelectNode(first, first == null || first.Classes == null ? null : first.Classes.FirstOrDefault(), false, 1);
            }

            IsDirty = true;
            RefreshValidation();
        }

        private void Classes_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            AttachDocument();
            if (suppressDirty)
            {
                return;
            }

            ConfigClass selectedCourse = selectedNode as ConfigClass;
            if (selectedSet != null && selectedCourse != null
                && (selectedSet.Classes == null || !selectedSet.Classes.Contains(selectedCourse)))
            {
                ConfigClass first = selectedSet.Classes == null ? null : selectedSet.Classes.FirstOrDefault();
                if (first != null)
                {
                    SelectNode(selectedSet, first, true, 2);
                }
                else
                {
                    SelectNode(selectedSet, null, false, 1);
                }
            }

            IsDirty = true;
            RefreshValidation();
        }

        private void Ends_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            AttachDocument();
            if (suppressDirty)
            {
                return;
            }

            IsDirty = true;
            RefreshValidation();
        }

        private void SetSelectedSet(ConfigSet value, bool updateSection)
        {
            if (value == null)
            {
                SelectNode(null, null, false, updateSection ? 1 : selectedSection);
                return;
            }

            ConfigClass first = value.Classes == null ? null : value.Classes.FirstOrDefault();
            SelectNode(value, first, false, updateSection ? 1 : selectedSection);
        }

        private void SetSelectedClass(ConfigClass value, bool updateSection)
        {
            ConfigSet parent = value == null ? selectedSet : GetParentSet(value);
            if (parent == null)
            {
                parent = selectedSet;
            }

            SelectNode(parent, value, value != null, updateSection ? 2 : selectedSection);
        }

        private void SelectNode(ConfigSet set, ConfigClass item, bool classNode, int section)
        {
            bool setChanged = !ReferenceEquals(selectedSet, set);
            suppressNodeSelection = true;
            try
            {
                if (Sets != null)
                {
                    foreach (ConfigSet current in Sets)
                    {
                        if (current == null)
                        {
                            continue;
                        }

                        current.IsSelected = false;
                        if (current.Classes != null)
                        {
                            foreach (ConfigClass course in current.Classes)
                            {
                                if (course != null)
                                {
                                    course.IsSelected = false;
                                }
                            }
                        }
                    }
                }

                selectedSet = set;
                selectedClass = item;
                selectedNode = classNode ? (object)item : set;
                if (setChanged)
                {
                    resolutionInput = set == null || set.Resolution == null
                        ? string.Empty
                        : set.Resolution.DisplayText;
                    resolutionInputError = string.Empty;
                }

                if (set != null)
                {
                    set.IsExpanded = true;
                    if (classNode && item != null)
                    {
                        item.IsSelected = true;
                    }
                    else
                    {
                        set.IsSelected = true;
                    }
                }

                selectedSection = Math.Max(0, Math.Min(2, section));
            }
            finally
            {
                suppressNodeSelection = false;
            }

            OnPropertyChanged("SelectedSet");
            OnPropertyChanged("Classes");
            OnPropertyChanged("SelectedClass");
            OnPropertyChanged("SelectedNode");
            OnPropertyChanged("HasSelectedSet");
            OnPropertyChanged("HasSelectedClass");
            OnPropertyChanged("HasSelectedNode");
            OnPropertyChanged("SelectionDescription");
            OnPropertyChanged("CanCopySelected");
            OnPropertyChanged("CanDeleteSelected");
            OnPropertyChanged("SelectedSection");
            OnPropertyChanged("ResolutionInput");
            OnPropertyChanged("ResolutionInputError");
            OnPropertyChanged("HasResolutionInputError");
            OnPropertyChanged("CanRun");
            CommandManager.InvalidateRequerySuggested();
        }

        private void HandleNodeSelection(object sender)
        {
            if (suppressNodeSelection)
            {
                return;
            }

            ConfigClass course = sender as ConfigClass;
            if (course != null)
            {
                if (!course.IsSelected)
                {
                    return;
                }

                ConfigSet parent = GetParentSet(course);
                if (parent != null)
                {
                    SelectNode(parent, course, true, 2);
                }

                return;
            }

            ConfigSet set = sender as ConfigSet;
            if (set != null && set.IsSelected)
            {
                ConfigClass first = set.Classes == null ? null : set.Classes.FirstOrDefault();
                SelectNode(set, first, false, 1);
            }
        }

        private void SelectFirstItem()
        {
            ConfigSet first = GetFirstSet();
            ConfigClass firstClass = first == null || first.Classes == null ? null : first.Classes.FirstOrDefault();
            SelectNode(first, firstClass, false, 0);
        }

        private ConfigSet GetFirstSet()
        {
            return Sets == null ? null : Sets.FirstOrDefault();
        }

        private ConfigSet GetActiveSet()
        {
            ConfigClass course = selectedNode as ConfigClass;
            if (course != null)
            {
                ConfigSet parent = GetParentSet(course);
                if (parent != null)
                {
                    return parent;
                }
            }

            return selectedSet ?? GetFirstSet();
        }

        private ConfigSet GetParentSet(ConfigClass course)
        {
            if (course == null || Sets == null)
            {
                return null;
            }

            foreach (ConfigSet set in Sets)
            {
                if (set != null && set.Classes != null && set.Classes.Contains(course))
                {
                    return set;
                }
            }

            return null;
        }

        private void RefreshValidation()
        {
            runValidation = ConfigValidator.Validate(Document, true, !isDesignMode);
            validationIssues.Clear();
            foreach (ValidationIssue issue in runValidation.Issues)
            {
                validationIssues.Add(issue);
            }

            OnPropertyChanged("ValidationSummary");
            OnPropertyChanged("HasValidationErrors");
            OnPropertyChanged("HasValidationWarnings");
            OnPropertyChanged("ValidationErrorCount");
            OnPropertyChanged("ValidationWarningCount");
            OnPropertyChanged("CanRun");
            CommandManager.InvalidateRequerySuggested();
        }

        private void RaiseStructureProperties()
        {
            OnPropertyChanged("Sets");
            OnPropertyChanged("Classes");
            OnPropertyChanged("Ocr");
            OnPropertyChanged("SelectedSet");
            OnPropertyChanged("SelectedClass");
            OnPropertyChanged("SelectedNode");
            OnPropertyChanged("HasSelectedSet");
            OnPropertyChanged("HasSelectedClass");
            OnPropertyChanged("HasSelectedNode");
            OnPropertyChanged("SelectionDescription");
            OnPropertyChanged("CanCopySelected");
            OnPropertyChanged("CanDeleteSelected");
        }

        private void EnsureSaveReady()
        {
            if (Document == null)
            {
                return;
            }

            Document.Version = "1.0";
            if (Document.Data == null || Document.Data.Configs == null)
            {
                return;
            }

            foreach (ConfigSet set in Document.Data.Configs)
            {
                if (set == null || set.Classes == null)
                {
                    continue;
                }

                foreach (ConfigClass item in set.Classes)
                {
                    if (item != null && string.IsNullOrWhiteSpace(item.Id))
                    {
                        item.Id = Guid.NewGuid().ToString("D");
                    }
                }
            }
        }

        #endregion

        #region 辅助

        private void SetResolutionInputError(string message)
        {
            string value = message ?? string.Empty;
            if (string.Equals(resolutionInputError, value, StringComparison.Ordinal))
            {
                return;
            }

            resolutionInputError = value;
            OnPropertyChanged("ResolutionInputError");
            OnPropertyChanged("HasResolutionInputError");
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
                .Replace("　", string.Empty);
            string[] parts = normalized.Split(new[] { 'x' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2)
            {
                return false;
            }

            if (!int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out width)
                || !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out height))
            {
                return false;
            }

            return width > 0 && height > 0 && width <= 100000 && height <= 100000;
        }

        private string MakeUniqueSetName(string baseName)
        {
            return MakeUniqueSetName(baseName, new HashSet<string>(
                Sets == null ? new string[0] : Sets.Select(item => item.Name ?? string.Empty),
                StringComparer.CurrentCultureIgnoreCase));
        }

        private static string MakeUniqueSetName(string baseName, HashSet<string> existingNames)
        {
            string name = string.IsNullOrWhiteSpace(baseName) ? "新建配置集" : baseName.Trim();
            string candidate = name;
            int suffix = 2;
            while (existingNames.Contains(candidate))
            {
                candidate = string.Format("{0} ({1})", name, suffix);
                suffix++;
            }

            return candidate;
        }

        private string MakeUniqueClassName(ConfigSet set, string baseName)
        {
            string name = string.IsNullOrWhiteSpace(baseName) ? "新建课程" : baseName.Trim();
            if (set == null || set.Classes == null)
            {
                return name;
            }

            string candidate = name;
            int suffix = 2;
            while (set.Classes.Any(item => string.Equals(item.Name, candidate, StringComparison.CurrentCultureIgnoreCase)))
            {
                candidate = string.Format("{0} ({1})", name, suffix);
                suffix++;
            }

            return candidate;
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

        private static Window GetOwnerWindow()
        {
            Application application = Application.Current;
            if (application == null)
            {
                return null;
            }

            return application.MainWindow;
        }

        #endregion
    }
}
