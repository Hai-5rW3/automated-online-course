using System;
using System.Collections.Generic;
using System.Linq;
using 全自动网课WPF.Models;

namespace 全自动网课WPF.Services
{
    /// <summary>
    /// 合并配置集时展示的冲突项。
    /// </summary>
    public sealed class MergeConflictItem
    {
        /// <summary>
        /// 冲突所属范围，例如“配置集”或“课程配置”。
        /// </summary>
        public string Category { get; set; }

        /// <summary>
        /// 冲突项名称。
        /// </summary>
        public string Title { get; set; }

        /// <summary>
        /// 各配置集中的不同取值。
        /// </summary>
        public string Detail { get; set; }
    }

    /// <summary>
    /// 配置集合合并分析。
    /// </summary>
    public static class ConfigMergeService
    {
        /// <summary>
        /// 分析选中配置集之间的冲突项。
        /// </summary>
        public static List<MergeConflictItem> FindConflicts(IEnumerable<ConfigSet> source)
        {
            List<ConfigSet> sets = source == null
                ? new List<ConfigSet>()
                : source.Where(item => item != null).ToList();
            List<MergeConflictItem> conflicts = new List<MergeConflictItem>();
            if (sets.Count < 2)
            {
                return conflicts;
            }

            AddSetConflict(conflicts, sets, "屏幕分辨率", delegate (ConfigSet set)
            {
                return set.Resolution == null ? "未设置" : set.Resolution.Width + " × " + set.Resolution.Height;
            });
            AddSetConflict(conflicts, sets, "下一个视频按钮位置", delegate (ConfigSet set)
            {
                return DescribePoint(set.NextVideo);
            });
            AddSetConflict(conflicts, sets, "关闭答题窗口按钮位置", delegate (ConfigSet set)
            {
                return DescribePoint(set.ExitQuestion);
            });
            AddSetConflict(conflicts, sets, "关闭提示窗口按钮位置", delegate (ConfigSet set)
            {
                return DescribePoint(set.ExitTips);
            });
            AddSetConflict(conflicts, sets, "退出课程按钮位置", delegate (ConfigSet set)
            {
                return DescribePoint(set.ExitVideo);
            });
            AddSetConflict(conflicts, sets, "选项识别方式", DescribeOption);

            Dictionary<string, List<CourseRef>> courses = new Dictionary<string, List<CourseRef>>(StringComparer.CurrentCultureIgnoreCase);
            foreach (ConfigSet set in sets)
            {
                if (set.Classes == null)
                {
                    continue;
                }

                foreach (ConfigClass course in set.Classes)
                {
                    if (course == null)
                    {
                        continue;
                    }

                    string key = CourseKey(course);
                    List<CourseRef> list;
                    if (!courses.TryGetValue(key, out list))
                    {
                        list = new List<CourseRef>();
                        courses.Add(key, list);
                    }

                    list.Add(new CourseRef(set, course));
                }
            }

            foreach (List<CourseRef> group in courses.Values.Where(item => item.Count > 1))
            {
                AddClassConflict(conflicts, group, "课程名称", delegate (ConfigClass item)
                {
                    return item.DisplayName;
                });
                AddClassConflict(conflicts, group, "剩余视频数量", delegate (ConfigClass item)
                {
                    return item.Count.ToString();
                });
                AddClassConflict(conflicts, group, "视频结束判断方式", delegate (ConfigClass item)
                {
                    return item.IsVideoEndFunctionConfig == null
                        ? "未设置"
                        : item.IsVideoEndFunctionConfig.TypeDisplay;
                });
                AddClassConflict(conflicts, group, "视频左下角时间区域", delegate (ConfigClass item)
                {
                    return item.IsVideoEndFunctionConfig == null
                        ? "未设置"
                        : DescribeRectangle(item.IsVideoEndFunctionConfig.OcrVideoTime);
                });
                AddClassConflict(conflicts, group, "结束语与识别区域", delegate (ConfigClass item)
                {
                    return DescribeEnds(item.IsVideoEndFunctionConfig);
                });
            }

            return conflicts;
        }

        /// <summary>
        /// 以主配置集为准，把多个配置集合并成一个。
        /// </summary>
        public static ConfigSet Merge(IEnumerable<ConfigSet> source, ConfigSet primary)
        {
            List<ConfigSet> sets = source == null
                ? new List<ConfigSet>()
                : source.Where(item => item != null).ToList();
            if (primary == null || !sets.Contains(primary))
            {
                throw new InvalidOperationException("请选择要作为主配置的配置集。");
            }

            ConfigSet merged = ConfigDocumentFactory.CloneSet(primary);
            merged.IsExpanded = true;
            HashSet<string> keys = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase);
            if (primary.Classes != null)
            {
                foreach (ConfigClass item in primary.Classes)
                {
                    if (item != null)
                    {
                        keys.Add(CourseKey(item));
                    }
                }
            }

            foreach (ConfigSet set in sets)
            {
                if (set == null || ReferenceEquals(set, primary) || set.Classes == null)
                {
                    continue;
                }

                foreach (ConfigClass item in set.Classes)
                {
                    if (item == null)
                    {
                        continue;
                    }

                    string key = CourseKey(item);
                    if (keys.Add(key))
                    {
                        merged.Classes.Add(ConfigDocumentFactory.CloneClass(item));
                    }
                }
            }

            return merged;
        }

        private static void AddSetConflict(
            List<MergeConflictItem> conflicts,
            List<ConfigSet> sets,
            string title,
            Func<ConfigSet, string> selector)
        {
            string first = selector(sets[0]);
            bool different = sets.Skip(1).Any(item => !string.Equals(first, selector(item), StringComparison.Ordinal));
            if (!different)
            {
                return;
            }

            conflicts.Add(new MergeConflictItem
            {
                Category = "配置集",
                Title = title,
                Detail = string.Join("；", sets.Select(item => item.DisplayName + "：" + selector(item)))
            });
        }

        private static void AddClassConflict(
            List<MergeConflictItem> conflicts,
            List<CourseRef> group,
            string title,
            Func<ConfigClass, string> selector)
        {
            string first = selector(group[0].Course);
            bool different = group.Skip(1).Any(item => !string.Equals(first, selector(item.Course), StringComparison.Ordinal));
            if (!different)
            {
                return;
            }

            conflicts.Add(new MergeConflictItem
            {
                Category = "课程配置",
                Title = "「" + group[0].Course.DisplayName + "」" + title,
                Detail = string.Join("；", group.Select(item =>
                    item.Set.DisplayName + " / " + item.Course.DisplayName + "：" + selector(item.Course)))
            });
        }

        private static string CourseKey(ConfigClass item)
        {
            if (!string.IsNullOrWhiteSpace(item.Id))
            {
                return "id:" + item.Id.Trim();
            }

            return "name:" + (item.Name ?? string.Empty).Trim();
        }

        private static string DescribePoint(ConfigPoint point)
        {
            return point == null ? "未设置" : "(" + point.X + ", " + point.Y + ")";
        }

        private static string DescribeRectangle(ConfigRectangle rectangle)
        {
            if (rectangle == null)
            {
                return "未设置";
            }

            return "(" + rectangle.X + ", " + rectangle.Y + ")  " + rectangle.Width + " × " + rectangle.Height;
        }

        private static string DescribeOption(ConfigSet set)
        {
            GetOptionSettings option = set.GetOptionFunctionConfig;
            if (option == null)
            {
                return "未设置";
            }

            switch (option.Type)
            {
                case 0:
                    return "使用鼠标指针判断；空白位置 " + DescribePoint(option.QuestionNull) + "，选项区域 " + DescribeRectangle(option.OptionArea);
                case 1:
                    return "通过答题区域识别；答题区域 " + DescribeRectangle(option.OcrQuestionArea);
                case 255:
                    return "自动尝试全部方式；空白位置 " + DescribePoint(option.QuestionNull) + "，答题区域 " + DescribeRectangle(option.OcrQuestionArea) + "，选项区域 " + DescribeRectangle(option.OptionArea);
                default:
                    return "未设置的识别方式";
            }
        }

        private static string DescribeEnds(VideoEndSettings settings)
        {
            if (settings == null || settings.Ends == null || settings.Ends.Count == 0)
            {
                return "未设置结束语";
            }

            return string.Join("、", settings.Ends.Select(item =>
                (item.Text ?? string.Empty) + " " + DescribeRectangle(item.RectOcr)));
        }

        private sealed class CourseRef
        {
            public CourseRef(ConfigSet set, ConfigClass course)
            {
                Set = set;
                Course = course;
            }

            public ConfigSet Set { get; private set; }

            public ConfigClass Course { get; private set; }
        }
    }
}
