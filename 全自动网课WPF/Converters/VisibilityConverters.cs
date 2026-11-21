using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace 全自动网课WPF.Converters
{
    /// <summary>
    /// 布尔值取反后转换为可见性。
    /// </summary>
    public sealed class InverseBooleanToVisibilityConverter : IValueConverter
    {
        /// <summary>
        /// 转换。
        /// </summary>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool flag = value is bool && (bool)value;
            return flag ? Visibility.Collapsed : Visibility.Visible;
        }

        /// <summary>
        /// 反向转换。
        /// </summary>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value is Visibility && (Visibility)value != Visibility.Visible;
        }
    }

    /// <summary>
    /// 布尔值取反。
    /// </summary>
    public sealed class InverseBooleanConverter : IValueConverter
    {
        /// <summary>
        /// 转换。
        /// </summary>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return !(value is bool && (bool)value);
        }

        /// <summary>
        /// 反向转换。
        /// </summary>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return !(value is bool && (bool)value);
        }
    }
}
