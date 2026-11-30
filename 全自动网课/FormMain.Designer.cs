namespace 全自动网课核心
{
    partial class FormMain
    {
        /// <summary>
        /// 必需的设计器变量。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// 清理所有正在使用的资源。
        /// </summary>
        /// <param name="disposing">如果应释放托管资源，为 true；否则为 false。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows 窗体设计器生成的代码

        /// <summary>
        /// 设计器支持所需的方法 - 不要修改
        /// 使用代码编辑器修改此方法的内容。
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FormMain));
            this.panelHeader = new System.Windows.Forms.Panel();
            this.btnToggleRun = new System.Windows.Forms.Button();
            this.labelRunState = new System.Windows.Forms.Label();
            this.labelSubtitle = new System.Windows.Forms.Label();
            this.labelTitle = new System.Windows.Forms.Label();
            this.statusStrip = new System.Windows.Forms.StatusStrip();
            this.toolStripStatusLabelState = new System.Windows.Forms.ToolStripStatusLabel();
            this.toolStripStatusLabelSpring = new System.Windows.Forms.ToolStripStatusLabel();
            this.toolStripStatusLabelConfig = new System.Windows.Forms.ToolStripStatusLabel();
            this.splitMain = new System.Windows.Forms.SplitContainer();
            this.groupConfigs = new System.Windows.Forms.GroupBox();
            this.listViewConfigs = new System.Windows.Forms.ListView();
            this.columnName = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.columnResolution = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.columnCourse = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.panelListActions = new System.Windows.Forms.Panel();
            this.tableLayoutPanelListActions = new System.Windows.Forms.TableLayoutPanel();
            this.btnNew = new System.Windows.Forms.Button();
            this.btnSave = new System.Windows.Forms.Button();
            this.btnCopy = new System.Windows.Forms.Button();
            this.btnDelete = new System.Windows.Forms.Button();
            this.panelFilter = new System.Windows.Forms.Panel();
            this.btnFilterReset = new System.Windows.Forms.Button();
            this.comboFilterCourse = new System.Windows.Forms.ComboBox();
            this.labelFilterCourse = new System.Windows.Forms.Label();
            this.comboFilterResolution = new System.Windows.Forms.ComboBox();
            this.labelFilterResolution = new System.Windows.Forms.Label();
            this.tabMain = new System.Windows.Forms.TabControl();
            this.tabConfig = new System.Windows.Forms.TabPage();
            this.groupRegions = new System.Windows.Forms.GroupBox();
            this.btnClearOptionRegion = new System.Windows.Forms.Button();
            this.btnPickOptionRegion = new System.Windows.Forms.Button();
            this.textBoxOptionRegion = new System.Windows.Forms.TextBox();
            this.labelOptionRegion = new System.Windows.Forms.Label();
            this.btnClearQuestionRegion = new System.Windows.Forms.Button();
            this.btnPickQuestionRegion = new System.Windows.Forms.Button();
            this.textBoxQuestionRegion = new System.Windows.Forms.TextBox();
            this.labelQuestionRegion = new System.Windows.Forms.Label();
            this.btnRemoveEndRegion = new System.Windows.Forms.Button();
            this.btnClearEndRegion = new System.Windows.Forms.Button();
            this.btnPickEndRegion = new System.Windows.Forms.Button();
            this.listBoxEndRegions = new System.Windows.Forms.ListBox();
            this.labelEndRegion = new System.Windows.Forms.Label();
            this.groupOcr = new System.Windows.Forms.GroupBox();
            this.btnBrowseUmi = new System.Windows.Forms.Button();
            this.textBoxUmiPath = new System.Windows.Forms.TextBox();
            this.labelUmiPath = new System.Windows.Forms.Label();
            this.comboOcrEngine = new System.Windows.Forms.ComboBox();
            this.labelOcrEngine = new System.Windows.Forms.Label();
            this.groupBasic = new System.Windows.Forms.GroupBox();
            this.numericVideoCount = new System.Windows.Forms.NumericUpDown();
            this.labelVideoCount = new System.Windows.Forms.Label();
            this.comboCourseType = new System.Windows.Forms.ComboBox();
            this.labelCourse = new System.Windows.Forms.Label();
            this.comboResolution = new System.Windows.Forms.ComboBox();
            this.labelResolution = new System.Windows.Forms.Label();
            this.textBoxName = new System.Windows.Forms.TextBox();
            this.labelName = new System.Windows.Forms.Label();
            this.tabCoordinates = new System.Windows.Forms.TabPage();
            this.labelCoordinatesHint = new System.Windows.Forms.Label();
            this.groupPoints = new System.Windows.Forms.GroupBox();
            this.btnClearCloseVideoPoint = new System.Windows.Forms.Button();
            this.btnPickCloseVideoPoint = new System.Windows.Forms.Button();
            this.textBoxCloseVideoPoint = new System.Windows.Forms.TextBox();
            this.labelCloseVideoPoint = new System.Windows.Forms.Label();
            this.btnClearNextVideoPoint = new System.Windows.Forms.Button();
            this.btnPickNextVideoPoint = new System.Windows.Forms.Button();
            this.textBoxNextVideoPoint = new System.Windows.Forms.TextBox();
            this.labelNextVideoPoint = new System.Windows.Forms.Label();
            this.btnClearCloseTipsPoint = new System.Windows.Forms.Button();
            this.btnPickCloseTipsPoint = new System.Windows.Forms.Button();
            this.textBoxCloseTipsPoint = new System.Windows.Forms.TextBox();
            this.labelCloseTipsPoint = new System.Windows.Forms.Label();
            this.btnClearCloseQuestionPoint = new System.Windows.Forms.Button();
            this.btnPickCloseQuestionPoint = new System.Windows.Forms.Button();
            this.textBoxCloseQuestionPoint = new System.Windows.Forms.TextBox();
            this.labelCloseQuestionPoint = new System.Windows.Forms.Label();
            this.btnClearBlankPoint = new System.Windows.Forms.Button();
            this.btnPickBlankPoint = new System.Windows.Forms.Button();
            this.textBoxBlankPoint = new System.Windows.Forms.TextBox();
            this.labelBlankPoint = new System.Windows.Forms.Label();
            this.tabLog = new System.Windows.Forms.TabPage();
            this.textBoxLogText = new System.Windows.Forms.TextBox();
            this.panelLogToolbar = new System.Windows.Forms.Panel();
            this.labelLogHint = new System.Windows.Forms.Label();
            this.checkBoxAutoScroll = new System.Windows.Forms.CheckBox();
            this.btnClearLog = new System.Windows.Forms.Button();
            this.tabHelp = new System.Windows.Forms.TabPage();
            this.textBoxHelp = new System.Windows.Forms.TextBox();
            this.panelHeader.SuspendLayout();
            this.statusStrip.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).BeginInit();
            this.splitMain.Panel1.SuspendLayout();
            this.splitMain.Panel2.SuspendLayout();
            this.splitMain.SuspendLayout();
            this.groupConfigs.SuspendLayout();
            this.panelListActions.SuspendLayout();
            this.tableLayoutPanelListActions.SuspendLayout();
            this.panelFilter.SuspendLayout();
            this.tabMain.SuspendLayout();
            this.tabConfig.SuspendLayout();
            this.groupRegions.SuspendLayout();
            this.groupOcr.SuspendLayout();
            this.groupBasic.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numericVideoCount)).BeginInit();
            this.tabCoordinates.SuspendLayout();
            this.groupPoints.SuspendLayout();
            this.tabLog.SuspendLayout();
            this.panelLogToolbar.SuspendLayout();
            this.tabHelp.SuspendLayout();
            this.SuspendLayout();
            // 
            // panelHeader
            // 
            this.panelHeader.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(41)))), ((int)(((byte)(55)))));
            this.panelHeader.Controls.Add(this.btnToggleRun);
            this.panelHeader.Controls.Add(this.labelRunState);
            this.panelHeader.Controls.Add(this.labelSubtitle);
            this.panelHeader.Controls.Add(this.labelTitle);
            this.panelHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelHeader.Location = new System.Drawing.Point(0, 0);
            this.panelHeader.Margin = new System.Windows.Forms.Padding(4);
            this.panelHeader.Name = "panelHeader";
            this.panelHeader.Size = new System.Drawing.Size(1920, 114);
            this.panelHeader.TabIndex = 0;
            // 
            // btnToggleRun
            // 
            this.btnToggleRun.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnToggleRun.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(22)))), ((int)(((byte)(163)))), ((int)(((byte)(74)))));
            this.btnToggleRun.FlatAppearance.BorderSize = 0;
            this.btnToggleRun.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(21)))), ((int)(((byte)(128)))), ((int)(((byte)(61)))));
            this.btnToggleRun.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnToggleRun.Font = new System.Drawing.Font("Microsoft YaHei UI", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.btnToggleRun.ForeColor = System.Drawing.Color.White;
            this.btnToggleRun.Location = new System.Drawing.Point(1686, 27);
            this.btnToggleRun.Margin = new System.Windows.Forms.Padding(4);
            this.btnToggleRun.Name = "btnToggleRun";
            this.btnToggleRun.Size = new System.Drawing.Size(198, 60);
            this.btnToggleRun.TabIndex = 3;
            this.btnToggleRun.Text = "开始";
            this.btnToggleRun.UseVisualStyleBackColor = false;
            this.btnToggleRun.Click += new System.EventHandler(this.BtnToggleRun_Click);
            // 
            // labelRunState
            // 
            this.labelRunState.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.labelRunState.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(248)))), ((int)(((byte)(113)))), ((int)(((byte)(113)))));
            this.labelRunState.Location = new System.Drawing.Point(1437, 42);
            this.labelRunState.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.labelRunState.Name = "labelRunState";
            this.labelRunState.Size = new System.Drawing.Size(225, 36);
            this.labelRunState.TabIndex = 2;
            this.labelRunState.Text = "监视器已停止";
            this.labelRunState.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // labelSubtitle
            // 
            this.labelSubtitle.AutoSize = true;
            this.labelSubtitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(148)))), ((int)(((byte)(163)))), ((int)(((byte)(184)))));
            this.labelSubtitle.Location = new System.Drawing.Point(40, 70);
            this.labelSubtitle.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.labelSubtitle.Name = "labelSubtitle";
            this.labelSubtitle.Size = new System.Drawing.Size(226, 24);
            this.labelSubtitle.TabIndex = 1;
            this.labelSubtitle.Text = "配置管理与自动答题控制台";
            // 
            // labelTitle
            // 
            this.labelTitle.AutoSize = true;
            this.labelTitle.Font = new System.Drawing.Font("Microsoft YaHei UI", 18F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.labelTitle.ForeColor = System.Drawing.Color.White;
            this.labelTitle.Location = new System.Drawing.Point(36, 18);
            this.labelTitle.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.labelTitle.Name = "labelTitle";
            this.labelTitle.Size = new System.Drawing.Size(200, 47);
            this.labelTitle.TabIndex = 0;
            this.labelTitle.Text = "全自动网课";
            // 
            // statusStrip
            // 
            this.statusStrip.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(229)))), ((int)(((byte)(231)))), ((int)(((byte)(235)))));
            this.statusStrip.ImageScalingSize = new System.Drawing.Size(24, 24);
            this.statusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.toolStripStatusLabelState,
            this.toolStripStatusLabelSpring,
            this.toolStripStatusLabelConfig});
            this.statusStrip.Location = new System.Drawing.Point(0, 929);
            this.statusStrip.Name = "statusStrip";
            this.statusStrip.Padding = new System.Windows.Forms.Padding(2, 0, 21, 0);
            this.statusStrip.Size = new System.Drawing.Size(1920, 31);
            this.statusStrip.SizingGrip = false;
            this.statusStrip.TabIndex = 2;
            // 
            // toolStripStatusLabelState
            // 
            this.toolStripStatusLabelState.Name = "toolStripStatusLabelState";
            this.toolStripStatusLabelState.Size = new System.Drawing.Size(46, 24);
            this.toolStripStatusLabelState.Text = "就绪";
            // 
            // toolStripStatusLabelSpring
            // 
            this.toolStripStatusLabelSpring.Name = "toolStripStatusLabelSpring";
            this.toolStripStatusLabelSpring.Size = new System.Drawing.Size(1697, 24);
            this.toolStripStatusLabelSpring.Spring = true;
            // 
            // toolStripStatusLabelConfig
            // 
            this.toolStripStatusLabelConfig.Name = "toolStripStatusLabelConfig";
            this.toolStripStatusLabelConfig.Size = new System.Drawing.Size(154, 24);
            this.toolStripStatusLabelConfig.Text = "当前配置：未命名";
            // 
            // splitMain
            // 
            this.splitMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.splitMain.FixedPanel = System.Windows.Forms.FixedPanel.Panel1;
            this.splitMain.Location = new System.Drawing.Point(0, 114);
            this.splitMain.Margin = new System.Windows.Forms.Padding(4);
            this.splitMain.Name = "splitMain";
            // 
            // splitMain.Panel1
            // 
            this.splitMain.Panel1.Controls.Add(this.groupConfigs);
            this.splitMain.Panel1.Padding = new System.Windows.Forms.Padding(18);
            // 
            // splitMain.Panel2
            // 
            this.splitMain.Panel2.Controls.Add(this.tabMain);
            this.splitMain.Panel2.Padding = new System.Windows.Forms.Padding(0, 18, 18, 18);
            this.splitMain.Size = new System.Drawing.Size(1920, 815);
            this.splitMain.SplitterDistance = 380;
            this.splitMain.SplitterWidth = 9;
            this.splitMain.TabIndex = 1;
            // 
            // groupConfigs
            // 
            this.groupConfigs.Controls.Add(this.listViewConfigs);
            this.groupConfigs.Controls.Add(this.panelListActions);
            this.groupConfigs.Controls.Add(this.panelFilter);
            this.groupConfigs.Dock = System.Windows.Forms.DockStyle.Fill;
            this.groupConfigs.Location = new System.Drawing.Point(18, 18);
            this.groupConfigs.Margin = new System.Windows.Forms.Padding(4);
            this.groupConfigs.Name = "groupConfigs";
            this.groupConfigs.Padding = new System.Windows.Forms.Padding(15);
            this.groupConfigs.Size = new System.Drawing.Size(344, 779);
            this.groupConfigs.TabIndex = 0;
            this.groupConfigs.TabStop = false;
            this.groupConfigs.Text = "配置库";
            // 
            // listViewConfigs
            // 
            this.listViewConfigs.BackColor = System.Drawing.Color.White;
            this.listViewConfigs.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.listViewConfigs.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.columnName,
            this.columnResolution,
            this.columnCourse});
            this.listViewConfigs.Dock = System.Windows.Forms.DockStyle.Fill;
            this.listViewConfigs.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.listViewConfigs.FullRowSelect = true;
            this.listViewConfigs.HeaderStyle = System.Windows.Forms.ColumnHeaderStyle.Nonclickable;
            this.listViewConfigs.HideSelection = false;
            this.listViewConfigs.Location = new System.Drawing.Point(15, 228);
            this.listViewConfigs.Margin = new System.Windows.Forms.Padding(4);
            this.listViewConfigs.MultiSelect = false;
            this.listViewConfigs.Name = "listViewConfigs";
            this.listViewConfigs.ShowItemToolTips = true;
            this.listViewConfigs.Size = new System.Drawing.Size(314, 458);
            this.listViewConfigs.TabIndex = 2;
            this.listViewConfigs.UseCompatibleStateImageBehavior = false;
            this.listViewConfigs.View = System.Windows.Forms.View.Details;
            this.listViewConfigs.SelectedIndexChanged += new System.EventHandler(this.ListViewConfigs_SelectedIndexChanged);
            // 
            // columnName
            // 
            this.columnName.Text = "配置名称";
            this.columnName.Width = 136;
            // 
            // columnResolution
            // 
            this.columnResolution.Text = "分辨率";
            this.columnResolution.Width = 88;
            // 
            // columnCourse
            // 
            this.columnCourse.Text = "课程类型";
            this.columnCourse.Width = 110;
            // 
            // panelListActions
            // 
            this.panelListActions.BackColor = System.Drawing.Color.White;
            this.panelListActions.Controls.Add(this.tableLayoutPanelListActions);
            this.panelListActions.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.panelListActions.Location = new System.Drawing.Point(15, 686);
            this.panelListActions.Margin = new System.Windows.Forms.Padding(4);
            this.panelListActions.Name = "panelListActions";
            this.panelListActions.Size = new System.Drawing.Size(314, 78);
            this.panelListActions.TabIndex = 1;
            // 
            // tableLayoutPanelListActions
            // 
            this.tableLayoutPanelListActions.ColumnCount = 4;
            this.tableLayoutPanelListActions.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tableLayoutPanelListActions.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tableLayoutPanelListActions.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tableLayoutPanelListActions.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tableLayoutPanelListActions.Controls.Add(this.btnNew, 0, 0);
            this.tableLayoutPanelListActions.Controls.Add(this.btnSave, 1, 0);
            this.tableLayoutPanelListActions.Controls.Add(this.btnCopy, 2, 0);
            this.tableLayoutPanelListActions.Controls.Add(this.btnDelete, 3, 0);
            this.tableLayoutPanelListActions.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tableLayoutPanelListActions.Location = new System.Drawing.Point(0, 0);
            this.tableLayoutPanelListActions.Margin = new System.Windows.Forms.Padding(4);
            this.tableLayoutPanelListActions.Name = "tableLayoutPanelListActions";
            this.tableLayoutPanelListActions.Padding = new System.Windows.Forms.Padding(3);
            this.tableLayoutPanelListActions.RowCount = 1;
            this.tableLayoutPanelListActions.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableLayoutPanelListActions.Size = new System.Drawing.Size(314, 78);
            this.tableLayoutPanelListActions.TabIndex = 0;
            // 
            // btnNew
            // 
            this.btnNew.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnNew.Location = new System.Drawing.Point(7, 7);
            this.btnNew.Margin = new System.Windows.Forms.Padding(4);
            this.btnNew.Name = "btnNew";
            this.btnNew.Size = new System.Drawing.Size(69, 64);
            this.btnNew.TabIndex = 0;
            this.btnNew.Text = "新建";
            this.btnNew.UseVisualStyleBackColor = true;
            this.btnNew.Click += new System.EventHandler(this.BtnNew_Click);
            // 
            // btnSave
            // 
            this.btnSave.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnSave.Location = new System.Drawing.Point(84, 7);
            this.btnSave.Margin = new System.Windows.Forms.Padding(4);
            this.btnSave.Name = "btnSave";
            this.btnSave.Size = new System.Drawing.Size(69, 64);
            this.btnSave.TabIndex = 1;
            this.btnSave.Text = "保存";
            this.btnSave.UseVisualStyleBackColor = true;
            this.btnSave.Click += new System.EventHandler(this.BtnSave_Click);
            // 
            // btnCopy
            // 
            this.btnCopy.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnCopy.Location = new System.Drawing.Point(161, 7);
            this.btnCopy.Margin = new System.Windows.Forms.Padding(4);
            this.btnCopy.Name = "btnCopy";
            this.btnCopy.Size = new System.Drawing.Size(69, 64);
            this.btnCopy.TabIndex = 2;
            this.btnCopy.Text = "复制";
            this.btnCopy.UseVisualStyleBackColor = true;
            this.btnCopy.Click += new System.EventHandler(this.BtnCopy_Click);
            // 
            // btnDelete
            // 
            this.btnDelete.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnDelete.Location = new System.Drawing.Point(238, 7);
            this.btnDelete.Margin = new System.Windows.Forms.Padding(4);
            this.btnDelete.Name = "btnDelete";
            this.btnDelete.Size = new System.Drawing.Size(69, 64);
            this.btnDelete.TabIndex = 3;
            this.btnDelete.Text = "删除";
            this.btnDelete.UseVisualStyleBackColor = true;
            this.btnDelete.Click += new System.EventHandler(this.BtnDelete_Click);
            // 
            // panelFilter
            // 
            this.panelFilter.BackColor = System.Drawing.Color.White;
            this.panelFilter.Controls.Add(this.btnFilterReset);
            this.panelFilter.Controls.Add(this.comboFilterCourse);
            this.panelFilter.Controls.Add(this.labelFilterCourse);
            this.panelFilter.Controls.Add(this.comboFilterResolution);
            this.panelFilter.Controls.Add(this.labelFilterResolution);
            this.panelFilter.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelFilter.Location = new System.Drawing.Point(15, 38);
            this.panelFilter.Margin = new System.Windows.Forms.Padding(4);
            this.panelFilter.Name = "panelFilter";
            this.panelFilter.Size = new System.Drawing.Size(314, 190);
            this.panelFilter.TabIndex = 0;
            // 
            // btnFilterReset
            // 
            this.btnFilterReset.Location = new System.Drawing.Point(141, 136);
            this.btnFilterReset.Margin = new System.Windows.Forms.Padding(4);
            this.btnFilterReset.Name = "btnFilterReset";
            this.btnFilterReset.Size = new System.Drawing.Size(165, 42);
            this.btnFilterReset.TabIndex = 4;
            this.btnFilterReset.Text = "重置筛选";
            this.btnFilterReset.UseVisualStyleBackColor = true;
            this.btnFilterReset.Click += new System.EventHandler(this.BtnFilterReset_Click);
            // 
            // comboFilterCourse
            // 
            this.comboFilterCourse.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboFilterCourse.FormattingEnabled = true;
            this.comboFilterCourse.Location = new System.Drawing.Point(141, 82);
            this.comboFilterCourse.Margin = new System.Windows.Forms.Padding(4);
            this.comboFilterCourse.Name = "comboFilterCourse";
            this.comboFilterCourse.Size = new System.Drawing.Size(346, 32);
            this.comboFilterCourse.TabIndex = 3;
            this.comboFilterCourse.SelectedIndexChanged += new System.EventHandler(this.Filter_Changed);
            // 
            // labelFilterCourse
            // 
            this.labelFilterCourse.AutoSize = true;
            this.labelFilterCourse.Location = new System.Drawing.Point(15, 88);
            this.labelFilterCourse.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.labelFilterCourse.Name = "labelFilterCourse";
            this.labelFilterCourse.Size = new System.Drawing.Size(82, 24);
            this.labelFilterCourse.TabIndex = 2;
            this.labelFilterCourse.Text = "课程类型";
            // 
            // comboFilterResolution
            // 
            this.comboFilterResolution.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboFilterResolution.FormattingEnabled = true;
            this.comboFilterResolution.Location = new System.Drawing.Point(141, 30);
            this.comboFilterResolution.Margin = new System.Windows.Forms.Padding(4);
            this.comboFilterResolution.Name = "comboFilterResolution";
            this.comboFilterResolution.Size = new System.Drawing.Size(346, 32);
            this.comboFilterResolution.TabIndex = 1;
            this.comboFilterResolution.SelectedIndexChanged += new System.EventHandler(this.Filter_Changed);
            // 
            // labelFilterResolution
            // 
            this.labelFilterResolution.AutoSize = true;
            this.labelFilterResolution.Location = new System.Drawing.Point(15, 36);
            this.labelFilterResolution.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.labelFilterResolution.Name = "labelFilterResolution";
            this.labelFilterResolution.Size = new System.Drawing.Size(100, 24);
            this.labelFilterResolution.TabIndex = 0;
            this.labelFilterResolution.Text = "屏幕分辨率";
            // 
            // tabMain
            // 
            this.tabMain.Controls.Add(this.tabConfig);
            this.tabMain.Controls.Add(this.tabCoordinates);
            this.tabMain.Controls.Add(this.tabLog);
            this.tabMain.Controls.Add(this.tabHelp);
            this.tabMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabMain.Location = new System.Drawing.Point(0, 18);
            this.tabMain.Margin = new System.Windows.Forms.Padding(4);
            this.tabMain.Name = "tabMain";
            this.tabMain.SelectedIndex = 0;
            this.tabMain.Size = new System.Drawing.Size(1513, 779);
            this.tabMain.TabIndex = 0;
            // 
            // tabConfig
            // 
            this.tabConfig.AutoScroll = true;
            this.tabConfig.BackColor = System.Drawing.Color.White;
            this.tabConfig.Controls.Add(this.groupRegions);
            this.tabConfig.Controls.Add(this.groupOcr);
            this.tabConfig.Controls.Add(this.groupBasic);
            this.tabConfig.Location = new System.Drawing.Point(4, 33);
            this.tabConfig.Margin = new System.Windows.Forms.Padding(4);
            this.tabConfig.Name = "tabConfig";
            this.tabConfig.Padding = new System.Windows.Forms.Padding(4);
            this.tabConfig.Size = new System.Drawing.Size(1505, 742);
            this.tabConfig.TabIndex = 0;
            this.tabConfig.Text = "基本配置";
            // 
            // groupRegions
            // 
            this.groupRegions.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.groupRegions.Controls.Add(this.btnClearOptionRegion);
            this.groupRegions.Controls.Add(this.btnPickOptionRegion);
            this.groupRegions.Controls.Add(this.textBoxOptionRegion);
            this.groupRegions.Controls.Add(this.labelOptionRegion);
            this.groupRegions.Controls.Add(this.btnClearQuestionRegion);
            this.groupRegions.Controls.Add(this.btnPickQuestionRegion);
            this.groupRegions.Controls.Add(this.textBoxQuestionRegion);
            this.groupRegions.Controls.Add(this.labelQuestionRegion);
            this.groupRegions.Controls.Add(this.btnRemoveEndRegion);
            this.groupRegions.Controls.Add(this.btnClearEndRegion);
            this.groupRegions.Controls.Add(this.btnPickEndRegion);
            this.groupRegions.Controls.Add(this.listBoxEndRegions);
            this.groupRegions.Controls.Add(this.labelEndRegion);
            this.groupRegions.Location = new System.Drawing.Point(24, 381);
            this.groupRegions.Margin = new System.Windows.Forms.Padding(4);
            this.groupRegions.Name = "groupRegions";
            this.groupRegions.Padding = new System.Windows.Forms.Padding(4);
            this.groupRegions.Size = new System.Drawing.Size(1462, 330);
            this.groupRegions.TabIndex = 2;
            this.groupRegions.TabStop = false;
            this.groupRegions.Text = "屏幕区域（左上角 → 右下角）";
            // 
            // btnClearOptionRegion
            // 
            this.btnClearOptionRegion.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnClearOptionRegion.Location = new System.Drawing.Point(1282, 261);
            this.btnClearOptionRegion.Margin = new System.Windows.Forms.Padding(4);
            this.btnClearOptionRegion.Name = "btnClearOptionRegion";
            this.btnClearOptionRegion.Size = new System.Drawing.Size(144, 45);
            this.btnClearOptionRegion.TabIndex = 11;
            this.btnClearOptionRegion.Text = "清除";
            this.btnClearOptionRegion.UseVisualStyleBackColor = true;
            this.btnClearOptionRegion.Click += new System.EventHandler(this.BtnClearOptionRegion_Click);
            // 
            // btnPickOptionRegion
            // 
            this.btnPickOptionRegion.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnPickOptionRegion.Location = new System.Drawing.Point(1069, 261);
            this.btnPickOptionRegion.Margin = new System.Windows.Forms.Padding(4);
            this.btnPickOptionRegion.Name = "btnPickOptionRegion";
            this.btnPickOptionRegion.Size = new System.Drawing.Size(195, 45);
            this.btnPickOptionRegion.TabIndex = 10;
            this.btnPickOptionRegion.Text = "选择区域";
            this.btnPickOptionRegion.UseVisualStyleBackColor = true;
            this.btnPickOptionRegion.Click += new System.EventHandler(this.BtnPickOptionRegion_Click);
            // 
            // textBoxOptionRegion
            // 
            this.textBoxOptionRegion.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.textBoxOptionRegion.BackColor = System.Drawing.Color.White;
            this.textBoxOptionRegion.Location = new System.Drawing.Point(198, 264);
            this.textBoxOptionRegion.Margin = new System.Windows.Forms.Padding(4);
            this.textBoxOptionRegion.Name = "textBoxOptionRegion";
            this.textBoxOptionRegion.ReadOnly = true;
            this.textBoxOptionRegion.Size = new System.Drawing.Size(848, 30);
            this.textBoxOptionRegion.TabIndex = 9;
            this.textBoxOptionRegion.TabStop = false;
            // 
            // labelOptionRegion
            // 
            this.labelOptionRegion.AutoSize = true;
            this.labelOptionRegion.Location = new System.Drawing.Point(24, 267);
            this.labelOptionRegion.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.labelOptionRegion.Name = "labelOptionRegion";
            this.labelOptionRegion.Size = new System.Drawing.Size(82, 24);
            this.labelOptionRegion.TabIndex = 8;
            this.labelOptionRegion.Text = "选项区域";
            // 
            // btnClearQuestionRegion
            // 
            this.btnClearQuestionRegion.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnClearQuestionRegion.Location = new System.Drawing.Point(1282, 204);
            this.btnClearQuestionRegion.Margin = new System.Windows.Forms.Padding(4);
            this.btnClearQuestionRegion.Name = "btnClearQuestionRegion";
            this.btnClearQuestionRegion.Size = new System.Drawing.Size(144, 45);
            this.btnClearQuestionRegion.TabIndex = 7;
            this.btnClearQuestionRegion.Text = "清除";
            this.btnClearQuestionRegion.UseVisualStyleBackColor = true;
            this.btnClearQuestionRegion.Click += new System.EventHandler(this.BtnClearQuestionRegion_Click);
            // 
            // btnPickQuestionRegion
            // 
            this.btnPickQuestionRegion.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnPickQuestionRegion.Location = new System.Drawing.Point(1069, 204);
            this.btnPickQuestionRegion.Margin = new System.Windows.Forms.Padding(4);
            this.btnPickQuestionRegion.Name = "btnPickQuestionRegion";
            this.btnPickQuestionRegion.Size = new System.Drawing.Size(195, 45);
            this.btnPickQuestionRegion.TabIndex = 6;
            this.btnPickQuestionRegion.Text = "选择区域";
            this.btnPickQuestionRegion.UseVisualStyleBackColor = true;
            this.btnPickQuestionRegion.Click += new System.EventHandler(this.BtnPickQuestionRegion_Click);
            // 
            // textBoxQuestionRegion
            // 
            this.textBoxQuestionRegion.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.textBoxQuestionRegion.BackColor = System.Drawing.Color.White;
            this.textBoxQuestionRegion.Location = new System.Drawing.Point(198, 207);
            this.textBoxQuestionRegion.Margin = new System.Windows.Forms.Padding(4);
            this.textBoxQuestionRegion.Name = "textBoxQuestionRegion";
            this.textBoxQuestionRegion.ReadOnly = true;
            this.textBoxQuestionRegion.Size = new System.Drawing.Size(848, 30);
            this.textBoxQuestionRegion.TabIndex = 5;
            this.textBoxQuestionRegion.TabStop = false;
            // 
            // labelQuestionRegion
            // 
            this.labelQuestionRegion.AutoSize = true;
            this.labelQuestionRegion.Location = new System.Drawing.Point(24, 210);
            this.labelQuestionRegion.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.labelQuestionRegion.Name = "labelQuestionRegion";
            this.labelQuestionRegion.Size = new System.Drawing.Size(118, 24);
            this.labelQuestionRegion.TabIndex = 4;
            this.labelQuestionRegion.Text = "答题窗口区域";
            // 
            // btnClearEndRegion
            // 
            this.btnClearEndRegion.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnClearEndRegion.Location = new System.Drawing.Point(1282, 36);
            this.btnClearEndRegion.Margin = new System.Windows.Forms.Padding(4);
            this.btnClearEndRegion.Name = "btnClearEndRegion";
            this.btnClearEndRegion.Size = new System.Drawing.Size(144, 45);
            this.btnClearEndRegion.TabIndex = 3;
            this.btnClearEndRegion.Text = "清空";
            this.btnClearEndRegion.UseVisualStyleBackColor = true;
            this.btnClearEndRegion.Click += new System.EventHandler(this.BtnClearEndRegion_Click);
            // 
            // btnPickEndRegion
            // 
            this.btnPickEndRegion.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnPickEndRegion.Location = new System.Drawing.Point(1069, 36);
            this.btnPickEndRegion.Margin = new System.Windows.Forms.Padding(4);
            this.btnPickEndRegion.Name = "btnPickEndRegion";
            this.btnPickEndRegion.Size = new System.Drawing.Size(195, 45);
            this.btnPickEndRegion.TabIndex = 2;
            this.btnPickEndRegion.Text = "添加区域";
            this.btnPickEndRegion.UseVisualStyleBackColor = true;
            this.btnPickEndRegion.Click += new System.EventHandler(this.BtnPickEndRegion_Click);
            // 
            // btnRemoveEndRegion
            // 
            this.btnRemoveEndRegion.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnRemoveEndRegion.Location = new System.Drawing.Point(1282, 93);
            this.btnRemoveEndRegion.Margin = new System.Windows.Forms.Padding(4);
            this.btnRemoveEndRegion.Name = "btnRemoveEndRegion";
            this.btnRemoveEndRegion.Size = new System.Drawing.Size(144, 45);
            this.btnRemoveEndRegion.TabIndex = 12;
            this.btnRemoveEndRegion.Text = "删除选中";
            this.btnRemoveEndRegion.UseVisualStyleBackColor = true;
            this.btnRemoveEndRegion.Click += new System.EventHandler(this.BtnRemoveEndRegion_Click);
            // 
            // listBoxEndRegions
            // 
            this.listBoxEndRegions.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.listBoxEndRegions.BackColor = System.Drawing.Color.White;
            this.listBoxEndRegions.HorizontalScrollbar = true;
            this.listBoxEndRegions.IntegralHeight = false;
            this.listBoxEndRegions.Location = new System.Drawing.Point(198, 36);
            this.listBoxEndRegions.Margin = new System.Windows.Forms.Padding(4);
            this.listBoxEndRegions.Name = "listBoxEndRegions";
            this.listBoxEndRegions.Size = new System.Drawing.Size(848, 120);
            this.listBoxEndRegions.TabIndex = 1;
            // 
            // labelEndRegion
            // 
            this.labelEndRegion.AutoSize = true;
            this.labelEndRegion.Location = new System.Drawing.Point(24, 44);
            this.labelEndRegion.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.labelEndRegion.Name = "labelEndRegion";
            this.labelEndRegion.Size = new System.Drawing.Size(100, 24);
            this.labelEndRegion.TabIndex = 0;
            this.labelEndRegion.Text = "结束语区域";
            // 
            // groupOcr
            // 
            this.groupOcr.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.groupOcr.Controls.Add(this.btnBrowseUmi);
            this.groupOcr.Controls.Add(this.textBoxUmiPath);
            this.groupOcr.Controls.Add(this.labelUmiPath);
            this.groupOcr.Controls.Add(this.comboOcrEngine);
            this.groupOcr.Controls.Add(this.labelOcrEngine);
            this.groupOcr.Location = new System.Drawing.Point(24, 210);
            this.groupOcr.Margin = new System.Windows.Forms.Padding(4);
            this.groupOcr.Name = "groupOcr";
            this.groupOcr.Padding = new System.Windows.Forms.Padding(4);
            this.groupOcr.Size = new System.Drawing.Size(1462, 159);
            this.groupOcr.TabIndex = 1;
            this.groupOcr.TabStop = false;
            this.groupOcr.Text = "OCR 识别引擎";
            // 
            // btnBrowseUmi
            // 
            this.btnBrowseUmi.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnBrowseUmi.Location = new System.Drawing.Point(1246, 98);
            this.btnBrowseUmi.Margin = new System.Windows.Forms.Padding(4);
            this.btnBrowseUmi.Name = "btnBrowseUmi";
            this.btnBrowseUmi.Size = new System.Drawing.Size(180, 45);
            this.btnBrowseUmi.TabIndex = 4;
            this.btnBrowseUmi.Text = "浏览...";
            this.btnBrowseUmi.UseVisualStyleBackColor = true;
            this.btnBrowseUmi.Click += new System.EventHandler(this.BtnBrowseUmi_Click);
            // 
            // textBoxUmiPath
            // 
            this.textBoxUmiPath.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.textBoxUmiPath.BackColor = System.Drawing.Color.White;
            this.textBoxUmiPath.Location = new System.Drawing.Point(150, 100);
            this.textBoxUmiPath.Margin = new System.Windows.Forms.Padding(4);
            this.textBoxUmiPath.Name = "textBoxUmiPath";
            this.textBoxUmiPath.ReadOnly = true;
            this.textBoxUmiPath.Size = new System.Drawing.Size(1073, 30);
            this.textBoxUmiPath.TabIndex = 3;
            this.textBoxUmiPath.TabStop = false;
            this.textBoxUmiPath.TextChanged += new System.EventHandler(this.Editor_Changed);
            // 
            // labelUmiPath
            // 
            this.labelUmiPath.AutoSize = true;
            this.labelUmiPath.Location = new System.Drawing.Point(9, 103);
            this.labelUmiPath.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.labelUmiPath.Name = "labelUmiPath";
            this.labelUmiPath.Size = new System.Drawing.Size(133, 24);
            this.labelUmiPath.TabIndex = 2;
            this.labelUmiPath.Text = "Umi-OCR 程序";
            // 
            // comboOcrEngine
            // 
            this.comboOcrEngine.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboOcrEngine.FormattingEnabled = true;
            this.comboOcrEngine.Location = new System.Drawing.Point(150, 40);
            this.comboOcrEngine.Margin = new System.Windows.Forms.Padding(4);
            this.comboOcrEngine.Name = "comboOcrEngine";
            this.comboOcrEngine.Size = new System.Drawing.Size(388, 32);
            this.comboOcrEngine.TabIndex = 1;
            this.comboOcrEngine.SelectedIndexChanged += new System.EventHandler(this.Editor_Changed);
            // 
            // labelOcrEngine
            // 
            this.labelOcrEngine.AutoSize = true;
            this.labelOcrEngine.Location = new System.Drawing.Point(24, 46);
            this.labelOcrEngine.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.labelOcrEngine.Name = "labelOcrEngine";
            this.labelOcrEngine.Size = new System.Drawing.Size(82, 24);
            this.labelOcrEngine.TabIndex = 0;
            this.labelOcrEngine.Text = "识别方式";
            // 
            // groupBasic
            // 
            this.groupBasic.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.groupBasic.Controls.Add(this.numericVideoCount);
            this.groupBasic.Controls.Add(this.labelVideoCount);
            this.groupBasic.Controls.Add(this.comboCourseType);
            this.groupBasic.Controls.Add(this.labelCourse);
            this.groupBasic.Controls.Add(this.comboResolution);
            this.groupBasic.Controls.Add(this.labelResolution);
            this.groupBasic.Controls.Add(this.textBoxName);
            this.groupBasic.Controls.Add(this.labelName);
            this.groupBasic.Location = new System.Drawing.Point(24, 21);
            this.groupBasic.Margin = new System.Windows.Forms.Padding(4);
            this.groupBasic.Name = "groupBasic";
            this.groupBasic.Padding = new System.Windows.Forms.Padding(4);
            this.groupBasic.Size = new System.Drawing.Size(1462, 177);
            this.groupBasic.TabIndex = 0;
            this.groupBasic.TabStop = false;
            this.groupBasic.Text = "基本信息";
            // 
            // numericVideoCount
            // 
            this.numericVideoCount.Location = new System.Drawing.Point(705, 100);
            this.numericVideoCount.Margin = new System.Windows.Forms.Padding(4);
            this.numericVideoCount.Maximum = new decimal(new int[] {
            999999,
            0,
            0,
            0});
            this.numericVideoCount.Name = "numericVideoCount";
            this.numericVideoCount.Size = new System.Drawing.Size(180, 30);
            this.numericVideoCount.TabIndex = 7;
            this.numericVideoCount.Value = new decimal(new int[] {
            100,
            0,
            0,
            0});
            this.numericVideoCount.ValueChanged += new System.EventHandler(this.Editor_Changed);
            // 
            // labelVideoCount
            // 
            this.labelVideoCount.AutoSize = true;
            this.labelVideoCount.Location = new System.Drawing.Point(585, 106);
            this.labelVideoCount.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.labelVideoCount.Name = "labelVideoCount";
            this.labelVideoCount.Size = new System.Drawing.Size(100, 24);
            this.labelVideoCount.TabIndex = 6;
            this.labelVideoCount.Text = "剩余视频数";
            // 
            // comboCourseType
            // 
            this.comboCourseType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboCourseType.FormattingEnabled = true;
            this.comboCourseType.Location = new System.Drawing.Point(150, 100);
            this.comboCourseType.Margin = new System.Windows.Forms.Padding(4);
            this.comboCourseType.Name = "comboCourseType";
            this.comboCourseType.Size = new System.Drawing.Size(388, 32);
            this.comboCourseType.TabIndex = 5;
            this.comboCourseType.SelectedIndexChanged += new System.EventHandler(this.Editor_Changed);
            // 
            // labelCourse
            // 
            this.labelCourse.AutoSize = true;
            this.labelCourse.Location = new System.Drawing.Point(24, 106);
            this.labelCourse.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.labelCourse.Name = "labelCourse";
            this.labelCourse.Size = new System.Drawing.Size(82, 24);
            this.labelCourse.TabIndex = 4;
            this.labelCourse.Text = "课程类型";
            // 
            // comboResolution
            // 
            this.comboResolution.FormattingEnabled = true;
            this.comboResolution.Location = new System.Drawing.Point(678, 40);
            this.comboResolution.Margin = new System.Windows.Forms.Padding(4);
            this.comboResolution.Name = "comboResolution";
            this.comboResolution.Size = new System.Drawing.Size(283, 32);
            this.comboResolution.TabIndex = 3;
            this.comboResolution.TextChanged += new System.EventHandler(this.Editor_Changed);
            // 
            // labelResolution
            // 
            this.labelResolution.AutoSize = true;
            this.labelResolution.Location = new System.Drawing.Point(585, 46);
            this.labelResolution.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.labelResolution.Name = "labelResolution";
            this.labelResolution.Size = new System.Drawing.Size(64, 24);
            this.labelResolution.TabIndex = 2;
            this.labelResolution.Text = "分辨率";
            // 
            // textBoxName
            // 
            this.textBoxName.Location = new System.Drawing.Point(150, 40);
            this.textBoxName.Margin = new System.Windows.Forms.Padding(4);
            this.textBoxName.Name = "textBoxName";
            this.textBoxName.Size = new System.Drawing.Size(388, 30);
            this.textBoxName.TabIndex = 1;
            this.textBoxName.TextChanged += new System.EventHandler(this.Editor_Changed);
            // 
            // labelName
            // 
            this.labelName.AutoSize = true;
            this.labelName.Location = new System.Drawing.Point(24, 46);
            this.labelName.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.labelName.Name = "labelName";
            this.labelName.Size = new System.Drawing.Size(82, 24);
            this.labelName.TabIndex = 0;
            this.labelName.Text = "配置名称";
            // 
            // tabCoordinates
            // 
            this.tabCoordinates.BackColor = System.Drawing.Color.White;
            this.tabCoordinates.Controls.Add(this.labelCoordinatesHint);
            this.tabCoordinates.Controls.Add(this.groupPoints);
            this.tabCoordinates.Location = new System.Drawing.Point(4, 33);
            this.tabCoordinates.Margin = new System.Windows.Forms.Padding(4);
            this.tabCoordinates.Name = "tabCoordinates";
            this.tabCoordinates.Padding = new System.Windows.Forms.Padding(4);
            this.tabCoordinates.Size = new System.Drawing.Size(1505, 742);
            this.tabCoordinates.TabIndex = 1;
            this.tabCoordinates.Text = "坐标设置";
            // 
            // labelCoordinatesHint
            // 
            this.labelCoordinatesHint.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.labelCoordinatesHint.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(107)))), ((int)(((byte)(114)))), ((int)(((byte)(128)))));
            this.labelCoordinatesHint.Location = new System.Drawing.Point(24, 405);
            this.labelCoordinatesHint.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.labelCoordinatesHint.Name = "labelCoordinatesHint";
            this.labelCoordinatesHint.Size = new System.Drawing.Size(1260, 66);
            this.labelCoordinatesHint.TabIndex = 1;
            this.labelCoordinatesHint.Text = "提示：先让答题窗口或视频窗口保持可见，再点击“获取坐标”。主窗口会最小化并在屏幕顶部显示 3 秒倒计时，倒计时结束后自动记录鼠标所在位置。";
            this.labelCoordinatesHint.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // groupPoints
            // 
            this.groupPoints.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.groupPoints.Controls.Add(this.btnClearCloseVideoPoint);
            this.groupPoints.Controls.Add(this.btnPickCloseVideoPoint);
            this.groupPoints.Controls.Add(this.textBoxCloseVideoPoint);
            this.groupPoints.Controls.Add(this.labelCloseVideoPoint);
            this.groupPoints.Controls.Add(this.btnClearNextVideoPoint);
            this.groupPoints.Controls.Add(this.btnPickNextVideoPoint);
            this.groupPoints.Controls.Add(this.textBoxNextVideoPoint);
            this.groupPoints.Controls.Add(this.labelNextVideoPoint);
            this.groupPoints.Controls.Add(this.btnClearCloseTipsPoint);
            this.groupPoints.Controls.Add(this.btnPickCloseTipsPoint);
            this.groupPoints.Controls.Add(this.textBoxCloseTipsPoint);
            this.groupPoints.Controls.Add(this.labelCloseTipsPoint);
            this.groupPoints.Controls.Add(this.btnClearCloseQuestionPoint);
            this.groupPoints.Controls.Add(this.btnPickCloseQuestionPoint);
            this.groupPoints.Controls.Add(this.textBoxCloseQuestionPoint);
            this.groupPoints.Controls.Add(this.labelCloseQuestionPoint);
            this.groupPoints.Controls.Add(this.btnClearBlankPoint);
            this.groupPoints.Controls.Add(this.btnPickBlankPoint);
            this.groupPoints.Controls.Add(this.textBoxBlankPoint);
            this.groupPoints.Controls.Add(this.labelBlankPoint);
            this.groupPoints.Location = new System.Drawing.Point(24, 24);
            this.groupPoints.Margin = new System.Windows.Forms.Padding(4);
            this.groupPoints.Name = "groupPoints";
            this.groupPoints.Padding = new System.Windows.Forms.Padding(4);
            this.groupPoints.Size = new System.Drawing.Size(1272, 354);
            this.groupPoints.TabIndex = 0;
            this.groupPoints.TabStop = false;
            this.groupPoints.Text = "鼠标坐标（获取时显示 3 秒倒计时）";
            // 
            // btnClearCloseVideoPoint
            // 
            this.btnClearCloseVideoPoint.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnClearCloseVideoPoint.Location = new System.Drawing.Point(1083, 267);
            this.btnClearCloseVideoPoint.Margin = new System.Windows.Forms.Padding(4);
            this.btnClearCloseVideoPoint.Name = "btnClearCloseVideoPoint";
            this.btnClearCloseVideoPoint.Size = new System.Drawing.Size(153, 45);
            this.btnClearCloseVideoPoint.TabIndex = 19;
            this.btnClearCloseVideoPoint.Text = "清除";
            this.btnClearCloseVideoPoint.UseVisualStyleBackColor = true;
            this.btnClearCloseVideoPoint.Click += new System.EventHandler(this.BtnClearCloseVideoPoint_Click);
            // 
            // btnPickCloseVideoPoint
            // 
            this.btnPickCloseVideoPoint.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnPickCloseVideoPoint.Location = new System.Drawing.Point(870, 267);
            this.btnPickCloseVideoPoint.Margin = new System.Windows.Forms.Padding(4);
            this.btnPickCloseVideoPoint.Name = "btnPickCloseVideoPoint";
            this.btnPickCloseVideoPoint.Size = new System.Drawing.Size(195, 45);
            this.btnPickCloseVideoPoint.TabIndex = 18;
            this.btnPickCloseVideoPoint.Text = "获取坐标";
            this.btnPickCloseVideoPoint.UseVisualStyleBackColor = true;
            this.btnPickCloseVideoPoint.Click += new System.EventHandler(this.BtnPickCloseVideoPoint_Click);
            // 
            // textBoxCloseVideoPoint
            // 
            this.textBoxCloseVideoPoint.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.textBoxCloseVideoPoint.BackColor = System.Drawing.Color.White;
            this.textBoxCloseVideoPoint.Location = new System.Drawing.Point(231, 270);
            this.textBoxCloseVideoPoint.Margin = new System.Windows.Forms.Padding(4);
            this.textBoxCloseVideoPoint.Name = "textBoxCloseVideoPoint";
            this.textBoxCloseVideoPoint.ReadOnly = true;
            this.textBoxCloseVideoPoint.Size = new System.Drawing.Size(613, 30);
            this.textBoxCloseVideoPoint.TabIndex = 17;
            this.textBoxCloseVideoPoint.TabStop = false;
            // 
            // labelCloseVideoPoint
            // 
            this.labelCloseVideoPoint.AutoSize = true;
            this.labelCloseVideoPoint.Location = new System.Drawing.Point(24, 274);
            this.labelCloseVideoPoint.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.labelCloseVideoPoint.Name = "labelCloseVideoPoint";
            this.labelCloseVideoPoint.Size = new System.Drawing.Size(118, 24);
            this.labelCloseVideoPoint.TabIndex = 16;
            this.labelCloseVideoPoint.Text = "关闭视频按钮";
            // 
            // btnClearNextVideoPoint
            // 
            this.btnClearNextVideoPoint.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnClearNextVideoPoint.Location = new System.Drawing.Point(1083, 210);
            this.btnClearNextVideoPoint.Margin = new System.Windows.Forms.Padding(4);
            this.btnClearNextVideoPoint.Name = "btnClearNextVideoPoint";
            this.btnClearNextVideoPoint.Size = new System.Drawing.Size(153, 45);
            this.btnClearNextVideoPoint.TabIndex = 15;
            this.btnClearNextVideoPoint.Text = "清除";
            this.btnClearNextVideoPoint.UseVisualStyleBackColor = true;
            this.btnClearNextVideoPoint.Click += new System.EventHandler(this.BtnClearNextVideoPoint_Click);
            // 
            // btnPickNextVideoPoint
            // 
            this.btnPickNextVideoPoint.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnPickNextVideoPoint.Location = new System.Drawing.Point(870, 210);
            this.btnPickNextVideoPoint.Margin = new System.Windows.Forms.Padding(4);
            this.btnPickNextVideoPoint.Name = "btnPickNextVideoPoint";
            this.btnPickNextVideoPoint.Size = new System.Drawing.Size(195, 45);
            this.btnPickNextVideoPoint.TabIndex = 14;
            this.btnPickNextVideoPoint.Text = "获取坐标";
            this.btnPickNextVideoPoint.UseVisualStyleBackColor = true;
            this.btnPickNextVideoPoint.Click += new System.EventHandler(this.BtnPickNextVideoPoint_Click);
            // 
            // textBoxNextVideoPoint
            // 
            this.textBoxNextVideoPoint.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.textBoxNextVideoPoint.BackColor = System.Drawing.Color.White;
            this.textBoxNextVideoPoint.Location = new System.Drawing.Point(231, 213);
            this.textBoxNextVideoPoint.Margin = new System.Windows.Forms.Padding(4);
            this.textBoxNextVideoPoint.Name = "textBoxNextVideoPoint";
            this.textBoxNextVideoPoint.ReadOnly = true;
            this.textBoxNextVideoPoint.Size = new System.Drawing.Size(613, 30);
            this.textBoxNextVideoPoint.TabIndex = 13;
            this.textBoxNextVideoPoint.TabStop = false;
            // 
            // labelNextVideoPoint
            // 
            this.labelNextVideoPoint.AutoSize = true;
            this.labelNextVideoPoint.Location = new System.Drawing.Point(24, 218);
            this.labelNextVideoPoint.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.labelNextVideoPoint.Name = "labelNextVideoPoint";
            this.labelNextVideoPoint.Size = new System.Drawing.Size(136, 24);
            this.labelNextVideoPoint.TabIndex = 12;
            this.labelNextVideoPoint.Text = "下一个视频按钮";
            // 
            // btnClearCloseTipsPoint
            // 
            this.btnClearCloseTipsPoint.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnClearCloseTipsPoint.Location = new System.Drawing.Point(1083, 153);
            this.btnClearCloseTipsPoint.Margin = new System.Windows.Forms.Padding(4);
            this.btnClearCloseTipsPoint.Name = "btnClearCloseTipsPoint";
            this.btnClearCloseTipsPoint.Size = new System.Drawing.Size(153, 45);
            this.btnClearCloseTipsPoint.TabIndex = 11;
            this.btnClearCloseTipsPoint.Text = "清除";
            this.btnClearCloseTipsPoint.UseVisualStyleBackColor = true;
            this.btnClearCloseTipsPoint.Click += new System.EventHandler(this.BtnClearCloseTipsPoint_Click);
            // 
            // btnPickCloseTipsPoint
            // 
            this.btnPickCloseTipsPoint.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnPickCloseTipsPoint.Location = new System.Drawing.Point(870, 153);
            this.btnPickCloseTipsPoint.Margin = new System.Windows.Forms.Padding(4);
            this.btnPickCloseTipsPoint.Name = "btnPickCloseTipsPoint";
            this.btnPickCloseTipsPoint.Size = new System.Drawing.Size(195, 45);
            this.btnPickCloseTipsPoint.TabIndex = 10;
            this.btnPickCloseTipsPoint.Text = "获取坐标";
            this.btnPickCloseTipsPoint.UseVisualStyleBackColor = true;
            this.btnPickCloseTipsPoint.Click += new System.EventHandler(this.BtnPickCloseTipsPoint_Click);
            // 
            // textBoxCloseTipsPoint
            // 
            this.textBoxCloseTipsPoint.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.textBoxCloseTipsPoint.BackColor = System.Drawing.Color.White;
            this.textBoxCloseTipsPoint.Location = new System.Drawing.Point(231, 156);
            this.textBoxCloseTipsPoint.Margin = new System.Windows.Forms.Padding(4);
            this.textBoxCloseTipsPoint.Name = "textBoxCloseTipsPoint";
            this.textBoxCloseTipsPoint.ReadOnly = true;
            this.textBoxCloseTipsPoint.Size = new System.Drawing.Size(613, 30);
            this.textBoxCloseTipsPoint.TabIndex = 9;
            this.textBoxCloseTipsPoint.TabStop = false;
            // 
            // labelCloseTipsPoint
            // 
            this.labelCloseTipsPoint.AutoSize = true;
            this.labelCloseTipsPoint.Location = new System.Drawing.Point(24, 160);
            this.labelCloseTipsPoint.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.labelCloseTipsPoint.Name = "labelCloseTipsPoint";
            this.labelCloseTipsPoint.Size = new System.Drawing.Size(154, 24);
            this.labelCloseTipsPoint.TabIndex = 8;
            this.labelCloseTipsPoint.Text = "关闭提示窗口按钮";
            // 
            // btnClearCloseQuestionPoint
            // 
            this.btnClearCloseQuestionPoint.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnClearCloseQuestionPoint.Location = new System.Drawing.Point(1083, 96);
            this.btnClearCloseQuestionPoint.Margin = new System.Windows.Forms.Padding(4);
            this.btnClearCloseQuestionPoint.Name = "btnClearCloseQuestionPoint";
            this.btnClearCloseQuestionPoint.Size = new System.Drawing.Size(153, 45);
            this.btnClearCloseQuestionPoint.TabIndex = 7;
            this.btnClearCloseQuestionPoint.Text = "清除";
            this.btnClearCloseQuestionPoint.UseVisualStyleBackColor = true;
            this.btnClearCloseQuestionPoint.Click += new System.EventHandler(this.BtnClearCloseQuestionPoint_Click);
            // 
            // btnPickCloseQuestionPoint
            // 
            this.btnPickCloseQuestionPoint.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnPickCloseQuestionPoint.Location = new System.Drawing.Point(870, 96);
            this.btnPickCloseQuestionPoint.Margin = new System.Windows.Forms.Padding(4);
            this.btnPickCloseQuestionPoint.Name = "btnPickCloseQuestionPoint";
            this.btnPickCloseQuestionPoint.Size = new System.Drawing.Size(195, 45);
            this.btnPickCloseQuestionPoint.TabIndex = 6;
            this.btnPickCloseQuestionPoint.Text = "获取坐标";
            this.btnPickCloseQuestionPoint.UseVisualStyleBackColor = true;
            this.btnPickCloseQuestionPoint.Click += new System.EventHandler(this.BtnPickCloseQuestionPoint_Click);
            // 
            // textBoxCloseQuestionPoint
            // 
            this.textBoxCloseQuestionPoint.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.textBoxCloseQuestionPoint.BackColor = System.Drawing.Color.White;
            this.textBoxCloseQuestionPoint.Location = new System.Drawing.Point(231, 99);
            this.textBoxCloseQuestionPoint.Margin = new System.Windows.Forms.Padding(4);
            this.textBoxCloseQuestionPoint.Name = "textBoxCloseQuestionPoint";
            this.textBoxCloseQuestionPoint.ReadOnly = true;
            this.textBoxCloseQuestionPoint.Size = new System.Drawing.Size(613, 30);
            this.textBoxCloseQuestionPoint.TabIndex = 5;
            this.textBoxCloseQuestionPoint.TabStop = false;
            // 
            // labelCloseQuestionPoint
            // 
            this.labelCloseQuestionPoint.AutoSize = true;
            this.labelCloseQuestionPoint.Location = new System.Drawing.Point(24, 104);
            this.labelCloseQuestionPoint.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.labelCloseQuestionPoint.Name = "labelCloseQuestionPoint";
            this.labelCloseQuestionPoint.Size = new System.Drawing.Size(154, 24);
            this.labelCloseQuestionPoint.TabIndex = 4;
            this.labelCloseQuestionPoint.Text = "关闭答题窗口按钮";
            // 
            // btnClearBlankPoint
            // 
            this.btnClearBlankPoint.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnClearBlankPoint.Location = new System.Drawing.Point(1083, 39);
            this.btnClearBlankPoint.Margin = new System.Windows.Forms.Padding(4);
            this.btnClearBlankPoint.Name = "btnClearBlankPoint";
            this.btnClearBlankPoint.Size = new System.Drawing.Size(153, 45);
            this.btnClearBlankPoint.TabIndex = 3;
            this.btnClearBlankPoint.Text = "清除";
            this.btnClearBlankPoint.UseVisualStyleBackColor = true;
            this.btnClearBlankPoint.Click += new System.EventHandler(this.BtnClearBlankPoint_Click);
            // 
            // btnPickBlankPoint
            // 
            this.btnPickBlankPoint.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnPickBlankPoint.Location = new System.Drawing.Point(870, 39);
            this.btnPickBlankPoint.Margin = new System.Windows.Forms.Padding(4);
            this.btnPickBlankPoint.Name = "btnPickBlankPoint";
            this.btnPickBlankPoint.Size = new System.Drawing.Size(195, 45);
            this.btnPickBlankPoint.TabIndex = 2;
            this.btnPickBlankPoint.Text = "获取坐标";
            this.btnPickBlankPoint.UseVisualStyleBackColor = true;
            this.btnPickBlankPoint.Click += new System.EventHandler(this.BtnPickBlankPoint_Click);
            // 
            // textBoxBlankPoint
            // 
            this.textBoxBlankPoint.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.textBoxBlankPoint.BackColor = System.Drawing.Color.White;
            this.textBoxBlankPoint.Location = new System.Drawing.Point(231, 42);
            this.textBoxBlankPoint.Margin = new System.Windows.Forms.Padding(4);
            this.textBoxBlankPoint.Name = "textBoxBlankPoint";
            this.textBoxBlankPoint.ReadOnly = true;
            this.textBoxBlankPoint.Size = new System.Drawing.Size(613, 30);
            this.textBoxBlankPoint.TabIndex = 1;
            this.textBoxBlankPoint.TabStop = false;
            // 
            // labelBlankPoint
            // 
            this.labelBlankPoint.AutoSize = true;
            this.labelBlankPoint.Location = new System.Drawing.Point(24, 46);
            this.labelBlankPoint.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.labelBlankPoint.Name = "labelBlankPoint";
            this.labelBlankPoint.Size = new System.Drawing.Size(154, 24);
            this.labelBlankPoint.TabIndex = 0;
            this.labelBlankPoint.Text = "答题窗口空白区域";
            // 
            // tabLog
            // 
            this.tabLog.BackColor = System.Drawing.Color.White;
            this.tabLog.Controls.Add(this.textBoxLogText);
            this.tabLog.Controls.Add(this.panelLogToolbar);
            this.tabLog.Location = new System.Drawing.Point(4, 33);
            this.tabLog.Margin = new System.Windows.Forms.Padding(4);
            this.tabLog.Name = "tabLog";
            this.tabLog.Padding = new System.Windows.Forms.Padding(4);
            this.tabLog.Size = new System.Drawing.Size(1505, 742);
            this.tabLog.TabIndex = 2;
            this.tabLog.Text = "运行日志";
            // 
            // textBoxLogText
            // 
            this.textBoxLogText.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(15)))), ((int)(((byte)(23)))), ((int)(((byte)(42)))));
            this.textBoxLogText.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.textBoxLogText.Dock = System.Windows.Forms.DockStyle.Fill;
            this.textBoxLogText.Font = new System.Drawing.Font("Consolas", 9.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.textBoxLogText.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(226)))), ((int)(((byte)(232)))), ((int)(((byte)(240)))));
            this.textBoxLogText.Location = new System.Drawing.Point(4, 73);
            this.textBoxLogText.Margin = new System.Windows.Forms.Padding(4);
            this.textBoxLogText.Multiline = true;
            this.textBoxLogText.Name = "textBoxLogText";
            this.textBoxLogText.ReadOnly = true;
            this.textBoxLogText.ScrollBars = System.Windows.Forms.ScrollBars.Both;
            this.textBoxLogText.Size = new System.Drawing.Size(1497, 665);
            this.textBoxLogText.TabIndex = 1;
            this.textBoxLogText.WordWrap = false;
            this.textBoxLogText.TextChanged += new System.EventHandler(this.TextBoxLogText_TextChanged);
            this.textBoxLogText.Enter += new System.EventHandler(this.TextBoxLogText_Enter);
            // 
            // panelLogToolbar
            // 
            this.panelLogToolbar.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(249)))), ((int)(((byte)(250)))), ((int)(((byte)(251)))));
            this.panelLogToolbar.Controls.Add(this.labelLogHint);
            this.panelLogToolbar.Controls.Add(this.checkBoxAutoScroll);
            this.panelLogToolbar.Controls.Add(this.btnClearLog);
            this.panelLogToolbar.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelLogToolbar.Location = new System.Drawing.Point(4, 4);
            this.panelLogToolbar.Margin = new System.Windows.Forms.Padding(4);
            this.panelLogToolbar.Name = "panelLogToolbar";
            this.panelLogToolbar.Size = new System.Drawing.Size(1497, 69);
            this.panelLogToolbar.TabIndex = 0;
            // 
            // labelLogHint
            // 
            this.labelLogHint.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.labelLogHint.AutoSize = true;
            this.labelLogHint.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(107)))), ((int)(((byte)(114)))), ((int)(((byte)(128)))));
            this.labelLogHint.Location = new System.Drawing.Point(1185, 22);
            this.labelLogHint.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.labelLogHint.Name = "labelLogHint";
            this.labelLogHint.Size = new System.Drawing.Size(245, 24);
            this.labelLogHint.TabIndex = 2;
            this.labelLogHint.Text = "日志同时写入 全自动网课.log";
            // 
            // checkBoxAutoScroll
            // 
            this.checkBoxAutoScroll.AutoSize = true;
            this.checkBoxAutoScroll.Checked = true;
            this.checkBoxAutoScroll.CheckState = System.Windows.Forms.CheckState.Checked;
            this.checkBoxAutoScroll.Location = new System.Drawing.Point(192, 21);
            this.checkBoxAutoScroll.Margin = new System.Windows.Forms.Padding(4);
            this.checkBoxAutoScroll.Name = "checkBoxAutoScroll";
            this.checkBoxAutoScroll.Size = new System.Drawing.Size(108, 28);
            this.checkBoxAutoScroll.TabIndex = 1;
            this.checkBoxAutoScroll.Text = "自动滚动";
            this.checkBoxAutoScroll.UseVisualStyleBackColor = true;
            // 
            // btnClearLog
            // 
            this.btnClearLog.Location = new System.Drawing.Point(18, 14);
            this.btnClearLog.Margin = new System.Windows.Forms.Padding(4);
            this.btnClearLog.Name = "btnClearLog";
            this.btnClearLog.Size = new System.Drawing.Size(150, 42);
            this.btnClearLog.TabIndex = 0;
            this.btnClearLog.Text = "清空日志";
            this.btnClearLog.UseVisualStyleBackColor = true;
            this.btnClearLog.Click += new System.EventHandler(this.BtnClearLog_Click);
            // 
            // tabHelp
            // 
            this.tabHelp.BackColor = System.Drawing.Color.White;
            this.tabHelp.Controls.Add(this.textBoxHelp);
            this.tabHelp.Location = new System.Drawing.Point(4, 33);
            this.tabHelp.Margin = new System.Windows.Forms.Padding(4);
            this.tabHelp.Name = "tabHelp";
            this.tabHelp.Padding = new System.Windows.Forms.Padding(18);
            this.tabHelp.Size = new System.Drawing.Size(1505, 742);
            this.tabHelp.TabIndex = 3;
            this.tabHelp.Text = "使用说明";
            // 
            // textBoxHelp
            // 
            this.textBoxHelp.BackColor = System.Drawing.Color.White;
            this.textBoxHelp.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.textBoxHelp.Dock = System.Windows.Forms.DockStyle.Fill;
            this.textBoxHelp.Font = new System.Drawing.Font("Microsoft YaHei UI", 9.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.textBoxHelp.Location = new System.Drawing.Point(18, 18);
            this.textBoxHelp.Margin = new System.Windows.Forms.Padding(4);
            this.textBoxHelp.Multiline = true;
            this.textBoxHelp.Name = "textBoxHelp";
            this.textBoxHelp.ReadOnly = true;
            this.textBoxHelp.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.textBoxHelp.Size = new System.Drawing.Size(1469, 706);
            this.textBoxHelp.TabIndex = 0;
            this.textBoxHelp.Text = "使用说明加载中...";
            this.textBoxHelp.Enter += new System.EventHandler(this.TextBoxHelp_Enter);
            // 
            // FormMain
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(144F, 144F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(243)))), ((int)(((byte)(245)))), ((int)(((byte)(249)))));
            this.ClientSize = new System.Drawing.Size(1920, 960);
            this.Controls.Add(this.splitMain);
            this.Controls.Add(this.statusStrip);
            this.Controls.Add(this.panelHeader);
            this.DoubleBuffered = true;
            this.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Margin = new System.Windows.Forms.Padding(4);
            this.MinimumSize = new System.Drawing.Size(1669, 872);
            this.Name = "FormMain";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "全自动网课 - 配置与运行控制台";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.FormMain_FormClosing);
            this.panelHeader.ResumeLayout(false);
            this.panelHeader.PerformLayout();
            this.statusStrip.ResumeLayout(false);
            this.statusStrip.PerformLayout();
            this.splitMain.Panel1.ResumeLayout(false);
            this.splitMain.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).EndInit();
            this.splitMain.ResumeLayout(false);
            this.groupConfigs.ResumeLayout(false);
            this.panelListActions.ResumeLayout(false);
            this.tableLayoutPanelListActions.ResumeLayout(false);
            this.panelFilter.ResumeLayout(false);
            this.panelFilter.PerformLayout();
            this.tabMain.ResumeLayout(false);
            this.tabConfig.ResumeLayout(false);
            this.groupRegions.ResumeLayout(false);
            this.groupRegions.PerformLayout();
            this.groupOcr.ResumeLayout(false);
            this.groupOcr.PerformLayout();
            this.groupBasic.ResumeLayout(false);
            this.groupBasic.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numericVideoCount)).EndInit();
            this.tabCoordinates.ResumeLayout(false);
            this.groupPoints.ResumeLayout(false);
            this.groupPoints.PerformLayout();
            this.tabLog.ResumeLayout(false);
            this.tabLog.PerformLayout();
            this.panelLogToolbar.ResumeLayout(false);
            this.panelLogToolbar.PerformLayout();
            this.tabHelp.ResumeLayout(false);
            this.tabHelp.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Panel panelHeader;
        private System.Windows.Forms.Label labelTitle;
        private System.Windows.Forms.Label labelSubtitle;
        private System.Windows.Forms.Label labelRunState;
        private System.Windows.Forms.Button btnToggleRun;
        private System.Windows.Forms.StatusStrip statusStrip;
        private System.Windows.Forms.ToolStripStatusLabel toolStripStatusLabelState;
        private System.Windows.Forms.ToolStripStatusLabel toolStripStatusLabelSpring;
        private System.Windows.Forms.ToolStripStatusLabel toolStripStatusLabelConfig;
        private System.Windows.Forms.SplitContainer splitMain;
        private System.Windows.Forms.GroupBox groupConfigs;
        private System.Windows.Forms.ListView listViewConfigs;
        private System.Windows.Forms.ColumnHeader columnName;
        private System.Windows.Forms.ColumnHeader columnResolution;
        private System.Windows.Forms.ColumnHeader columnCourse;
        private System.Windows.Forms.Panel panelListActions;
        private System.Windows.Forms.TableLayoutPanel tableLayoutPanelListActions;
        private System.Windows.Forms.Button btnNew;
        private System.Windows.Forms.Button btnSave;
        private System.Windows.Forms.Button btnCopy;
        private System.Windows.Forms.Button btnDelete;
        private System.Windows.Forms.Panel panelFilter;
        private System.Windows.Forms.Label labelFilterResolution;
        private System.Windows.Forms.ComboBox comboFilterResolution;
        private System.Windows.Forms.Label labelFilterCourse;
        private System.Windows.Forms.ComboBox comboFilterCourse;
        private System.Windows.Forms.Button btnFilterReset;
        private System.Windows.Forms.TabControl tabMain;
        private System.Windows.Forms.TabPage tabConfig;
        private System.Windows.Forms.TabPage tabCoordinates;
        private System.Windows.Forms.Label labelCoordinatesHint;
        private System.Windows.Forms.GroupBox groupBasic;
        private System.Windows.Forms.Label labelName;
        private System.Windows.Forms.TextBox textBoxName;
        private System.Windows.Forms.Label labelResolution;
        private System.Windows.Forms.ComboBox comboResolution;
        private System.Windows.Forms.Label labelCourse;
        private System.Windows.Forms.ComboBox comboCourseType;
        private System.Windows.Forms.Label labelVideoCount;
        private System.Windows.Forms.NumericUpDown numericVideoCount;
        private System.Windows.Forms.GroupBox groupOcr;
        private System.Windows.Forms.Label labelOcrEngine;
        private System.Windows.Forms.ComboBox comboOcrEngine;
        private System.Windows.Forms.Label labelUmiPath;
        private System.Windows.Forms.TextBox textBoxUmiPath;
        private System.Windows.Forms.Button btnBrowseUmi;
        private System.Windows.Forms.GroupBox groupRegions;
        private System.Windows.Forms.Label labelEndRegion;
        private System.Windows.Forms.ListBox listBoxEndRegions;
        private System.Windows.Forms.Button btnPickEndRegion;
        private System.Windows.Forms.Button btnRemoveEndRegion;
        private System.Windows.Forms.Button btnClearEndRegion;
        private System.Windows.Forms.Label labelQuestionRegion;
        private System.Windows.Forms.TextBox textBoxQuestionRegion;
        private System.Windows.Forms.Button btnPickQuestionRegion;
        private System.Windows.Forms.Button btnClearQuestionRegion;
        private System.Windows.Forms.Label labelOptionRegion;
        private System.Windows.Forms.TextBox textBoxOptionRegion;
        private System.Windows.Forms.Button btnPickOptionRegion;
        private System.Windows.Forms.Button btnClearOptionRegion;
        private System.Windows.Forms.GroupBox groupPoints;
        private System.Windows.Forms.Label labelBlankPoint;
        private System.Windows.Forms.TextBox textBoxBlankPoint;
        private System.Windows.Forms.Button btnPickBlankPoint;
        private System.Windows.Forms.Button btnClearBlankPoint;
        private System.Windows.Forms.Label labelCloseQuestionPoint;
        private System.Windows.Forms.TextBox textBoxCloseQuestionPoint;
        private System.Windows.Forms.Button btnPickCloseQuestionPoint;
        private System.Windows.Forms.Button btnClearCloseQuestionPoint;
        private System.Windows.Forms.Label labelCloseTipsPoint;
        private System.Windows.Forms.TextBox textBoxCloseTipsPoint;
        private System.Windows.Forms.Button btnPickCloseTipsPoint;
        private System.Windows.Forms.Button btnClearCloseTipsPoint;
        private System.Windows.Forms.Label labelNextVideoPoint;
        private System.Windows.Forms.TextBox textBoxNextVideoPoint;
        private System.Windows.Forms.Button btnPickNextVideoPoint;
        private System.Windows.Forms.Button btnClearNextVideoPoint;
        private System.Windows.Forms.Label labelCloseVideoPoint;
        private System.Windows.Forms.TextBox textBoxCloseVideoPoint;
        private System.Windows.Forms.Button btnPickCloseVideoPoint;
        private System.Windows.Forms.Button btnClearCloseVideoPoint;
        private System.Windows.Forms.TabPage tabLog;
        private System.Windows.Forms.TextBox textBoxLogText;
        private System.Windows.Forms.Panel panelLogToolbar;
        private System.Windows.Forms.Button btnClearLog;
        private System.Windows.Forms.CheckBox checkBoxAutoScroll;
        private System.Windows.Forms.Label labelLogHint;
        private System.Windows.Forms.TabPage tabHelp;
        private System.Windows.Forms.TextBox textBoxHelp;
    }
}
