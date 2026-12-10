using System.Text;
using Microsoft.CodeAnalysis.CSharp;

namespace Iodine.Validation.Generator;

internal sealed class CodeWriter
{
    private const int IndentSize = 4;

    private readonly StringBuilder _builder = new();
    private int _indent;

    public CodeWriter(int indent = 0) => _indent = indent;

    public int Indent => _indent;

    public bool IsEmpty => _builder.Length == 0;

    public static string Literal(string value) => SymbolDisplay.FormatLiteral(value, quote: true);

    public static string Identifier(string name) =>
        SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None ? name : "@" + name;

    public CodeWriter Line(string text)
    {
        _builder.Append(' ', _indent * IndentSize).Append(text).Append('\n');
        return this;
    }

    public CodeWriter Line()
    {
        _builder.Append('\n');
        return this;
    }

    public CodeWriter Open(string header)
    {
        Line(header);
        return Open();
    }

    public CodeWriter Open()
    {
        Line("{");
        _indent++;
        return this;
    }

    public CodeWriter Close(string suffix = "")
    {
        _indent--;
        return Line("}" + suffix);
    }

    public CodeWriter Append(CodeWriter other)
    {
        _builder.Append(other._builder);
        return this;
    }

    public CodeWriter Nested() => new(_indent + 1);

    public override string ToString() => _builder.ToString();
}
