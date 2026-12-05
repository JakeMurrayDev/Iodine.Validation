using System;
using System.Collections.Generic;
using System.Globalization;

namespace Iodine.Validation;

internal static class ErrorShaping
{
    internal static Dictionary<string, string[]> ToDictionary(ReadOnlySpan<ValidationError> errors, IValidationMessageFormatter? formatter, CultureInfo? culture)
    {
        var ordinals = new Dictionary<string, int>(StringComparer.Ordinal);
        var paths = new List<string>();
        var counts = new List<int>();

        foreach (ValidationError error in errors)
        {
            string path = error.Path ?? string.Empty;
            if (ordinals.TryGetValue(path, out int ordinal))
            {
                counts[ordinal]++;
            }
            else
            {
                ordinals.Add(path, counts.Count);
                paths.Add(path);
                counts.Add(1);
            }
        }

        var messages = new string[counts.Count][];
        for (int i = 0; i < messages.Length; i++)
        {
            messages[i] = new string[counts[i]];
            counts[i] = 0;
        }

        foreach (ValidationError error in errors)
        {
            int ordinal = ordinals[error.Path ?? string.Empty];
            messages[ordinal][counts[ordinal]++] = error.FormatMessage(formatter, culture);
        }

        var result = new Dictionary<string, string[]>(messages.Length, StringComparer.Ordinal);
        for (int i = 0; i < messages.Length; i++)
        {
            result.Add(paths[i], messages[i]);
        }

        return result;
    }

    internal static ValidationError[] ForPath(ReadOnlySpan<ValidationError> errors, string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        int count = 0;
        foreach (ValidationError error in errors)
        {
            if (string.Equals(error.Path, path, StringComparison.Ordinal))
            {
                count++;
            }
        }

        if (count == 0)
        {
            return [];
        }

        var matches = new ValidationError[count];
        int next = 0;
        foreach (ValidationError error in errors)
        {
            if (string.Equals(error.Path, path, StringComparison.Ordinal))
            {
                matches[next++] = error;
            }
        }

        return matches;
    }

    internal static ValidationError[] ForPathPrefix(ReadOnlySpan<ValidationError> errors, string prefix)
    {
        ArgumentNullException.ThrowIfNull(prefix);

        int count = 0;
        foreach (ValidationError error in errors)
        {
            if (IsUnder(error.Path, prefix))
            {
                count++;
            }
        }

        if (count == 0)
        {
            return [];
        }

        var matches = new ValidationError[count];
        int next = 0;
        foreach (ValidationError error in errors)
        {
            if (IsUnder(error.Path, prefix))
            {
                matches[next++] = error;
            }
        }

        return matches;
    }

    private static bool IsUnder(string? path, string prefix)
    {
        if (prefix.Length == 0)
        {
            return true;
        }

        if (path is null || !path.StartsWith(prefix, StringComparison.Ordinal))
        {
            return false;
        }

        return path.Length == prefix.Length || path[prefix.Length] is '.' or '[';
    }
}
