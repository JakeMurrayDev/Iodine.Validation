using System.Collections;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Iodine.Validation.Benchmarks.Baseline;

public enum BaselineSeverity
{
    Error = 0,
    Warning = 1,
    Info = 2,
}

public readonly struct BaselineRuleArg
{
    public BaselineRuleArg(string name, object? value)
    {
        ArgumentNullException.ThrowIfNull(name);
        Name = name;
        Value = value;
    }

    public string Name { get; }

    public object? Value { get; }
}

public sealed class BaselineRuleDescriptor
{
    private readonly string[] _localizationKeys;
    private readonly BaselineRuleArg[] _args;

    public BaselineRuleDescriptor(
        string code,
        string displayName,
        string propertyName,
        string defaultTemplate,
        BaselineSeverity severity,
        string[] localizationKeys,
        BaselineRuleArg[] args,
        string? comparisonName = null)
    {
        Code = code;
        DisplayName = displayName;
        PropertyName = propertyName;
        DefaultTemplate = defaultTemplate;
        Severity = severity;
        _localizationKeys = localizationKeys;
        _args = args;
        ComparisonName = comparisonName;
    }

    public string Code { get; }

    public string DisplayName { get; }

    public string PropertyName { get; }

    public string DefaultTemplate { get; }

    public BaselineSeverity Severity { get; }

    public ReadOnlySpan<string> LocalizationKeys => _localizationKeys;

    public ReadOnlySpan<BaselineRuleArg> Args => _args;

    public string? ComparisonName { get; }
}

public readonly struct BaselineValidationError
{
    public BaselineValidationError(string path, BaselineRuleDescriptor rule, object? attemptedValue = null)
    {
        Path = path;
        Rule = rule;
        AttemptedValue = attemptedValue;
    }

    public string Path { get; }

    public BaselineRuleDescriptor Rule { get; }

    public object? AttemptedValue { get; }

    public BaselineSeverity Severity => Rule.Severity;

    public string Code => Rule.Code;
}

public abstract class BaselineIssues
{
    private readonly BaselineValidationError[] _items;
    private readonly int _count;

    private protected BaselineIssues(BaselineValidationError[] items, int count)
    {
        _items = items;
        _count = count;
    }

    public ReadOnlySpan<BaselineValidationError> All => new(_items, 0, _count);
}

public sealed class BaselineInvalid : BaselineIssues
{
    internal BaselineInvalid(BaselineValidationError[] items, int count)
        : base(items, count)
    {
    }

    public ReadOnlySpan<BaselineValidationError> Errors => All;
}

internal sealed class BaselineWarningIssues : BaselineIssues
{
    internal BaselineWarningIssues(BaselineValidationError[] items, int count)
        : base(items, count)
    {
        BoxedValid = new BaselineValid(this);
    }

    internal object BoxedValid { get; }
}

public readonly struct BaselineValid
{
    private readonly BaselineIssues? _warnings;

    internal BaselineValid(BaselineIssues? warnings) => _warnings = warnings;

    public ReadOnlySpan<BaselineValidationError> Warnings => _warnings is null ? default : _warnings.All;

    internal BaselineIssues? Issues => _warnings;
}

public readonly struct BaselineValidationResult
{
    private static readonly object s_boxedValid = new BaselineValid(null);

    private readonly BaselineIssues? _issues;

    internal BaselineValidationResult(BaselineIssues? issues) => _issues = issues;

    public bool IsValid => _issues is not BaselineInvalid;

    public ReadOnlySpan<BaselineValidationError> Errors => _issues is null ? default : _issues.All;

    public object? Value => _issues switch
    {
        null => s_boxedValid,
        BaselineInvalid invalid => invalid,
        BaselineWarningIssues warnings => warnings.BoxedValid,
        _ => s_boxedValid,
    };
}

public struct BaselineErrorCollector
{
    private const int InitialCapacity = 4;

    private BaselineValidationError[]? _items;
    private int _count;
    private int _errorCount;
    private int _asyncErrorCount;
    private bool _asyncRulesClosed;

    public readonly int Count => _count;

    public readonly int ErrorCount => _errorCount;

    public readonly bool AsyncRulesAllowed => !_asyncRulesClosed && _errorCount == _asyncErrorCount;

    [MethodImpl(MethodImplOptions.NoInlining)]
    public void Add(string path, BaselineRuleDescriptor rule) => Add(new BaselineValidationError(path, rule));

    [MethodImpl(MethodImplOptions.NoInlining)]
    public void Add(string path, BaselineRuleDescriptor rule, object? attemptedValue) => Add(new BaselineValidationError(path, rule, attemptedValue));

    [MethodImpl(MethodImplOptions.NoInlining)]
    public void AddAsyncFailure(string path, BaselineRuleDescriptor rule)
    {
        Add(new BaselineValidationError(path, rule));
        if (rule.Severity == BaselineSeverity.Error)
        {
            _asyncErrorCount++;
        }
    }

    public readonly BaselineErrorCollector Fork() => new() { _asyncRulesClosed = !AsyncRulesAllowed };

    public void PrefixPaths(int start, string segment)
    {
        for (int i = start; i < _count; i++)
        {
            BaselineValidationError e = _items![i];
            _items[i] = new BaselineValidationError(BaselineValidationPath.Combine(segment, e.Path), e.Rule, e.AttemptedValue);
        }
    }

    public void PrefixPaths(int start, string collection, int index)
    {
        for (int i = start; i < _count; i++)
        {
            BaselineValidationError e = _items![i];
            _items[i] = new BaselineValidationError(BaselineValidationPath.Index(collection, index, e.Path), e.Rule, e.AttemptedValue);
        }
    }

    public readonly BaselineValidationResult ToResult()
    {
        if (_count == 0)
        {
            return default;
        }

        return _errorCount > 0
            ? new BaselineValidationResult(new BaselineInvalid(_items!, _count))
            : new BaselineValidationResult(new BaselineWarningIssues(_items!, _count));
    }

    private void Add(in BaselineValidationError error)
    {
        if (_items is null)
        {
            _items = new BaselineValidationError[InitialCapacity];
        }
        else if (_count == _items.Length)
        {
            Array.Resize(ref _items, _items.Length * 2);
        }

        _items[_count++] = error;
        if (error.Rule.Severity == BaselineSeverity.Error)
        {
            _errorCount++;
        }
    }
}

public static class BaselineValidationPath
{
    public static string Combine(string parent, string child)
    {
        if (parent.Length == 0)
        {
            return child;
        }

        if (child.Length == 0)
        {
            return parent;
        }

        return child[0] == '[' ? string.Concat(parent, child) : string.Concat(parent, ".", child);
    }

    internal static string Index(string collection, int index, string child)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);

        int digits = 1;
        for (int remaining = index; remaining >= 10; remaining /= 10)
        {
            digits++;
        }

        bool dot = child.Length != 0 && child[0] != '[';
        int length = collection.Length + digits + 2 + (dot ? 1 : 0) + child.Length;

        return string.Create(length, (collection, index, child, dot), static (span, state) =>
        {
            state.collection.AsSpan().CopyTo(span);
            int position = state.collection.Length;
            span[position++] = '[';
            state.index.TryFormat(span[position..], out int written, default, CultureInfo.InvariantCulture);
            position += written;
            span[position++] = ']';
            if (state.dot)
            {
                span[position++] = '.';
            }

            state.child.AsSpan().CopyTo(span[position..]);
        });
    }
}

public static class BaselinePresenceRules
{
    public static bool NotNull<TValue>(TValue? value) => value is not null;

    public static bool NotEmpty(string? value) => !string.IsNullOrWhiteSpace(value);
}

public static class BaselineStringRules
{
    public static bool Length(string? value, int min, int max) =>
        value is null || (value.Length >= min && value.Length <= max);

    public static bool MinimumLength(string? value, int minLength) => value is null || value.Length >= minLength;

    public static bool MaximumLength(string? value, int maxLength) => value is null || value.Length <= maxLength;

    public static bool Matches(string? value, Regex regex)
    {
        ArgumentNullException.ThrowIfNull(regex);
        return value is null || regex.IsMatch(value.AsSpan());
    }

    public static bool EmailAddress(string? value)
    {
        if (value is null)
        {
            return true;
        }

        int index = value.IndexOf('@', StringComparison.Ordinal);
        return index > 0 && index != value.Length - 1 && index == value.LastIndexOf('@');
    }

    public static bool Phone(string? value)
    {
        if (value is null)
        {
            return true;
        }

        ReadOnlySpan<char> number = WithoutExtension(value.AsSpan().TrimEnd());
        bool digit = false;
        foreach (char c in number)
        {
            if (char.IsDigit(c))
            {
                digit = true;
            }
            else if (!char.IsWhiteSpace(c) && c is not ('+' or '-' or '.' or '(' or ')'))
            {
                return false;
            }
        }

        return digit;
    }

    public static bool CreditCard(string? value)
    {
        if (value is null)
        {
            return true;
        }

        int checksum = 0;
        bool doubled = false;
        for (int i = value.Length - 1; i >= 0; i--)
        {
            char c = value[i];
            if (c is '-' or ' ')
            {
                continue;
            }

            if (!char.IsAsciiDigit(c))
            {
                return false;
            }

            int digit = (c - '0') * (doubled ? 2 : 1);
            checksum += digit > 9 ? digit - 9 : digit;
            doubled = !doubled;
        }

        return checksum % 10 == 0;
    }

    private static ReadOnlySpan<char> WithoutExtension(ReadOnlySpan<char> number)
    {
        foreach (string marker in (ReadOnlySpan<string>)["ext.", "ext", "x"])
        {
            int index = number.LastIndexOf(marker.AsSpan(), StringComparison.OrdinalIgnoreCase);
            if (index >= 0 && IsExtension(number.Slice(index + marker.Length)))
            {
                return number.Slice(0, index);
            }
        }

        return number;
    }

    private static bool IsExtension(ReadOnlySpan<char> extension)
    {
        extension = extension.TrimStart();
        if (extension.IsEmpty)
        {
            return false;
        }

        foreach (char c in extension)
        {
            if (!char.IsDigit(c))
            {
                return false;
            }
        }

        return true;
    }
}

public static class BaselineComparisonRules
{
    public static bool GreaterThan<TValue>(TValue value, TValue comparisonValue)
        where TValue : IComparable<TValue>? =>
        value is null || comparisonValue is null || Compare(value, comparisonValue) > 0;

    public static bool InclusiveBetween<TValue>(TValue value, TValue from, TValue to)
        where TValue : IComparable<TValue>? =>
        value is null || from is null || to is null || (Compare(value, from) >= 0 && Compare(value, to) <= 0);

    private static int Compare<TValue>(TValue value, TValue comparisonValue)
        where TValue : IComparable<TValue>?
    {
        if (typeof(TValue) == typeof(string))
        {
            return string.CompareOrdinal((string)(object)value!, (string)(object)comparisonValue!);
        }

        return value!.CompareTo(comparisonValue);
    }
}

public static class BaselineCollectionRules
{
    public static bool MinCount<TElement>(IEnumerable<TElement>? value, int min) =>
        value is null || CountUpTo(value, min) >= min;

    private static int CountUpTo<TElement>(IEnumerable<TElement> value, int limit)
    {
        switch (value)
        {
            case ICollection<TElement> collection:
                return collection.Count;
            case IReadOnlyCollection<TElement> readOnlyCollection:
                return readOnlyCollection.Count;
            case ICollection nonGeneric:
                return nonGeneric.Count;
        }

        int count = 0;
        using IEnumerator<TElement> enumerator = value.GetEnumerator();
        while (count < limit && enumerator.MoveNext())
        {
            count++;
        }

        return count;
    }
}

public static class BaselineNumberRules
{
    public static bool PrecisionScale(decimal value, int precision, int scale, bool ignoreTrailingZeros)
    {
        Span<int> bits = stackalloc int[4];
        decimal.GetBits(value, bits);
        UInt128 mantissa = new((ulong)(uint)bits[2], ((ulong)(uint)bits[1] << 32) | (uint)bits[0]);
        int actualScale = value.Scale;

        if (ignoreTrailingZeros)
        {
            while (actualScale > 0 && mantissa % 10 == 0)
            {
                mantissa /= 10;
                actualScale--;
            }
        }

        int digits = 0;
        while (mantissa != 0)
        {
            mantissa /= 10;
            digits++;
        }

        int integerDigits = digits - actualScale;
        return actualScale <= scale && integerDigits <= precision - scale;
    }
}

public static class BaselineSetRules
{
    public static bool In<TValue>(TValue value, params TValue[] values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return value is null || Contains(value, values);
    }

    private static bool Contains<TValue>(TValue value, TValue[] values)
    {
        EqualityComparer<TValue> comparer = EqualityComparer<TValue>.Default;
        foreach (TValue candidate in values)
        {
            if (comparer.Equals(value, candidate))
            {
                return true;
            }
        }

        return false;
    }
}
