using System;
using System.Windows;
using System.Windows.Controls;

namespace 全自动网课WPF.Behaviors
{
    /// <summary>
    /// 日志文本自动滚动行为。
    /// </summary>
    public static class TextBoxAutoScrollBehavior
    {
        /// <summary>
        /// 是否启用自动滚动。
        /// </summary>
        public static readonly DependencyProperty EnabledProperty = DependencyProperty.RegisterAttached(
            "Enabled",
            typeof(bool),
            typeof(TextBoxAutoScrollBehavior),
            new PropertyMetadata(false, OnEnabledChanged));

        /// <summary>
        /// 获取是否启用自动滚动。
        /// </summary>
        public static bool GetEnabled(DependencyObject element)
        {
            return (bool)element.GetValue(EnabledProperty);
        }

        /// <summary>
        /// 设置是否启用自动滚动。
        /// </summary>
        public static void SetEnabled(DependencyObject element, bool value)
        {
            element.SetValue(EnabledProperty, value);
        }

        private static void OnEnabledChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
        {
            TextBox textBox = element as TextBox;
            if (textBox == null)
            {
                return;
            }

            textBox.TextChanged -= TextBox_TextChanged;
            if ((bool)e.NewValue)
            {
                textBox.TextChanged += TextBox_TextChanged;
            }
        }

        private static void TextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            TextBox textBox = sender as TextBox;
            if (textBox != null && GetEnabled(textBox))
            {
                textBox.ScrollToEnd();
            }
        }
    }

    /// <summary>
    /// 数字输入框获得焦点时全选内容，便于直接覆盖输入。
    /// </summary>
    public static class TextBoxSelectAllBehavior
    {
        /// <summary>
        /// 是否启用获得焦点时全选。
        /// </summary>
        public static readonly DependencyProperty EnabledProperty = DependencyProperty.RegisterAttached(
            "Enabled",
            typeof(bool),
            typeof(TextBoxSelectAllBehavior),
            new PropertyMetadata(false, OnEnabledChanged));

        /// <summary>
        /// 获取是否启用。
        /// </summary>
        public static bool GetEnabled(DependencyObject element)
        {
            return (bool)element.GetValue(EnabledProperty);
        }

        /// <summary>
        /// 设置是否启用。
        /// </summary>
        public static void SetEnabled(DependencyObject element, bool value)
        {
            element.SetValue(EnabledProperty, value);
        }

        private static void OnEnabledChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
        {
            TextBox textBox = element as TextBox;
            if (textBox == null)
            {
                return;
            }

            textBox.GotKeyboardFocus -= TextBox_GotKeyboardFocus;
            if ((bool)e.NewValue)
            {
                textBox.GotKeyboardFocus += TextBox_GotKeyboardFocus;
            }
        }

        private static void TextBox_GotKeyboardFocus(object sender, RoutedEventArgs e)
        {
            TextBox textBox = sender as TextBox;
            if (textBox == null)
            {
                return;
            }

            textBox.Dispatcher.BeginInvoke(new Action(() =>
            {
                if (textBox.IsKeyboardFocusWithin)
                {
                    textBox.SelectAll();
                }
            }));
        }
    }
}
