using System.Text;

namespace Tools.TypeExtend
{
    /// <summary>
    /// StringBuilder 的扩展方法工具库
    /// </summary>
    public static class StringBuilderExtensions
    {
        /// <summary>
        /// 如果条件为真，则追加指定的值。
        /// </summary>
        /// <param name="builder">StringBuilder 实例</param>
        /// <param name="condition">追加的条件</param>
        /// <param name="value">要追加的值</param>
        /// <returns>返回 StringBuilder 实例，以便链式调用</returns>
        public static StringBuilder AppendIf(this StringBuilder builder, bool condition, string value)
        {
            if (condition)
            {
                builder.Append(value);
            }
            return builder;
        }

        /// <summary>
        /// 如果条件为真，则追加指定的值和行终止符。
        /// </summary>
        /// <param name="builder">StringBuilder 实例</param>
        /// <param name="condition">追加的条件</param>
        /// <param name="value">要追加的值</param>
        /// <returns>返回 StringBuilder 实例，以便链式调用</returns>
        public static StringBuilder AppendLineIf(this StringBuilder builder, bool condition, string value)
        {
            if (condition)
            {
                builder.AppendLine(value);
            }
            return builder;
        }

        /// <summary>
        /// 追加一个可枚举集合中的所有元素，并使用指定的分隔符分隔。
        /// </summary>
        /// <typeparam name="T">集合元素的类型</typeparam>
        /// <param name="builder">StringBuilder 实例</param>
        /// <param name="items">要追加的元素集合</param>
        /// <param name="separator">元素之间的分隔符</param>
        /// <returns>返回 StringBuilder 实例，以便链式调用</returns>
        public static StringBuilder AppendDelimited<T>(this StringBuilder builder, IEnumerable<T> items, string separator)
        {
            if (items == null)
            {
                return builder;
            }

            bool first = true;
            foreach (T item in items)
            {
                if (!first)
                {
                    builder.Append(separator);
                }
                builder.Append(item);
                first = false;
            }
            return builder;
        }

        /// <summary>
        /// 追加一个可枚举集合中的所有元素，并使用指定的分隔符分隔，可自定义元素的字符串表示。
        /// </summary>
        /// <typeparam name="T">集合元素的类型</typeparam>
        /// <param name="builder">StringBuilder 实例</param>
        /// <param name="items">要追加的元素集合</param>
        /// <param name="separator">元素之间的分隔符</param>
        /// <param name="itemFormatter">用于将每个元素格式化为字符串的函数</param>
        /// <returns>返回 StringBuilder 实例，以便链式调用</returns>
        public static StringBuilder AppendDelimited<T>(this StringBuilder builder, IEnumerable<T> items, string separator, Func<T, string> itemFormatter)
        {
            if (items == null)
            {
                return builder;
            }

            if (itemFormatter == null)
            {
                // 如果没有提供格式化函数，回退到默认的 AppendDelimited
                return builder.AppendDelimited(items, separator);
            }

            bool first = true;
            foreach (T item in items)
            {
                if (!first)
                {
                    builder.Append(separator);
                }
                builder.Append(itemFormatter(item));
                first = false;
            }
            return builder;
        }

        /// <summary>
        /// 追加指定缩进级别的空白或指定字符，然后追加值和行终止符。
        /// </summary>
        /// <param name="builder">StringBuilder 实例</param>
        /// <param name="indentLevel">缩进级别 (0 表示不缩进)</param>
        /// <param name="value">要追加的值</param>
        /// <param name="indentChar">用于缩进的字符 (默认为空格)</param>
        /// <param name="indentSize">每个缩进级别的字符数 (默认为 4)</param>
        /// <returns>返回 StringBuilder 实例，以便链式调用</returns>
        public static StringBuilder AppendIndentedLine(this StringBuilder builder, int indentLevel, string value, char indentChar = ' ', int indentSize = 4)
        {
            if (indentLevel > 0)
            {
                int totalIndent = indentLevel * indentSize;
                builder.Append(indentChar, totalIndent);
            }
            builder.AppendLine(value);
            return builder;
        }

        /// <summary>
        /// 追加指定缩进级别的空白或指定字符，然后追加值。
        /// </summary>
        /// <param name="builder">StringBuilder 实例</param>
        /// <param name="indentLevel">缩进级别 (0 表示不缩进)</param>
        /// <param name="value">要追加的值</param>
        /// <param name="indentChar">用于缩进的字符 (默认为空格)</param>
        /// <param name="indentSize">每个缩进级别的字符数 (默认为 4)</param>
        /// <returns>返回 StringBuilder 实例，以便链式调用</returns>
        public static StringBuilder AppendIndented(this StringBuilder builder, int indentLevel, string value, char indentChar = ' ', int indentSize = 4)
        {
            if (indentLevel > 0)
            {
                int totalIndent = indentLevel * indentSize;
                builder.Append(indentChar, totalIndent);
            }
            builder.Append(value);
            return builder;
        }

        /// <summary>
        /// 检查 StringBuilder 是否为空（即长度为 0）。
        /// </summary>
        /// <param name="builder">StringBuilder 实例</param>
        /// <returns>如果长度为 0 则返回 true，否则返回 false</returns>
        public static bool IsEmpty(this StringBuilder builder)
        {
            return builder.Length == 0;
        }

        /// <summary>
        /// 如果提供的字符串不是 null 或空字符串，则追加该字符串。
        /// </summary>
        /// <param name="builder">StringBuilder 实例</param>
        /// <param name="value">要追加的字符串</param>
        /// <returns>返回 StringBuilder 实例，以便链式调用</returns>
        public static StringBuilder AppendIfNotNullOrEmpty(this StringBuilder builder, string value)
        {
            if (!string.IsNullOrEmpty(value))
            {
                builder.Append(value);
            }
            return builder;
        }

        /// <summary>
        /// 如果提供的字符串不是 null 或空字符串，则追加该字符串和行终止符。
        /// </summary>
        /// <param name="builder">StringBuilder 实例</param>
        /// <param name="value">要追加的字符串</param>
        /// <returns>返回 StringBuilder 实例，以便链式调用</returns>
        public static StringBuilder AppendLineIfNotNullOrEmpty(this StringBuilder builder, string value)
        {
            if (!string.IsNullOrEmpty(value))
            {
                builder.AppendLine(value);
            }
            return builder;
        }

        // 可以根据需要添加更多有用的扩展方法...
        // 例如：
        // AppendIf(condition, value, elseValue) // 如果条件为假，则追加 elseValue
        // AppendFormatIf(condition, format, args) // 条件追加格式化字符串
        // AppendJoin(separator, items) // 类似于 String.Join，但直接追加到 builder
    }
}