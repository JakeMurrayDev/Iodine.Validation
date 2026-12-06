using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Iodine.Validation.Generator;

internal sealed class ProtoNames
{
    private const string DescriptorProperty = "Descriptor";
    private const string MessageTypes = "MessageTypes";
    private const string NestedTypes = "NestedTypes";
    private const string FromBase64String = "FromBase64String";

    private readonly Compilation _compilation;
    private readonly CancellationToken _cancellationToken;
    private readonly Dictionary<INamedTypeSymbol, byte[]?> _files = new(SymbolEqualityComparer.Default);
    private readonly Dictionary<INamedTypeSymbol, byte[]?> _messages = new(SymbolEqualityComparer.Default);
    private readonly Dictionary<INamedTypeSymbol, Dictionary<int, ProtoField>?> _fields = new(SymbolEqualityComparer.Default);

    public ProtoNames(Compilation compilation, CancellationToken cancellationToken)
    {
        _compilation = compilation;
        _cancellationToken = cancellationToken;
    }

    public string? FieldName(ISymbol member) => Field(member, json: false);

    public string? JsonName(ISymbol member) => Field(member, json: true);

    public static string DerivedFieldName(ISymbol member)
    {
        string name = member.Name;
        if (name.Length > 1 && name == member.ContainingType.Name + "_")
        {
            name = name.Substring(0, name.Length - 1);
        }

        return DerivedFieldName(name);
    }

    public static string DerivedFieldName(string name)
    {
        var sb = new StringBuilder(name.Length + 4);
        for (int i = 0; i < name.Length; i++)
        {
            char c = name[i];
            if (char.IsUpper(c))
            {
                if (i > 0)
                {
                    sb.Append('_');
                }

                sb.Append(char.ToLowerInvariant(c));
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }

    public static string DefaultJsonName(string fieldName)
    {
        var sb = new StringBuilder(fieldName.Length);
        bool capitalize = false;
        foreach (char c in fieldName)
        {
            if (c == '_')
            {
                capitalize = true;
            }
            else if (capitalize)
            {
                sb.Append(char.ToUpperInvariant(c));
                capitalize = false;
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }

    public ProtoField? Descriptor(ISymbol member)
    {
        if (!ProtoSymbols.IsField(member) || ProtoSymbols.FieldNumber(member) is not { } number || Fields(member.ContainingType) is not { } fields)
        {
            return null;
        }

        return fields.TryGetValue(number, out ProtoField? field) ? field : null;
    }

    private string? Field(ISymbol member, bool json)
    {
        if (ProtoSymbols.OneofName(member) is { } oneof)
        {
            string oneofName = DerivedFieldName(oneof);
            return json ? DefaultJsonName(oneofName) : oneofName;
        }

        if (!ProtoSymbols.IsField(member) || ProtoSymbols.FieldNumber(member) is not { } number)
        {
            return null;
        }

        ProtoField? field = null;
        if (Fields(member.ContainingType) is { } fields)
        {
            fields.TryGetValue(number, out field);
        }

        string name = field?.Name ?? DerivedFieldName(member);
        return json ? field?.JsonName ?? DefaultJsonName(name) : name;
    }

    private Dictionary<int, ProtoField>? Fields(INamedTypeSymbol message)
    {
        if (!_fields.TryGetValue(message, out Dictionary<int, ProtoField>? fields))
        {
            fields = Message(message) is { } bytes ? DescriptorReader.Fields(bytes) : null;
            _fields[message] = fields;
        }

        return fields;
    }

    private byte[]? Message(INamedTypeSymbol message)
    {
        if (_messages.TryGetValue(message, out byte[]? bytes))
        {
            return bytes;
        }

        _messages[message] = null;
        bytes = ResolveMessage(message);
        _messages[message] = bytes;
        return bytes;
    }

    private byte[]? ResolveMessage(INamedTypeSymbol message)
    {
        IPropertySymbol? property = message.GetMembers(DescriptorProperty).OfType<IPropertySymbol>().FirstOrDefault(static p => p.IsStatic);
        if (property?.DeclaringSyntaxReferences.FirstOrDefault() is not { } reference
            || !_compilation.ContainsSyntaxTree(reference.SyntaxTree)
            || reference.GetSyntax(_cancellationToken) is not PropertyDeclarationSyntax syntax)
        {
            return null;
        }

        ElementAccessExpressionSyntax? access = syntax.DescendantNodes().OfType<ElementAccessExpressionSyntax>().FirstOrDefault();
        if (access is not
            {
                Expression: MemberAccessExpressionSyntax
                {
                    Name.Identifier.ValueText: var collection,
                    Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: DescriptorProperty, Expression: var owner },
                },
                ArgumentList.Arguments: { Count: 1 } arguments,
            }
            || arguments[0].Expression is not LiteralExpressionSyntax { Token.Value: int index })
        {
            return null;
        }

        SemanticModel model = _compilation.GetSemanticModel(syntax.SyntaxTree);
        if (model.GetSymbolInfo(owner, _cancellationToken).Symbol is not INamedTypeSymbol ownerType)
        {
            return null;
        }

        return collection switch
        {
            MessageTypes => File(ownerType) is { } file ? DescriptorReader.MessageType(file, index) : null,
            NestedTypes => Message(ownerType) is { } parent ? DescriptorReader.NestedType(parent, index) : null,
            _ => null,
        };
    }

    private byte[]? File(INamedTypeSymbol reflection)
    {
        if (!_files.TryGetValue(reflection, out byte[]? bytes))
        {
            bytes = ResolveFile(reflection);
            _files[reflection] = bytes;
        }

        return bytes;
    }

    private byte[]? ResolveFile(INamedTypeSymbol reflection)
    {
        foreach (IMethodSymbol constructor in reflection.StaticConstructors)
        {
            foreach (SyntaxReference reference in constructor.DeclaringSyntaxReferences)
            {
                if (!_compilation.ContainsSyntaxTree(reference.SyntaxTree))
                {
                    continue;
                }

                InvocationExpressionSyntax? decode = reference.GetSyntax(_cancellationToken)
                    .DescendantNodes()
                    .OfType<InvocationExpressionSyntax>()
                    .FirstOrDefault(static i => i.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: FromBase64String });
                if (decode is null)
                {
                    continue;
                }

                var text = new StringBuilder();
                foreach (SyntaxToken token in decode.ArgumentList.DescendantTokens())
                {
                    if (token.IsKind(SyntaxKind.StringLiteralToken))
                    {
                        text.Append(token.ValueText);
                    }
                }

                try
                {
                    return Convert.FromBase64String(text.ToString());
                }
                catch (FormatException)
                {
                    return null;
                }
            }
        }

        return null;
    }
}
