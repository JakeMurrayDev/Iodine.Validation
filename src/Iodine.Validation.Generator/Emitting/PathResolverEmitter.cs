using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text.RegularExpressions;

namespace Iodine.Validation.Generator;

/// <summary>
/// Emits a validator's <c>IValidationPathResolver&lt;T&gt;</c> implementation: the walk from an issue's path back to the
/// object and member it was reported on (ADR 0036).
/// </summary>
/// <remarks>
/// The walk mirrors how paths are built. A chain's own issues have the chain's path; a nested validator's issues are
/// prefixed with it; an element's with its index or key. Conditions and rule sets are ignored: a path that was reported
/// came from a branch that ran. The code runs only after validation failed.
/// </remarks>
internal sealed class PathResolverEmitter
{
    private const string Runtime = "global::Iodine.Validation.";
    private const string Helpers = Runtime + "ValidationPathResolution.";
    private const string Span = "global::System.ReadOnlySpan<char>";
    private const string Memory = "global::System.MemoryExtensions.";
    private const string NotNullWhen = "[global::System.Diagnostics.CodeAnalysis.NotNullWhen(true)] ";

    private static readonly Regex MemberChain = new(@"^__instance(\.@?[A-Za-z_][A-Za-z0-9_]*)*$", RegexOptions.CultureInvariant);

    private readonly List<CodeWriter> _methods = [];
    private readonly int _memberIndent;
    private int _counter;
    private int _caseMethods;

    private PathResolverEmitter(int memberIndent) => _memberIndent = memberIndent;

    public static string Interface(string modelType) => Runtime + "IValidationPathResolver<" + modelType + ">";

    public static void Write(CodeWriter w, ValidatorModel model)
    {
        var emitter = new PathResolverEmitter(w.Indent);
        w.Line();
        w.Open("bool " + Interface(model.ModelType!) + ".TryResolvePath(in " + model.ModelType + " __instance, " + Span + " __path, " + NotNullWhen + "out object? __owner, " + NotNullWhen + "out string? __member)");
        emitter.WriteBody(w, model.Nodes.AsImmutableArray());
        w.Close();
        foreach (CodeWriter method in emitter._methods)
        {
            w.Line();
            w.Append(method);
        }
    }

    private static string Literal(string value) => CodeWriter.Literal(value);

    private static string Equal(string span, string literal) => Memory + "SequenceEqual(" + span + ", " + Literal(literal) + ")";

    private static string StartsWith(string span, string literal) => Memory + "StartsWith(" + span + ", " + Literal(literal) + ")";

    private static string Success(string owner, string member) => "{ __owner = " + owner + "; __member = " + Literal(member) + "; return true; }";

    private static (string Owner, string Member)? Target(ChainModel chain)
    {
        if (chain.OwnerExpression is { } owner && chain.MemberName is { } member)
        {
            return (owner, member);
        }

        if (!MemberChain.IsMatch(chain.ValueExpression) || chain.ValueExpression == Selectors.Instance)
        {
            return null;
        }

        int dot = chain.ValueExpression.LastIndexOf('.');
        return (chain.ValueExpression.Substring(0, dot), chain.ValueExpression.Substring(dot + 1).TrimStart('@'));
    }

    private void WriteBody(CodeWriter w, ImmutableArray<RuleNodeModel> nodes)
    {
        w.Open("if (__path.IsEmpty && (object?)__instance is { } __root)");
        w.Line("__owner = __root;");
        w.Line("__member = \"\";");
        w.Line("return true;");
        w.Close();
        WriteNodes(w, nodes);
        w.Line("return " + Helpers + "Fail(out __owner, out __member);");
    }

    private void WriteNodes(CodeWriter w, ImmutableArray<RuleNodeModel> nodes)
    {
        foreach (RuleNodeModel node in nodes)
        {
            switch (node.Kind)
            {
                case RuleNodeKind.Chain when node.Chain is not null:
                    WriteChain(w, node.Chain);
                    break;
                case RuleNodeKind.Condition:
                case RuleNodeKind.RuleSet:
                case RuleNodeKind.Parallel:
                    WriteNodes(w, node.Children.AsImmutableArray());
                    break;
                case RuleNodeKind.Include when node.Include is not null:
                    w.Open("if (" + Helpers + "Resolve(" + node.Include.Accessor + ", __instance, __path, out __owner, out __member))");
                    w.Line("return true;");
                    w.Close();
                    break;
                case RuleNodeKind.Cases when node.Cases is not null:
                    WriteCases(w, node.Cases, Selectors.Instance, "__path");
                    break;
            }
        }
    }

    private void WriteChain(CodeWriter w, ChainModel chain)
    {
        (string Owner, string Member)? target = Target(chain);
        var guards = new List<string>();
        foreach (string guard in chain.NullGuards.AsImmutableArray())
        {
            guards.Add(guard + " is not null");
        }

        string guarded = guards.Count == 0 ? "" : " && " + string.Join(" && ", guards);
        bool simple = MemberChain.IsMatch(chain.ValueExpression);
        var nested = new List<RuleCallModel>();
        foreach (RuleCallModel rule in chain.Rules.AsImmutableArray())
        {
            if (rule.Kind != RuleCallKind.Check)
            {
                nested.Add(rule);
            }
        }

        if (!chain.IsForEach)
        {
            if (target is { } own)
            {
                string owner = "__o" + _counter++;
                w.Line("if (" + Equal("__path", chain.Path) + guarded + " && (object?)" + own.Owner + " is { } " + owner + ") " + Success(owner, own.Member));
            }

            if (nested.Count == 0 || !simple)
            {
                return;
            }

            string rest = chain.Path.Length == 0 ? "__path" : "__path.Slice(" + (chain.Path.Length + 1) + ")";
            string prefix = chain.Path.Length == 0 ? "true" : StartsWith("__path", chain.Path + ".");
            string value = "__v" + _counter++;
            w.Open("if (" + prefix + guarded + " && " + chain.ValueExpression + " is { } " + value + ")");
            WriteNested(w, nested, value, rest);
            w.Close();
            return;
        }

        if (!simple)
        {
            return;
        }

        bool map = chain.CollectionKind is CollectionKind.MapEntries or CollectionKind.MapValues;
        string items = "__items" + _counter++;
        string after = "__after" + _counter++;
        string selector = "__path.Slice(" + chain.Path.Length + ")";
        w.Open("if (" + StartsWith("__path", chain.Path + "[") + guarded + " && " + chain.ValueExpression + " is { } " + items + ")");
        string key = "__key" + _counter++;
        string index = "__index" + _counter++;
        w.Open(map
            ? "if (" + Helpers + "TryReadKey(" + selector + ", out " + Span + " " + key + ", out " + Span + " " + after + "))"
            : "if (" + Helpers + "TryReadIndex(" + selector + ", out int " + index + ", out " + Span + " " + after + "))");
        if (target is { } element)
        {
            string owner = "__o" + _counter++;
            w.Line("if (" + after + ".IsEmpty && (object?)" + element.Owner + " is { } " + owner + ") " + Success(owner, element.Member));
        }

        bool entries = chain.CollectionKind == CollectionKind.MapEntries;
        if (nested.Count != 0 && !entries)
        {
            string found = "__e" + _counter++;
            string value = "__v" + _counter++;
            string fetch = map
                ? Helpers + "TryGetEntry(" + items + ", " + key + ", out var " + found + ")"
                : Helpers + "TryGetElement(" + items + ", " + index + ", out var " + found + ")";
            w.Open("if (" + after + ".Length > 1 && " + after + "[0] == '.' && " + fetch + " && " + found + " is { } " + value + ")");
            WriteNested(w, nested, value, after + ".Slice(1)");
            w.Close();
        }

        w.Close();
        w.Close();
    }

    private void WriteNested(CodeWriter w, List<RuleCallModel> rules, string value, string rest)
    {
        foreach (RuleCallModel rule in rules)
        {
            if (rule.Kind == RuleCallKind.Child && rule.Child is { } child)
            {
                w.Open("if (" + Helpers + "Resolve(" + child.Accessor + ", " + value + ", " + rest + ", out __owner, out __member))");
                w.Line("return true;");
                w.Close();
            }
            else if (rule.Kind == RuleCallKind.Cases && rule.Cases is { } cases)
            {
                WriteCases(w, cases, value, rest);
            }
        }
    }

    private void WriteCases(CodeWriter w, CaseSwitchModel model, string subject, string path)
    {
        if (model.UnwrapNull)
        {
            string unwrapped = "__u" + _counter++;
            w.Open("if (" + subject + " is { } " + unwrapped + ")");
            subject = unwrapped;
        }

        foreach (CaseModel @case in model.Cases.AsImmutableArray())
        {
            string method = CaseMethod(@case);
            string variable = "__c" + _counter++;
            string test = @case.Dispatch switch
            {
                CaseDispatch.UnionTryGetValue => subject + ".TryGetValue(out " + @case.CaseType + " " + variable + ")",
                CaseDispatch.UnionValue => subject + ".Value is " + @case.CaseType + " " + variable,
                _ => subject + " is " + @case.CaseType + " " + variable,
            };

            w.Open("if (" + test + " && " + method + "(in " + variable + ", " + path + ", out __owner, out __member))");
            w.Line("return true;");
            w.Close();
        }

        if (model.UnwrapNull)
        {
            w.Close();
        }
    }

    private string CaseMethod(CaseModel @case)
    {
        string name = "__ResolvePathCase" + _caseMethods++;
        var method = new CodeWriter(_memberIndent);
        method.Open("private bool " + name + "(in " + @case.CaseType + " __instance, " + Span + " __path, " + NotNullWhen + "out object? __owner, " + NotNullWhen + "out string? __member)");
        WriteBody(method, @case.Nodes.AsImmutableArray());
        method.Close();
        _methods.Add(method);
        return name;
    }
}
