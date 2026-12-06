using System.Globalization;
using System.Text;

namespace Iodine.Validation.Generator.Tests.Fuzzing;

internal enum ValueKind
{
    String,
    Int,
    NullableInt,
    NullableDecimal,
    NullableDate,
    NullableColor,
    Access,
    Decimal,
    Date,
    Color,
    Inner,
    Item,
    ItemList,
    TagArray,
    PartList,
    LabelSequence,
    Pet,
    Choice,
    Slot,
}

internal readonly record struct Reach(bool Reached, object? Value);

internal sealed record Member(string Selector, string[] Segments, ValueKind Kind, Func<object, Reach> Read)
{
    public override string ToString() => Selector;
}

internal sealed record Predicate(string Source, Func<object, bool> Eval)
{
    public override string ToString() => Source;
}

internal sealed record Condition(Predicate Predicate, bool Unless)
{
    public string Method => Unless ? "Unless" : "When";

    public bool Holds(object instance) => Predicate.Eval(instance) != Unless;
}

internal sealed record RuleCall(string Call, string Code, Func<object, object?, bool>? Passes, ValidatorSpec? Child, CaseSwitch? Cases = null, bool IsAsync = false)
{
    public override string ToString() => Call;
}

internal sealed record ChainRule(RuleCall Call, Severity Severity, string? WithCode, string? WithMessage)
{
    public string Code => WithCode ?? Call.Code;
}

internal abstract record Node;

internal sealed record ChainNode(
    Member Target,
    bool ForEach,
    Condition[] Conditions,
    ChainRule[] Rules,
    bool Continue,
    bool IncludeValue,
    string? WithName,
    bool EvenIfInvalid = false,
    int MaxDegree = 0) : Node
{
    public bool IsAsync => Rules.Any(static r => r.Call.IsAsync);
}

internal sealed record ObjectNode(
    Predicate Predicate,
    Severity Severity,
    string? WithCode,
    string? WithMessage,
    string? WithName,
    bool EvenIfPropertiesInvalid) : Node
{
    public string Code => WithCode ?? "Must";
}

internal sealed record BlockNode(Condition Condition, Node[] Children) : Node;

internal sealed record SetNode(string Name, Node[] Children) : Node;

internal sealed record IncludeNode(ValidatorSpec Validator) : Node;

internal sealed record CaseBranch(Type Type, Node[] Children)
{
    public string TypeName => Type.Name;

    public string ToSource(string parameter) => "Case<" + (Type == typeof(int) ? "int" : TypeName) + ">(" + (Children.Length == 0 ? "_" : parameter) + " =>";
}

internal sealed record CaseSwitch(Func<object?, object?> Subject, CaseBranch[] Branches)
{
    public CaseBranch? Match(object? value, out object? caseValue)
    {
        caseValue = value is null ? null : Subject(value);
        foreach (CaseBranch branch in Branches)
        {
            if (branch.Type.IsInstanceOfType(caseValue))
            {
                return branch;
            }
        }

        return null;
    }
}

internal sealed record CaseNode(CaseSwitch Cases) : Node;

internal sealed record ParallelNode(ChainNode[] Chains) : Node;

internal sealed record ValidatorSpec(
    string ClassName,
    string ModelType,
    bool StopOnFirstFailure,
    bool CamelCase,
    bool IncludeValues,
    Node[] Nodes,
    string? Helpers = null,
    bool ParallelExecution = false)
{
    public bool IsAsync => HasAsync(Nodes);

    public static bool HasAsync(IEnumerable<Node> nodes) => nodes.Any(static node => node switch
    {
        ChainNode chain => chain.IsAsync,
        BlockNode block => HasAsync(block.Children),
        SetNode set => HasAsync(set.Children),
        ParallelNode parallel => HasAsync(parallel.Chains),
        _ => false,
    });

    public IReadOnlyList<string> SetNames()
    {
        var names = new List<string>();
        Collect(Nodes, names);
        return names;
    }

    public string Render()
    {
        var sb = new StringBuilder();
        var settings = new List<string>();
        if (StopOnFirstFailure)
        {
            settings.Add("StopOnFirstFailure = true");
        }

        if (CamelCase)
        {
            settings.Add("PathNaming = PathNaming.CamelCase");
        }

        if (IncludeValues)
        {
            settings.Add("IncludeValues = true");
        }

        if (ParallelExecution)
        {
            settings.Add("AsyncExecution = AsyncExecution.Parallel");
        }

        sb.AppendLine(settings.Count == 0 ? "[Validator]" : "[Validator(" + string.Join(", ", settings) + ")]");
        sb.Append("public sealed partial class ").Append(ClassName).Append(" : Validator<").Append(ModelType).AppendLine(">");
        sb.AppendLine("{");
        sb.Append("    static void Rules(RuleSet<").Append(ModelType).AppendLine("> r)");
        sb.AppendLine("    {");
        foreach (Node node in Nodes)
        {
            Statement(sb, node, "r", 2);
        }

        sb.AppendLine("    }");
        if (Helpers is not null)
        {
            sb.AppendLine();
            sb.AppendLine(Helpers);
        }

        sb.AppendLine("}");
        return sb.ToString();
    }

    public static string Literal(string text) => "\"" + text + "\"";

    public static string Literal(decimal value) => value.ToString(CultureInfo.InvariantCulture) + "m";

    private static void Collect(Node[] nodes, List<string> names)
    {
        foreach (Node node in nodes)
        {
            switch (node)
            {
                case SetNode set:
                    if (!names.Contains(set.Name))
                    {
                        names.Add(set.Name);
                    }

                    Collect(set.Children, names);
                    break;
                case BlockNode block:
                    Collect(block.Children, names);
                    break;
            }
        }
    }

    private static void Statement(StringBuilder sb, Node node, string parameter, int depth)
    {
        string indent = new(' ', depth * 4);
        string inner = "b" + depth;
        switch (node)
        {
            case ChainNode chain:
                sb.Append(indent).Append(parameter).Append('.').Append(chain.ForEach ? "RuleForEach" : "RuleFor").Append("(x => ").Append(chain.Target.Selector).Append(')');
                foreach (Condition condition in chain.Conditions)
                {
                    sb.Append('.').Append(condition.Method).Append("(").Append(condition.Predicate.Source).Append(')');
                }

                foreach (ChainRule rule in chain.Rules)
                {
                    if (rule.Call.Cases is { } cases)
                    {
                        foreach (CaseBranch branch in cases.Branches)
                        {
                            sb.AppendLine().Append(indent).Append("    .").Append(branch.ToSource("c" + depth)).AppendLine();
                            Block(sb, branch.Children, "c" + depth, depth + 1, "})");
                            sb.Length -= Environment.NewLine.Length;
                        }

                        continue;
                    }

                    sb.Append('.').Append(rule.Call.Call);
                    AppendModifiers(sb, rule.Severity, rule.WithCode, rule.WithMessage);
                }

                if (chain.Continue)
                {
                    sb.Append(".Cascade(Cascade.Continue)");
                }

                if (chain.IncludeValue)
                {
                    sb.Append(".IncludeValue()");
                }

                if (chain.WithName is not null)
                {
                    sb.Append(".WithName(").Append(Literal(chain.WithName)).Append(')');
                }

                if (chain.EvenIfInvalid)
                {
                    sb.Append(".EvenIfInvalid()");
                }

                if (chain.MaxDegree > 0)
                {
                    sb.Append(".InParallel(").Append(chain.MaxDegree).Append(')');
                }

                sb.AppendLine(";");
                break;

            case ParallelNode parallel:
                sb.Append(indent).Append(parameter).Append(".Parallel(").Append(inner).AppendLine(" =>");
                Block(sb, parallel.Chains, inner, depth);
                break;

            case ObjectNode rule:
                sb.Append(indent).Append(parameter).Append(".Must(").Append(rule.Predicate.Source).Append(')');
                AppendModifiers(sb, rule.Severity, rule.WithCode, rule.WithMessage);
                if (rule.WithName is not null)
                {
                    sb.Append(".WithName(").Append(Literal(rule.WithName)).Append(')');
                }

                if (rule.EvenIfPropertiesInvalid)
                {
                    sb.Append(".EvenIfPropertiesInvalid()");
                }

                sb.AppendLine(";");
                break;

            case BlockNode block:
                sb.Append(indent).Append(parameter).Append('.').Append(block.Condition.Method).Append("(").Append(block.Condition.Predicate.Source).Append(", ").Append(inner).AppendLine(" =>");
                Block(sb, block.Children, inner, depth);
                break;

            case SetNode set:
                sb.Append(indent).Append(parameter).Append(".RuleSet(Sets.").Append(set.Name).Append(", ").Append(inner).AppendLine(" =>");
                Block(sb, set.Children, inner, depth);
                break;

            case IncludeNode include:
                sb.Append(indent).Append(parameter).Append(".Include<").Append(include.Validator.ClassName).AppendLine(">();");
                break;

            case CaseNode caseNode:
                foreach (CaseBranch branch in caseNode.Cases.Branches)
                {
                    sb.Append(indent).Append(parameter).Append('.').Append(branch.ToSource("c" + depth)).AppendLine();
                    Block(sb, branch.Children, "c" + depth, depth);
                }

                break;
        }
    }

    private static void Block(StringBuilder sb, Node[] children, string parameter, int depth, string terminator = "});")
    {
        string indent = new(' ', depth * 4);
        sb.Append(indent).AppendLine("{");
        foreach (Node child in children)
        {
            Statement(sb, child, parameter, depth + 1);
        }

        sb.Append(indent).AppendLine(terminator);
    }

    private static void AppendModifiers(StringBuilder sb, Severity severity, string? code, string? message)
    {
        if (severity != Severity.Error)
        {
            sb.Append(".WithSeverity(Severity.").Append(severity).Append(')');
        }

        if (code is not null)
        {
            sb.Append(".WithCode(").Append(Literal(code)).Append(')');
        }

        if (message is not null)
        {
            sb.Append(".WithMessage(").Append(Literal(message)).Append(')');
        }
    }
}
