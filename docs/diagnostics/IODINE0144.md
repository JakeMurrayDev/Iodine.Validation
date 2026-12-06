# IODINE0144: ErrorMessage placeholder has no equivalent

Severity: Warning

## Cause

The `ErrorMessage` of a lowered attribute uses a numbered placeholder that the attribute doesn't define. `IncludeDataAnnotations()` translates `{0}` to `{DisplayName}` and the attribute's other numbered placeholders to the lowered rule's named arguments (for example `{1}` of `[StringLength]` to `{Max}`). A placeholder without an equivalent is kept as written and appears literally in the message.

## Example

```csharp
public sealed class Tag
{
    [Required(ErrorMessage = "{0} needs {1}")] // IODINE0144: [Required] only defines {0}
    public string? Name { get; init; }
}
```

## How to fix

Use only the placeholders the attribute defines, or the named placeholders of the lowered rule, such as `{DisplayName}`, `{MaxLength}` or `{From}`:

```csharp
[Required(ErrorMessage = "{0} is required")]
public string? Name { get; init; }
```
