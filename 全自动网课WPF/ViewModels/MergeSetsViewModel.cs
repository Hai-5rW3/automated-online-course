using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using 全自动网课WPF.Models;
using 全自动网课WPF.Services;

namespace 全自动网课WPF.ViewModels
{
    /// <summary>
    /// 合并配置集列表中可勾选的一项。
    /// </summary>
    public sealed class MergeSetChoice : ObservableObject
    {
        private readonly Action changed;
        private bool isSelected;

        public MergeSetChoice(ConfigSet set, Action changed)
        {
            Set = set;
            this.changed = changed;
        }

        public ConfigSet Set { get; private set; }

        public string Name
        {
            get { return Set == null ? "未命名配置集" : Set.DisplayName; }
        }

        public string ResolutionText
        {
            get { return Set == null || Set.Resolution == null ? "分辨率未设置" : Set.Resolution.Width + " × " + Set.Resolution.Height; }
        }

        public string ClassCountText
        {
            get { return (Set == null || Set.Classes == null ? 0 : Set.Classes.Count) + " 门课程配置"; }
        }

        public string DisplayText
        {
            get { return Name + "  ·  " + ResolutionText + "  ·  " + ClassCountText; }
        }

        public bool IsSelected
        {
            get { return isSelected; }
            set
            {
                if (SetField(ref isSelected, value) && changed != null)
                {
                    changed();
                }
            }
        }
    }

    /// <summary>
    /// 合并配置集窗口的视图模型。
    /// </summary>
    public sealed class MergeSetsViewModel : ObservableObject
    {
        private readonly ObservableCollection<MergeSetChoice> sets = new ObservableCollection<MergeSetChoice>();
        private readonly ObservableCollection<MergeConflictItem> conflicts = new ObservableCollection<MergeConflictItem>();
        private MergeSetChoice primary;
        private bool suppress;
        private bool canMerge;
        private string conflictSummary = string.Empty;
        private string validationMessage = string.Empty;

        /// <summary>
        /// 设计器使用的示例数据。
        /// </summary>
        public MergeSetsViewModel()
        {
            ConfigDocument document = ConfigDocumentFactory.CreateDesignDocument();
            Initialize(document.Data.Configs, document.Data.Configs.FirstOrDefault());
        }

        /// <summary>
        /// 使用运行时配置集创建视图模型。
        /// </summary>
        public MergeSetsViewModel(IEnumerable<ConfigSet> source, ConfigSet current)
        {
            Initialize(source, current);
        }

        public ObservableCollection<MergeSetChoice> Sets
        {
            get { return sets; }
        }

        public ObservableCollection<MergeConflictItem> Conflicts
        {
            get { return conflicts; }
        }

        public MergeSetChoice Primary
        {
            get { return primary; }
            set
            {
                if (!SetField(ref primary, value))
                {
                    return;
                }

                Recompute();
            }
        }

        public bool CanMerge
        {
            get { return canMerge; }
            private set
            {
                if (SetField(ref canMerge, value))
                {
                    OnPropertyChanged("MergeButtonText");
                }
            }
        }

        public string MergeButtonText
        {
            get { return canMerge ? "合并配置集" : "请选择配置集"; }
        }

        public string ConflictSummary
        {
            get { return conflictSummary; }
            private set { SetField(ref conflictSummary, value); }
        }

        public bool HasConflicts
        {
            get { return conflicts.Count > 0; }
        }

        public bool HasEnoughSets
        {
            get { return SelectedSets.Count >= 2; }
        }

        public string ValidationMessage
        {
            get { return validationMessage; }
            private set { SetField(ref validationMessage, value); }
        }

        public IList<ConfigSet> SelectedSets
        {
            get
            {
                return sets.Where(item => item.IsSelected).Select(item => item.Set).Where(item => item != null).ToList();
            }
        }

        public ConfigSet PrimarySet
        {
            get { return primary == null ? null : primary.Set; }
        }

        private void Initialize(IEnumerable<ConfigSet> source, ConfigSet current)
        {
            if (source != null)
            {
                foreach (ConfigSet set in source)
                {
                    if (set != null)
                    {
                        sets.Add(new MergeSetChoice(set, OnChoiceChanged));
                    }
                }
            }

            MergeSetChoice currentChoice = sets.FirstOrDefault(item => ReferenceEquals(item.Set, current));
            if (currentChoice == null)
            {
                currentChoice = sets.FirstOrDefault();
            }

            if (currentChoice != null)
            {
                currentChoice.IsSelected = true;
                primary = currentChoice;
            }

            OnPropertyChanged("Sets");
            OnPropertyChanged("Primary");
            Recompute();
        }

        private void OnChoiceChanged()
        {
            if (suppress)
            {
                return;
            }

            if (primary != null && !primary.IsSelected)
            {
                suppress = true;
                primary = sets.FirstOrDefault(item => item.IsSelected);
                suppress = false;
                OnPropertyChanged("Primary");
            }

            Recompute();
        }

        private void Recompute()
        {
            List<ConfigSet> selected = SelectedSets.ToList();
            conflicts.Clear();
            if (selected.Count >= 2)
            {
                foreach (MergeConflictItem item in ConfigMergeService.FindConflicts(selected))
                {
                    conflicts.Add(item);
                }
            }

            OnPropertyChanged("Conflicts");
            OnPropertyChanged("HasConflicts");
            OnPropertyChanged("HasEnoughSets");
            ConflictSummary = selected.Count < 2
                ? "请至少选择两个配置集"
                : (conflicts.Count == 0 ? "没有发现冲突项" : "发现 " + conflicts.Count + " 项冲突");
            CanMerge = selected.Count >= 2 && primary != null && primary.IsSelected;
            if (selected.Count < 2)
            {
                ValidationMessage = "请勾选至少两个配置集后再合并。";
            }
            else if (primary == null)
            {
                ValidationMessage = "请选择以哪个配置集为主。";
            }
            else if (!primary.IsSelected)
            {
                ValidationMessage = "主配置集必须包含在要合并的配置集中。";
            }
            else
            {
                ValidationMessage = string.Empty;
            }
        }

        /// <summary>
        /// 校验并返回是否可以执行合并。
        /// </summary>
        public bool ValidateForMerge()
        {
            Recompute();
            return CanMerge;
        }
    }
}
