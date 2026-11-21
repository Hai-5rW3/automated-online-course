using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace 全自动网课WPF.Models
{
    /// <summary>
    /// 为配置模型提供最小化的属性变更通知。
    /// 模型只负责描述 config.json 的结构，不执行文件读写或网络请求，
    /// 因此可以在 Visual Studio 设计器中安全地创建。
    /// </summary>
    public abstract class ObservableObject : INotifyPropertyChanged
    {
        /// <summary>
        /// 属性值发生变化时触发。
        /// </summary>
        public event PropertyChangedEventHandler PropertyChanged;

        /// <summary>
        /// 设置字段值，并在值确实变化时触发 <see cref="PropertyChanged"/>。
        /// </summary>
        /// <typeparam name="T">字段类型。</typeparam>
        /// <param name="field">字段引用。</param>
        /// <param name="value">新值。</param>
        /// <param name="propertyName">属性名称。</param>
        /// <returns>值发生变化时返回 true。</returns>
        protected bool SetField<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
            {
                return false;
            }

            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        /// <summary>
        /// 触发属性变更通知。
        /// </summary>
        /// <param name="propertyName">属性名称；为空时通知所有属性。</param>
        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null)
            {
                handler(this, new PropertyChangedEventArgs(propertyName));
            }
        }
    }
}
