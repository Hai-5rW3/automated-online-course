using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using 全自动网课WPF.Models;
using 全自动网课WPF.ViewModels;

namespace 全自动网课WPF.Views
{
    /// <summary>
    /// 合并配置集窗口。
    /// </summary>
    public partial class MergeSetsWindow : Window
    {
        /// <summary>
        /// 设计器使用的构造函数。
        /// </summary>
        public MergeSetsWindow()
        {
            InitializeComponent();
            if (DesignerProperties.GetIsInDesignMode(this))
            {
                ViewModel = new MergeSetsViewModel();
                DataContext = ViewModel;
            }
        }

        /// <summary>
        /// 使用运行时配置集创建窗口。
        /// </summary>
        public MergeSetsWindow(IEnumerable<ConfigSet> sets, ConfigSet current)
            : this()
        {
            ViewModel = new MergeSetsViewModel(sets, current);
            DataContext = ViewModel;
        }

        /// <summary>
        /// 当前窗口的视图模型。
        /// </summary>
        public MergeSetsViewModel ViewModel { get; private set; }

        private void Merge_Click(object sender, RoutedEventArgs e)
        {
            if (ViewModel == null || !ViewModel.ValidateForMerge())
            {
                return;
            }

            DialogResult = true;
            Close();
        }
    }
}
