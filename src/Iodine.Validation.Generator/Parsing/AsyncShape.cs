using System.Collections.Generic;
using System.Collections.Immutable;

namespace Iodine.Validation.Generator;

internal static class AsyncShape
{
    public static bool MayBeAsync(IEnumerable<RuleNodeModel> nodes)
    {
        foreach (RuleNodeModel node in nodes)
        {
            if (MayBeAsync(node))
            {
                return true;
            }
        }

        return false;
    }

    public static bool MayBeAsync(ChainModel chain)
    {
        foreach (RuleCallModel rule in chain.Rules.AsImmutableArray())
        {
            if (rule.IsAsync || rule.Child is not null || (rule.Cases is { } cases && MayBeAsync(CaseNodes(cases))))
            {
                return true;
            }
        }

        return false;
    }

    public static bool DirectlyAsync(ImmutableArray<RuleNodeModel> nodes)
    {
        foreach (RuleNodeModel node in nodes)
        {
            if (node.Chain is not null)
            {
                foreach (RuleCallModel rule in node.Chain.Rules.AsImmutableArray())
                {
                    if (rule.IsAsync || (rule.Child is { IsAsync: true }))
                    {
                        return true;
                    }
                }
            }

            if (node.Include is { IsAsync: true } || DirectlyAsync(node.Children.AsImmutableArray()) || DirectlyAsync(Cases(node)))
            {
                return true;
            }
        }

        return false;
    }

    public static void References(ImmutableArray<RuleNodeModel> nodes, List<string> keys)
    {
        foreach (RuleNodeModel node in nodes)
        {
            if (node.Chain is not null)
            {
                foreach (RuleCallModel rule in node.Chain.Rules.AsImmutableArray())
                {
                    if (rule.Child is { } child && !keys.Contains(child.Key))
                    {
                        keys.Add(child.Key);
                    }
                }
            }

            if (node.Include is { } include && !keys.Contains(include.Key))
            {
                keys.Add(include.Key);
            }

            References(node.Children.AsImmutableArray(), keys);
            References(Cases(node), keys);
        }
    }

    public static ImmutableArray<RuleNodeModel> Cases(RuleNodeModel node)
    {
        ImmutableArray<RuleNodeModel>.Builder nodes = ImmutableArray.CreateBuilder<RuleNodeModel>();
        if (node.Cases is { } switchModel)
        {
            nodes.AddRange(CaseNodes(switchModel));
        }

        if (node.Chain is not null)
        {
            foreach (RuleCallModel rule in node.Chain.Rules.AsImmutableArray())
            {
                if (rule.Cases is { } cases)
                {
                    nodes.AddRange(CaseNodes(cases));
                }
            }
        }

        return nodes.ToImmutable();
    }

    public static ImmutableArray<RuleNodeModel> CaseNodes(CaseSwitchModel cases)
    {
        ImmutableArray<RuleNodeModel>.Builder nodes = ImmutableArray.CreateBuilder<RuleNodeModel>();
        foreach (CaseModel @case in cases.Cases.AsImmutableArray())
        {
            nodes.AddRange(@case.Nodes.AsImmutableArray());
        }

        return nodes.ToImmutable();
    }

    public static AsyncGraphNode Node(ValidatorModel model)
    {
        ImmutableArray<RuleNodeModel> nodes = model.Nodes.AsImmutableArray();
        var keys = new List<string>();
        if (!nodes.IsDefault)
        {
            References(nodes, keys);
        }

        keys.Sort(System.StringComparer.Ordinal);
        return new AsyncGraphNode(model.FullyQualifiedName, model.ModelType is not null && !nodes.IsDefault && DirectlyAsync(nodes), new EquatableArray<string>([.. keys]));
    }

    public static EquatableArray<string> Solve(ImmutableArray<AsyncGraphNode> nodes)
    {
        var referencedBy = new Dictionary<string, List<string>>(System.StringComparer.Ordinal);
        var pending = new Stack<string>();
        var async = new HashSet<string>(System.StringComparer.Ordinal);
        foreach (AsyncGraphNode node in nodes)
        {
            foreach (string key in node.References.AsImmutableArray())
            {
                if (!referencedBy.TryGetValue(key, out List<string>? parents))
                {
                    parents = [];
                    referencedBy[key] = parents;
                }

                parents.Add(node.Key);
            }

            if (node.DirectlyAsync && async.Add(node.Key))
            {
                pending.Push(node.Key);
            }
        }

        while (pending.Count > 0)
        {
            if (referencedBy.TryGetValue(pending.Pop(), out List<string>? parents))
            {
                foreach (string parent in parents)
                {
                    if (async.Add(parent))
                    {
                        pending.Push(parent);
                    }
                }
            }
        }

        var sorted = new List<string>(async);
        sorted.Sort(System.StringComparer.Ordinal);
        return new EquatableArray<string>([.. sorted]);
    }

    private static bool MayBeAsync(RuleNodeModel node) =>
        (node.Chain is not null && MayBeAsync(node.Chain))
        || node.Include is not null
        || MayBeAsync(node.Children.AsImmutableArray())
        || MayBeAsync(Cases(node));
}
