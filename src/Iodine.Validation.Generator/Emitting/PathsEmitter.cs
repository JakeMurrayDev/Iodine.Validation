using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;

namespace Iodine.Validation.Generator;

internal static class PathsEmitter
{
    public const string ClassName = "Paths";

    private const string ValidationPath = "global::Iodine.Validation.ValidationPath";

    public static void Write(CodeWriter w, ImmutableArray<RuleNodeModel> nodes)
    {
        var collector = new Collector();
        Collect(nodes, "", "", collector);

        w.Line();
        w.Line("/// <summary>");
        w.Line("/// Provides the paths of the issues the validator reports, following its path naming, so code can look issues up without building strings.");
        w.Line("/// </summary>");
        w.Line("/// <remarks>");
        w.Line("/// Paths of a nested validator are in that validator's <c>Paths</c>; join them to a constant here with <c>.</c>, or to an element path with the <c>At</c> method of the collection.");
        w.Line("/// </remarks>");
        w.Open("public static class " + ClassName);
        bool first = true;
        foreach (Entry entry in collector.Entries)
        {
            if (!first)
            {
                w.Line();
            }

            first = false;
            switch (entry.Kind)
            {
                case EntryKind.Constant:
                    WriteConstant(w, entry);
                    break;
                case EntryKind.Indexed:
                    WriteIndexed(w, entry);
                    break;
                default:
                    WriteKeyed(w, entry);
                    break;
            }
        }

        w.Close();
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

    private static void Collect(ImmutableArray<RuleNodeModel> nodes, string namePrefix, string pathPrefix, Collector collector)
    {
        foreach (RuleNodeModel node in nodes)
        {
            if (node.Chain is { } chain)
            {
                CollectChain(chain, namePrefix, pathPrefix, collector);
            }

            Collect(node.Children.AsImmutableArray(), namePrefix, pathPrefix, collector);
            CollectCases(node.Cases, namePrefix, pathPrefix, collector);
        }
    }

    private static void CollectChain(ChainModel chain, string namePrefix, string pathPrefix, Collector collector)
    {
        string name = chain.PathName.Length == 0 ? namePrefix : Join(namePrefix, chain.PathName);
        string path = Combine(pathPrefix, chain.Path);
        if (chain.PathName.Length != 0)
        {
            collector.Add(EntryKind.Constant, name, path);
            if (chain.IsForEach)
            {
                bool keyed = chain.CollectionKind is CollectionKind.MapEntries or CollectionKind.MapValues;
                collector.Add(keyed ? EntryKind.Keyed : EntryKind.Indexed, name + "At", path);
            }
        }

        if (chain.IsForEach)
        {
            return;
        }

        foreach (RuleCallModel rule in chain.Rules.AsImmutableArray())
        {
            CollectCases(rule.Cases, name, path, collector);
        }
    }

    private static void CollectCases(CaseSwitchModel? cases, string namePrefix, string pathPrefix, Collector collector)
    {
        if (cases is null)
        {
            return;
        }

        foreach (CaseModel @case in cases.Cases.AsImmutableArray())
        {
            Collect(@case.Nodes.AsImmutableArray(), namePrefix, pathPrefix, collector);
        }
    }

    private static string Join(string prefix, string name) => prefix.Length == 0 ? name : prefix + "_" + name;

    private static void WriteConstant(CodeWriter w, Entry entry)
    {
        w.Line("/// <summary>");
        w.Line("/// The path <c>" + Xml(entry.Path) + "</c>.");
        w.Line("/// </summary>");
        w.Line("public const string " + entry.Name + " = " + CodeWriter.Literal(entry.Path) + ";");
    }

    private static void WriteIndexed(CodeWriter w, Entry entry)
    {
        string element = ValidationPath + ".Index(" + CodeWriter.Literal(entry.Path) + ", index)";
        w.Line("/// <summary>");
        w.Line("/// Builds the path of an element of <c>" + Xml(entry.Path) + "</c>, such as <c>" + Xml(entry.Path) + "[2]</c>. Allocates the path.");
        w.Line("/// </summary>");
        w.Line("/// <param name=\"index\">The index of the element.</param>");
        w.Line("/// <returns>The path of the element.</returns>");
        w.Line("public static string " + entry.Name + "(int index) => " + element + ";");
        w.Line();
        w.Line("/// <summary>");
        w.Line("/// Builds a path inside an element of <c>" + Xml(entry.Path) + "</c>, such as <c>" + Xml(entry.Path) + "[2].Name</c>. Allocates the path.");
        w.Line("/// </summary>");
        w.Line("/// <param name=\"index\">The index of the element.</param>");
        w.Line("/// <param name=\"path\">The path inside the element, such as a constant of the element validator's <c>Paths</c>.</param>");
        w.Line("/// <returns>The path inside the element.</returns>");
        w.Line("public static string " + entry.Name + "(int index, string path) => " + ValidationPath + ".Combine(" + element + ", path);");
    }

    private static void WriteKeyed(CodeWriter w, Entry entry)
    {
        string element = ValidationPath + ".Key(" + CodeWriter.Literal(entry.Path) + ", key)";
        w.Line("/// <summary>");
        w.Line("/// Builds the path of an entry of <c>" + Xml(entry.Path) + "</c>, such as <c>" + Xml(entry.Path) + "[\"key\"]</c>. Allocates the path.");
        w.Line("/// </summary>");
        w.Line("/// <typeparam name=\"TKey\">The type of the key.</typeparam>");
        w.Line("/// <param name=\"key\">The key of the entry.</param>");
        w.Line("/// <returns>The path of the entry.</returns>");
        w.Line("public static string " + entry.Name + "<TKey>(TKey key) where TKey : notnull => " + element + ";");
        w.Line();
        w.Line("/// <summary>");
        w.Line("/// Builds a path inside an entry of <c>" + Xml(entry.Path) + "</c>, such as <c>" + Xml(entry.Path) + "[\"key\"].Name</c>. Allocates the path.");
        w.Line("/// </summary>");
        w.Line("/// <typeparam name=\"TKey\">The type of the key.</typeparam>");
        w.Line("/// <param name=\"key\">The key of the entry.</param>");
        w.Line("/// <param name=\"path\">The path inside the entry, such as a constant of the value validator's <c>Paths</c>.</param>");
        w.Line("/// <returns>The path inside the entry.</returns>");
        w.Line("public static string " + entry.Name + "<TKey>(TKey key, string path) where TKey : notnull => " + ValidationPath + ".Combine(" + element + ", path);");
    }

    private static string Xml(string text) => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    private enum EntryKind
    {
        Constant,
        Indexed,
        Keyed,
    }

    private sealed class Entry(EntryKind kind, string name, string path)
    {
        public EntryKind Kind { get; } = kind;

        public string Name { get; } = name;

        public string Path { get; } = path;
    }

    private sealed class Collector
    {
        private readonly Dictionary<string, (EntryKind Kind, string Path)> _names = new(System.StringComparer.Ordinal)
        {
            [ClassName] = (EntryKind.Constant, "\0"),
        };

        public List<Entry> Entries { get; } = [];

        public void Add(EntryKind kind, string name, string path)
        {
            string candidate = name;
            for (int suffix = 2; _names.TryGetValue(candidate, out (EntryKind Kind, string Path) taken); suffix++)
            {
                if (taken.Kind == kind && taken.Path == path)
                {
                    return;
                }

                candidate = name + "_" + suffix.ToString(CultureInfo.InvariantCulture);
            }

            _names.Add(candidate, (kind, path));
            Entries.Add(new Entry(kind, CodeWriter.Identifier(candidate), path));
        }
    }
}
