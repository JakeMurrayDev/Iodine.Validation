using System;
using System.Globalization;
using System.Text;

namespace Iodine.Validation;

internal static class MessageTemplate
{
    private const int MaxStackFormattedLength = 64;

    internal static string Format(in ValidationError error, string template, CultureInfo culture)
    {
        int open = template.IndexOf('{');
        if (open < 0)
        {
            return template;
        }

        var builder = new StringBuilder(template.Length + 32);
        int position = 0;

        while (open >= 0)
        {
            int close = template.IndexOf('}', open + 1);
            if (close < 0)
            {
                break;
            }

            int innerOpen = template.LastIndexOf('{', close - 1, close - open);
            open = innerOpen;

            builder.Append(template, position, open - position);
            ReadOnlySpan<char> name = template.AsSpan(open + 1, close - open - 1);
            if (!TryAppendPlaceholder(builder, error, name, culture))
            {
                builder.Append(template, open, close - open + 1);
            }

            position = close + 1;
            open = template.IndexOf('{', position);
        }

        builder.Append(template, position, template.Length - position);
        return builder.ToString();
    }

    private static bool TryAppendPlaceholder(StringBuilder builder, in ValidationError error, ReadOnlySpan<char> name, CultureInfo culture)
    {
        RuleDescriptor rule = error.Rule;

        switch (name)
        {
            case "DisplayName":
                builder.Append(rule.DisplayName);
                return true;

            case "PropertyName":
                builder.Append(rule.PropertyName);
                return true;

            case "PropertyValue":
                if (error.AttemptedValue is null)
                {
                    return false;
                }

                AppendValue(builder, error.AttemptedValue, culture);
                return true;

            case "ComparisonName":
                if (rule.ComparisonName is null)
                {
                    return false;
                }

                builder.Append(rule.ComparisonName);
                return true;
        }

        foreach (RuleArg arg in rule.Args)
        {
            if (name.SequenceEqual(arg.Name))
            {
                AppendValue(builder, arg.Value, culture);
                return true;
            }
        }

        return false;
    }

    private static void AppendValue(StringBuilder builder, object? value, CultureInfo culture)
    {
        switch (value)
        {
            case null:
                return;

            case string text:
                builder.Append(text);
                return;

            case ISpanFormattable spanFormattable:
                Span<char> buffer = stackalloc char[MaxStackFormattedLength];
                if (spanFormattable.TryFormat(buffer, out int written, default, culture))
                {
                    builder.Append(buffer[..written]);
                }
                else
                {
                    builder.Append(spanFormattable.ToString(null, culture));
                }

                return;

            case IFormattable formattable:
                builder.Append(formattable.ToString(null, culture));
                return;

            default:
                builder.Append(value.ToString());
                return;
        }
    }
}
