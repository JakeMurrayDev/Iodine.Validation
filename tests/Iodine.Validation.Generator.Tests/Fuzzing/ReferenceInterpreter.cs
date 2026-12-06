using System.Collections;
using System.Globalization;
using System.Text.Json;

namespace Iodine.Validation.Generator.Tests.Fuzzing;

internal readonly record struct Issue(string Path, string Code, Severity Severity, object? AttemptedValue, string? Message = null)
{
    public const string CustomTemplate = "{DisplayName} is not acceptable.";

    public static string CustomMessage(string displayName) => displayName + " is not acceptable.";

    public override string ToString() =>
        Path + ":" + Code + ":" + Severity
        + (AttemptedValue is null ? "" : "=" + Convert.ToString(AttemptedValue, CultureInfo.InvariantCulture))
        + (Message is null ? "" : " '" + Message + "'");
}

internal static class ReferenceInterpreter
{
    public const string Default = "Default";

    public static bool IsValid(ValidatorSpec spec, object instance) =>
        !Validate(spec, instance, [Default]).Exists(static i => i.Severity == Severity.Error);

    public static List<Issue> Validate(ValidatorSpec spec, object instance, IReadOnlyCollection<string> sets)
    {
        var run = new Run(spec, instance, sets);
        run.Execute();
        return run.Issues;
    }

    public static IReadOnlyCollection<string> MapSets(IReadOnlyCollection<string> requested, ValidatorSpec target)
    {
        IReadOnlyList<string> own = target.SetNames();
        return [.. requested.Select(s => own.Contains(s) ? s : Default).Distinct()];
    }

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

        return child[0] == '[' ? parent + child : parent + "." + child;
    }

    public static string Index(string collection, int index, string child) =>
        collection + "[" + index.ToString(CultureInfo.InvariantCulture) + "]"
        + (child.Length == 0 ? "" : child[0] == '[' ? child : "." + child);

    private static List<Issue> ValidateCase(ValidatorSpec spec, CaseBranch branch, object instance, IReadOnlyCollection<string> sets, string[] enclosingSets)
    {
        var run = new Run(spec with { ModelType = branch.TypeName, Nodes = branch.Children }, instance, sets, enclosingSets);
        run.Execute();
        return run.Issues;
    }

    private sealed class Run(ValidatorSpec spec, object instance, IReadOnlyCollection<string> sets, string[]? enclosingSets = null)
    {
        private readonly List<(ObjectNode Rule, bool Active)> _objectRules = [];
        private bool _stopped;

        public List<Issue> Issues { get; } = [];

        private int ErrorCount => Issues.Count(static i => i.Severity == Severity.Error);

        public void Execute()
        {
            Walk(spec.Nodes, enclosingSets ?? [Default], conditionsHold: true);
            if (_stopped)
            {
                return;
            }

            bool propertiesValid = ErrorCount == 0;
            foreach ((ObjectNode rule, bool active) in _objectRules)
            {
                if (!active || (!rule.EvenIfPropertiesInvalid && !propertiesValid) || rule.Predicate.Eval(instance))
                {
                    continue;
                }

                string? message = rule.WithMessage is null ? null : Issue.CustomMessage(rule.WithName ?? spec.ModelType);
                Issues.Add(new Issue("", rule.Code, rule.Severity, spec.IncludeValues ? instance : null, message));
                if (spec.StopOnFirstFailure && rule.Severity == Severity.Error)
                {
                    return;
                }
            }
        }

        private void Walk(Node[] nodes, string[] enclosingSets, bool conditionsHold)
        {
            foreach (Node node in nodes)
            {
                if (_stopped)
                {
                    return;
                }

                bool active = conditionsHold && enclosingSets.All(sets.Contains);
                switch (node)
                {
                    case ChainNode chain:
                        if (active)
                        {
                            RunChain(chain);
                            _stopped = spec.StopOnFirstFailure && ErrorCount != 0;
                        }

                        break;
                    case ObjectNode rule:
                        _objectRules.Add((rule, active));
                        break;
                    case BlockNode block:
                        Walk(block.Children, enclosingSets, conditionsHold && block.Condition.Holds(instance));
                        break;
                    case SetNode inner:
                        Walk(inner.Children, enclosingSets is [Default] ? [inner.Name] : [.. enclosingSets, inner.Name], conditionsHold);
                        break;
                    case CaseNode caseNode:
                        if (conditionsHold && caseNode.Cases.Match(instance, out object? caseValue) is { } branch)
                        {
                            Issues.AddRange(ValidateCase(spec, branch, caseValue!, sets, enclosingSets));
                            _stopped = spec.StopOnFirstFailure && ErrorCount != 0;
                        }

                        break;
                    case IncludeNode include:
                        if (active)
                        {
                            Issues.AddRange(Validate(include.Validator, instance, MapSets(sets, include.Validator)));
                            _stopped = spec.StopOnFirstFailure && ErrorCount != 0;
                        }

                        break;
                }
            }
        }

        private void RunChain(ChainNode chain)
        {
            Reach reach = chain.Target.Read(instance);
            if (!reach.Reached || !chain.Conditions.All(c => c.Holds(instance)))
            {
                return;
            }

            string path = string.Join(".", chain.Target.Segments.Select(Name));
            if (!chain.ForEach)
            {
                RunRules(chain, reach.Value, path, null);
                return;
            }

            if (reach.Value is not IEnumerable items)
            {
                return;
            }

            int index = 0;
            foreach (object? item in items)
            {
                RunRules(chain, item, path, index);
                index++;
            }
        }

        private void RunRules(ChainNode chain, object? value, string path, int? index)
        {
            bool includeValue = chain.IncludeValue || spec.IncludeValues;
            foreach (ChainRule rule in chain.Rules)
            {
                if (rule.Call.Cases is { } cases)
                {
                    if (cases.Match(value, out object? caseValue) is not { } branch)
                    {
                        continue;
                    }

                    List<Issue> nested = ValidateCase(spec, branch, caseValue!, sets, []);
                    foreach (Issue issue in nested)
                    {
                        string nestedPath = index is { } i ? Index(path, i, issue.Path) : Combine(path, issue.Path);
                        Issues.Add(issue with { Path = nestedPath });
                    }

                    if (!chain.Continue && nested.Exists(static i => i.Severity == Severity.Error))
                    {
                        return;
                    }

                    continue;
                }

                if (rule.Call.Child is { } child)
                {
                    if (value is null)
                    {
                        continue;
                    }

                    List<Issue> nested = Validate(child, value, MapSets(sets, child));
                    foreach (Issue issue in nested)
                    {
                        string nestedPath = index is { } i ? Index(path, i, issue.Path) : Combine(path, issue.Path);
                        Issues.Add(issue with { Path = nestedPath });
                    }

                    if (!chain.Continue && nested.Exists(static i => i.Severity == Severity.Error))
                    {
                        return;
                    }

                    continue;
                }

                if (rule.Call.Passes!(instance, value))
                {
                    continue;
                }

                string issuePath = index is { } position ? Index(path, position, "") : path;
                string? message = rule.WithMessage is null ? null : Issue.CustomMessage(chain.WithName ?? chain.Target.Segments[^1]);
                Issues.Add(new Issue(issuePath, rule.Code, rule.Severity, includeValue ? value : null, message));
                if (!chain.Continue && rule.Severity == Severity.Error)
                {
                    return;
                }
            }
        }

        private string Name(string segment) => spec.CamelCase ? JsonNamingPolicy.CamelCase.ConvertName(segment) : segment;
    }
}
