using System;
using System.Buffers;
using System.Globalization;

namespace Iodine.Validation;

internal static class MessageTemplate
{
    private const int StackBufferLength = 256;

    private const string PropertyValuePlaceholder = "{PropertyValue}";

    private enum Placeholder
    {
        Written,
        Unknown,
        TooSmall,
    }

    internal static bool HasPlaceholders(string template) => template.Contains('{');

    internal static bool ReadsAttemptedValue(string template) => template.Contains(PropertyValuePlaceholder, StringComparison.Ordinal);

    internal static string Format(in ValidationError error, string template, CultureInfo culture, out MessageDependency dependency)
    {
        dependency = MessageDependency.None;
        if (!HasPlaceholders(template))
        {
            return template;
        }

        Span<char> buffer = stackalloc char[StackBufferLength];
        if (TryFormat(error, template, culture, buffer, out int written, ref dependency))
        {
            return new string(buffer[..written]);
        }

        for (int length = Math.Max(StackBufferLength * 4, template.Length * 2); ; length *= 2)
        {
            char[] rented = ArrayPool<char>.Shared.Rent(length);
            try
            {
                dependency = MessageDependency.None;
                if (TryFormat(error, template, culture, rented, out written, ref dependency))
                {
                    return new string(rented, 0, written);
                }
            }
            finally
            {
                ArrayPool<char>.Shared.Return(rented);
            }
        }
    }

    internal static bool TryFormat(in ValidationError error, string template, CultureInfo culture, Span<char> destination, out int charsWritten)
    {
        MessageDependency dependency = MessageDependency.None;
        return TryFormat(error, template, culture, destination, out charsWritten, ref dependency);
    }

    private static bool TryFormat(
        in ValidationError error,
        string template,
        CultureInfo culture,
        Span<char> destination,
        out int charsWritten,
        ref MessageDependency dependency)
    {
        charsWritten = 0;
        int written = 0;
        int position = 0;
        int open = template.IndexOf('{');

        while (open >= 0)
        {
            int close = template.IndexOf('}', open + 1);
            if (close < 0)
            {
                break;
            }

            open = template.LastIndexOf('{', close - 1, close - open);
            if (!TryCopy(template.AsSpan(position, open - position), destination, ref written))
            {
                return false;
            }

            ReadOnlySpan<char> name = template.AsSpan(open + 1, close - open - 1);
            switch (TryWritePlaceholder(error, name, culture, destination[written..], out int placeholderWritten, ref dependency))
            {
                case Placeholder.Written:
                    written += placeholderWritten;
                    break;

                case Placeholder.Unknown:
                    if (!TryCopy(template.AsSpan(open, close - open + 1), destination, ref written))
                    {
                        return false;
                    }

                    break;

                default:
                    return false;
            }

            position = close + 1;
            open = template.IndexOf('{', position);
        }

        if (!TryCopy(template.AsSpan(position), destination, ref written))
        {
            return false;
        }

        charsWritten = written;
        return true;
    }

    internal static bool TryCopy(ReadOnlySpan<char> source, Span<char> destination, ref int written)
    {
        if (!source.TryCopyTo(destination[written..]))
        {
            return false;
        }

        written += source.Length;
        return true;
    }

    private static Placeholder TryWritePlaceholder(
        in ValidationError error,
        ReadOnlySpan<char> name,
        CultureInfo culture,
        Span<char> destination,
        out int written,
        ref MessageDependency dependency)
    {
        RuleDescriptor rule = error.Rule;
        written = 0;

        switch (name)
        {
            case "DisplayName":
                return TryWriteText(rule.DisplayName, destination, out written);

            case "PropertyName":
                return TryWriteText(rule.PropertyName, destination, out written);

            case "PropertyValue":
                if (error.AttemptedValue is null)
                {
                    return Placeholder.Unknown;
                }

                dependency = MessageDependency.Error;
                return TryWriteValue(error.AttemptedValue, culture, destination, out written, ref dependency);

            case "ComparisonName":
                return rule.ComparisonName is null
                    ? Placeholder.Unknown
                    : TryWriteText(rule.ComparisonName, destination, out written);
        }

        foreach (RuleArg arg in rule.Args)
        {
            if (name.SequenceEqual(arg.Name))
            {
                return TryWriteValue(arg.Value, culture, destination, out written, ref dependency);
            }
        }

        return Placeholder.Unknown;
    }

    private static Placeholder TryWriteValue(object? value, CultureInfo culture, Span<char> destination, out int written, ref MessageDependency dependency)
    {
        if (value is not (null or string))
        {
            dependency = value is ValueType ? Max(dependency, MessageDependency.Culture) : MessageDependency.Error;
        }

        switch (value)
        {
            case null:
                written = 0;
                return Placeholder.Written;

            case string text:
                return TryWriteText(text, destination, out written);

            case ISpanFormattable spanFormattable:
                return spanFormattable.TryFormat(destination, out written, default, culture)
                    ? Placeholder.Written
                    : TryWriteText(spanFormattable.ToString(null, culture), destination, out written);

            case IFormattable formattable:
                return TryWriteText(formattable.ToString(null, culture), destination, out written);

            default:
                return TryWriteText(value.ToString(), destination, out written);
        }
    }

    private static MessageDependency Max(MessageDependency left, MessageDependency right) => left > right ? left : right;

    private static Placeholder TryWriteText(string? text, Span<char> destination, out int written)
    {
        written = 0;
        if (text is null)
        {
            return Placeholder.Written;
        }

        if (!text.AsSpan().TryCopyTo(destination))
        {
            return Placeholder.TooSmall;
        }

        written = text.Length;
        return Placeholder.Written;
    }
}

/// <summary>What a formatted message depends on besides its rule and template, from least to most.</summary>
internal enum MessageDependency
{
    None = 0,
    Culture = 1,
    Error = 2,
}
