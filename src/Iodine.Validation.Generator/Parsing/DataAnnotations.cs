using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;

namespace Iodine.Validation.Generator;

internal static class DataAnnotations
{
    private const string Namespace = "System.ComponentModel.DataAnnotations.";
    private const string ValidationAttribute = Namespace + "ValidationAttribute";
    private const string DataTypeAttribute = Namespace + "DataTypeAttribute";
    private const string ValidatableObject = Namespace + "IValidatableObject";
    private const string DisplayNameAttribute = "System.ComponentModel.DisplayNameAttribute";
    private const string Regex = "global::System.Text.RegularExpressions.Regex";
    private const int DefaultMatchTimeout = 2000;

    public static ImmutableArray<RuleNodeModel> Lower(ParserContext context, FluentCall call)
    {
        var nodes = ImmutableArray.CreateBuilder<RuleNodeModel>();
        ITypeSymbol model = context.ModelType;
        string modelName = model.ToDisplayString();
        Location location = call.Invocation.GetLocation();

        if (Symbols.SelfAndBases(model).Concat(model.AllInterfaces).Any(static t => Symbols.Is(t, ValidatableObject)))
        {
            context.Report(DiagnosticDescriptors.ValidatableObjectNotCalled, location, modelName);
        }

        foreach (ITypeSymbol type in Symbols.SelfAndBases(model))
        {
            foreach (AttributeData attribute in type.GetAttributes().Where(IsValidationAttribute))
            {
                context.Report(DiagnosticDescriptors.ValidationAttributeNotLowered, location, AttributeName(attribute), type.ToDisplayString());
            }
        }

        bool sawAttribute = false;
        foreach (IPropertySymbol property in Properties(model))
        {
            context.CancellationToken.ThrowIfCancellationRequested();
            ImmutableArray<AttributeData> attributes = Attributes(property);
            List<AttributeData> validation = [.. attributes.Where(IsValidationAttribute).OrderBy(static a => Symbols.Is(a.AttributeClass, Namespace + "RequiredAttribute") ? 0 : 1)];
            if (validation.Count == 0)
            {
                continue;
            }

            sawAttribute = true;
            var member = new Member(context, property, attributes, location);
            ChainModel? chain = member.Lower(validation);
            if (chain is not null)
            {
                nodes.Add(new RuleNodeModel(RuleNodeKind.Chain, chain, null, null, null, null, default));
            }
        }

        if (!sawAttribute)
        {
            context.Report(DiagnosticDescriptors.NoDataAnnotations, location, modelName);
        }

        return nodes.ToImmutable();
    }

    private static bool IsValidationAttribute(AttributeData attribute)
    {
        if (Symbols.Is(attribute.AttributeClass, DataTypeAttribute))
        {
            return false;
        }

        for (INamedTypeSymbol? t = attribute.AttributeClass; t is not null; t = t.BaseType)
        {
            if (Symbols.Is(t, ValidationAttribute))
            {
                return true;
            }
        }

        return false;
    }

    private static string AttributeName(AttributeData attribute)
    {
        string name = attribute.AttributeClass?.Name ?? "?";
        return name.EndsWith("Attribute", StringComparison.Ordinal) ? name.Substring(0, name.Length - "Attribute".Length) : name;
    }

    private static IEnumerable<IPropertySymbol> Properties(ITypeSymbol model)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (ITypeSymbol type in Symbols.SelfAndBases(model).Reverse())
        {
            foreach (IPropertySymbol declared in type.GetMembers().OfType<IPropertySymbol>())
            {
                if (declared is { IsStatic: false, IsIndexer: false, DeclaredAccessibility: Accessibility.Public, GetMethod.DeclaredAccessibility: Accessibility.Public }
                    && seen.Add(declared.Name)
                    && Symbols.FindMember(model, declared.Name) is IPropertySymbol property)
                {
                    yield return property;
                }
            }
        }
    }

    private static ImmutableArray<AttributeData> Attributes(IPropertySymbol property)
    {
        var attributes = ImmutableArray.CreateBuilder<AttributeData>();
        for (IPropertySymbol? p = property; p is not null; p = p.OverriddenProperty)
        {
            attributes.AddRange(p.GetAttributes());
        }

        if (property.ContainingType is { IsRecord: true } record)
        {
            foreach (IMethodSymbol constructor in record.InstanceConstructors)
            {
                foreach (IParameterSymbol parameter in constructor.Parameters)
                {
                    if (parameter.Name == property.Name && SymbolEqualityComparer.Default.Equals(parameter.Type, property.Type))
                    {
                        attributes.AddRange(parameter.GetAttributes());
                    }
                }
            }
        }

        return attributes.ToImmutable();
    }

    private sealed class Lowered
    {
        public Lowered(IMethodSymbol method, string failureCondition)
        {
            Method = method;
            FailureCondition = failureCondition;
        }

        public IMethodSymbol Method { get; }

        public string FailureCondition { get; }

        public List<RuleArgModel> Args { get; } = [];

        public Dictionary<int, string> Placeholders { get; } = [];

        public string? ComparisonName { get; set; }
    }

    private sealed class Member
    {
        private readonly ParserContext _context;
        private readonly IPropertySymbol _property;
        private readonly Location _location;
        private readonly ITypeSymbol _type;
        private readonly ITypeSymbol _underlying;
        private readonly bool _isString;
        private readonly bool _isCollection;
        private readonly string _displayName;
        private readonly string _name;

        public Member(ParserContext context, IPropertySymbol property, ImmutableArray<AttributeData> attributes, Location location)
        {
            _context = context;
            _property = property;
            _location = location;
            _type = property.Type;
            _underlying = Symbols.IsNullableValueType(_type) ? ((INamedTypeSymbol)_type).TypeArguments[0] : _type;
            _isString = _underlying.SpecialType == SpecialType.System_String;
            _isCollection = !_isString && Symbols.EnumerableElementType(_underlying) is not null;
            _displayName = DisplayName(attributes) ?? property.Name;
            _name = context.ModelTypeName + "." + property.Name;
        }

        public ChainModel? Lower(List<AttributeData> attributes)
        {
            var rules = ImmutableArray.CreateBuilder<RuleCallModel>();
            foreach (AttributeData attribute in attributes)
            {
                foreach (Lowered lowered in LowerAttribute(attribute))
                {
                    rules.Add(new RuleCallModel(RuleCallKind.Check, lowered.FailureCondition, Descriptor(attribute, lowered), null));
                }
            }

            if (rules.Count == 0)
            {
                return null;
            }

            return new ChainModel(
                Selectors.Instance + "." + CodeWriter.Identifier(_property.Name),
                default,
                _type.ToDisplayString(Symbols.FullyQualifiedNullable),
                false,
                CollectionKind.None,
                null,
                _context.Settings.SegmentName(_property),
                null,
                true,
                _context.Settings.IncludeValues,
                new EquatableArray<RuleCallModel>(rules.ToImmutable()),
                PathName: _property.Name);
        }

        private static string? DisplayName(ImmutableArray<AttributeData> attributes)
        {
            foreach (AttributeData attribute in attributes)
            {
                if (Symbols.Is(attribute.AttributeClass, Symbols.Display) && Symbols.NamedString(attribute, "Name") is { } name)
                {
                    return name;
                }
            }

            foreach (AttributeData attribute in attributes)
            {
                if (Symbols.Is(attribute.AttributeClass, DisplayNameAttribute)
                    && Argument(attribute, 0, 1) is string name)
                {
                    return name;
                }
            }

            return null;
        }

        private DescriptorModel Descriptor(AttributeData attribute, Lowered lowered)
        {
            var rule = new ResolvedRule(lowered.Method, new Dictionary<ITypeParameterSymbol, ITypeSymbol>(SymbolEqualityComparer.Default));
            string code = rule.Code ?? lowered.Method.Name;
            string? message = Symbols.NamedString(attribute, "ErrorMessage");
            string template = message is null ? rule.Message ?? ChainParser.DefaultTemplate : Template(attribute, message, lowered.Placeholders);

            var keys = new List<string>();
            if (Symbols.NamedString(attribute, "ErrorMessageResourceName") is { Length: > 0 } resourceName)
            {
                keys.Add(resourceName);
            }

            keys.Add(_context.ModelTypeName + "_" + _property.Name + "_" + code + "_Error");
            keys.Add(_context.ModelTypeName + "_" + code + "_Error");
            keys.Add(code + "_Error");

            return new DescriptorModel(
                code,
                _displayName,
                _property.Name,
                template,
                SeverityKind.Error,
                new EquatableArray<string>([.. keys]),
                new EquatableArray<RuleArgModel>([.. lowered.Args]),
                lowered.ComparisonName);
        }

        private string Template(AttributeData attribute, string message, Dictionary<int, string> placeholders)
        {
            var builder = new StringBuilder(message.Length + 16);
            int i = 0;
            while (i < message.Length)
            {
                char c = message[i];
                if ((c == '{' || c == '}') && i + 1 < message.Length && message[i + 1] == c)
                {
                    builder.Append(c);
                    i += 2;
                    continue;
                }

                int close = c == '{' ? message.IndexOf('}', i + 1) : -1;
                if (close < 0)
                {
                    builder.Append(c);
                    i++;
                    continue;
                }

                string inner = message.Substring(i + 1, close - i - 1);
                int end = inner.IndexOfAny([',', ':']);
                string digits = end < 0 ? inner : inner.Substring(0, end);
                if (!int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out int index))
                {
                    builder.Append(message, i, close - i + 1);
                }
                else if (index == 0)
                {
                    builder.Append("{DisplayName}");
                }
                else if (placeholders.TryGetValue(index, out string? replacement))
                {
                    builder.Append(replacement);
                }
                else
                {
                    string placeholder = message.Substring(i, close - i + 1);
                    _context.Report(DiagnosticDescriptors.ErrorMessagePlaceholderNotMapped, _location, AttributeName(attribute), _name, placeholder);
                    builder.Append(placeholder);
                }

                i = close + 1;
            }

            return builder.ToString();
        }

        private List<Lowered> LowerAttribute(AttributeData attribute)
        {
            string name = attribute.AttributeClass is null ? "" : Symbols.Name(attribute.AttributeClass);
            return name.StartsWith(Namespace, StringComparison.Ordinal)
                ? LowerKnown(attribute, name.Substring(Namespace.Length))
                : NotLowered(attribute);
        }

        private List<Lowered> LowerKnown(AttributeData attribute, string name) => name switch
        {
            "RequiredAttribute" => Required(attribute),
            "StringLengthAttribute" => StringLength(attribute),
            "MinLengthAttribute" => LengthBound(attribute, minimum: true),
            "MaxLengthAttribute" => LengthBound(attribute, minimum: false),
            "LengthAttribute" => Length(attribute),
            "EmailAddressAttribute" => StringCheck(attribute, "EmailAddress"),
            "UrlAttribute" => StringCheck(attribute, "Url"),
            "PhoneAttribute" => StringCheck(attribute, "Phone"),
            "CreditCardAttribute" => StringCheck(attribute, "CreditCard"),
            "Base64StringAttribute" => StringCheck(attribute, "Base64String"),
            "RegularExpressionAttribute" => RegularExpression(attribute),
            "RangeAttribute" => Range(attribute),
            "AllowedValuesAttribute" => Values(attribute, "In"),
            "DeniedValuesAttribute" => Values(attribute, "NotIn"),
            "CompareAttribute" => Compare(attribute),
            "EnumDataTypeAttribute" => EnumDataType(attribute),
            _ => NotLowered(attribute),
        };

        private List<Lowered> NotLowered(AttributeData attribute)
        {
            _context.Report(DiagnosticDescriptors.ValidationAttributeNotLowered, _location, AttributeName(attribute), _name);
            return [];
        }

        private List<Lowered> NotLowerable(AttributeData attribute, string reason)
        {
            _context.Report(DiagnosticDescriptors.DataAnnotationNotLowerable, _location, AttributeName(attribute), _name, reason);
            return [];
        }

        private List<Lowered> Required(AttributeData attribute)
        {
            if (_isString && !(Symbols.NamedArgument(attribute, "AllowEmptyStrings") is { Value: true }))
            {
                return Call("PresenceRules", "NotEmpty", static m => m.Parameters[0].Type.SpecialType == SpecialType.System_String);
            }

            return _type.IsValueType && !Symbols.IsNullableValueType(_type) ? [] : Call("PresenceRules", "NotNull");
        }

        private List<Lowered> StringLength(AttributeData attribute)
        {
            if (!_isString)
            {
                return NotLowerable(attribute, "it applies only to strings");
            }

            if (Argument(attribute, 0, 1) is not int max || max < 0)
            {
                return NotLowerable(attribute, "the maximum length must be a non-negative number");
            }

            int min = Symbols.NamedArgument(attribute, "MinimumLength") is { Value: int value } ? value : 0;
            if (min > 0)
            {
                return Call("StringRules", "Length", null, ("Min", Int(min)), ("Max", Int(max))).With(1, "{Max}").With(2, "{Min}");
            }

            return Call("StringRules", "MaximumLength", null, ("MaxLength", Int(max))).With(1, "{MaxLength}").With(2, "0");
        }

        private List<Lowered> LengthBound(AttributeData attribute, bool minimum)
        {
            if (!minimum && attribute.ConstructorArguments.IsEmpty)
            {
                return [];
            }

            if (Argument(attribute, 0, 1) is not int length)
            {
                return NotLowerable(attribute, "the length must be a constant number");
            }

            if (!minimum && length == -1)
            {
                return [];
            }

            if (_isString)
            {
                string argument = minimum ? "MinLength" : "MaxLength";
                return Call("StringRules", minimum ? "MinimumLength" : "MaximumLength", null, (argument, Int(length))).With(1, "{" + argument + "}");
            }

            if (_isCollection)
            {
                string argument = minimum ? "Min" : "Max";
                return Call("CollectionRules", minimum ? "MinCount" : "MaxCount", null, (argument, Int(length))).With(1, "{" + argument + "}");
            }

            return NotLowerable(attribute, "it applies only to strings and collections");
        }

        private List<Lowered> Length(AttributeData attribute)
        {
            if (Argument(attribute, 0, 2) is not int min || Argument(attribute, 1, 2) is not int max)
            {
                return NotLowerable(attribute, "the lengths must be constant numbers");
            }

            if (!_isString && !_isCollection)
            {
                return NotLowerable(attribute, "it applies only to strings and collections");
            }

            return Call(_isString ? "StringRules" : "CollectionRules", _isString ? "Length" : "Count", null, ("Min", Int(min)), ("Max", Int(max)))
                .With(1, "{Min}")
                .With(2, "{Max}");
        }

        private List<Lowered> StringCheck(AttributeData attribute, string rule) =>
            _isString ? Call("StringRules", rule) : NotLowerable(attribute, "it applies only to strings");

        private List<Lowered> RegularExpression(AttributeData attribute)
        {
            if (!_isString)
            {
                return NotLowerable(attribute, "it applies only to strings");
            }

            if (Argument(attribute, 0, 1) is not string pattern)
            {
                return NotLowerable(attribute, "the pattern must be a constant string");
            }

            string anchored = "\\A(?:" + pattern + ")\\z";
            try
            {
                _ = new Regex(anchored);
            }
            catch (ArgumentException exception)
            {
                return NotLowerable(attribute, "the pattern is invalid (" + exception.Message + ")");
            }

            int timeout = Symbols.NamedArgument(attribute, "MatchTimeoutInMilliseconds") is { Value: int milliseconds } ? milliseconds : DefaultMatchTimeout;
            string field = _context.AddStaticArg(
                Regex,
                "new " + Regex + "(" + Literals.String(anchored) + ", global::System.Text.RegularExpressions.RegexOptions.None, global::System.TimeSpan.FromMilliseconds(" + Int(timeout) + "))");

            IMethodSymbol? method = Rule("StringRules", "Matches");
            if (method is null)
            {
                return [];
            }

            var lowered = new Lowered(method, Selectors.Value + " is { Length: > 0 } && !" + Target(method) + "(" + Selectors.Value + ", " + field + ")");
            lowered.Args.Add(new RuleArgModel("Regex", field));
            lowered.Args.Add(new RuleArgModel("Pattern", Literals.String(pattern)));
            lowered.Placeholders[1] = "{Pattern}";
            return [lowered];
        }

        private List<Lowered> Range(AttributeData attribute)
        {
            Bound? min;
            Bound? max;
            object? first = Argument(attribute, 0, attribute.ConstructorArguments.Length);
            object? second = Argument(attribute, 1, attribute.ConstructorArguments.Length);
            object? third = Argument(attribute, 2, 3);
            if (first is int or double && second is int or double && attribute.ConstructorArguments.Length == 2)
            {
                min = NumericBound(first, saturate: MinimumIsInclusive(attribute) ? -1 : 0);
                max = NumericBound(second, saturate: MaximumIsInclusive(attribute) ? 1 : 0);
            }
            else if (first is INamedTypeSymbol operand && second is string low && third is string high)
            {
                if (!SymbolEqualityComparer.Default.Equals(operand, _underlying))
                {
                    return NotLowerable(attribute, "the operand type '" + operand.ToDisplayString() + "' isn't the member's type");
                }

                min = ParsedBound(low);
                max = ParsedBound(high);
            }
            else
            {
                return NotLowerable(attribute, "the bounds must be constants");
            }

            if (min is null || max is null)
            {
                return NotLowerable(attribute, "the bounds can't be represented as '" + _underlying.ToDisplayString() + "' without changing their value");
            }

            bool minExclusive = !MinimumIsInclusive(attribute);
            bool maxExclusive = !MaximumIsInclusive(attribute);
            if (minExclusive == maxExclusive)
            {
                return Call("ComparisonRules", minExclusive ? "ExclusiveBetween" : "InclusiveBetween", null, ("From", min.Expression), ("To", max.Expression))
                    .With(1, "{From}")
                    .With(2, "{To}");
            }

            List<Lowered> lower = Call("ComparisonRules", minExclusive ? "GreaterThan" : "GreaterThanOrEqual", null, ("ComparisonValue", min.Expression));
            List<Lowered> upper = Call("ComparisonRules", maxExclusive ? "LessThan" : "LessThanOrEqual", null, ("ComparisonValue", max.Expression));
            return [.. lower.With(1, min.Text).With(2, max.Text), .. upper.With(1, min.Text).With(2, max.Text)];
        }

        private static bool MinimumIsInclusive(AttributeData attribute) => !(Symbols.NamedArgument(attribute, "MinimumIsExclusive") is { Value: true });

        private static bool MaximumIsInclusive(AttributeData attribute) => !(Symbols.NamedArgument(attribute, "MaximumIsExclusive") is { Value: true });

        private Bound? NumericBound(object value, int saturate)
        {
            object? converted = Numbers.Convert(value, _underlying.SpecialType, saturate);
            return converted is null ? null : new Bound(Literals.Format(converted, _underlying)!, Convert.ToString(value, CultureInfo.InvariantCulture)!);
        }

        private Bound? ParsedBound(string text)
        {
            if (Numbers.Parse(text, _underlying.SpecialType) is { } number)
            {
                return new Bound(Literals.Format(number, _underlying)!, text);
            }

            if (!Numbers.IsParsableTime(text, Symbols.Name(_underlying)))
            {
                return null;
            }

            string type = _underlying.ToDisplayString(Symbols.FullyQualified);
            string field = _context.AddStaticArg(type, type + ".Parse(" + Literals.String(text) + ", global::System.Globalization.CultureInfo.InvariantCulture)");
            return new Bound(field, text);
        }

        private List<Lowered> Values(AttributeData attribute, string rule)
        {
            if (attribute.ConstructorArguments.Length != 1 || attribute.ConstructorArguments[0] is not { Kind: TypedConstantKind.Array } values)
            {
                return NotLowerable(attribute, "the values must be constants");
            }

            if (values.IsNull)
            {
                return NotLowerable(attribute, "null can't be denied because a null value always passes; add [Required]");
            }

            var literals = new List<string>();
            foreach (TypedConstant value in values.Values)
            {
                if (value.IsNull)
                {
                    if (rule == "NotIn")
                    {
                        return NotLowerable(attribute, "null can't be denied because a null value always passes; add [Required]");
                    }

                    literals.Add("null");
                    continue;
                }

                if (!SymbolEqualityComparer.Default.Equals(value.Type, _underlying) || Literals.Format(value.Value, value.Type) is not { } literal)
                {
                    return NotLowerable(attribute, "the value " + (value.Value is string text ? Literals.String(text) : Convert.ToString(value.Value, CultureInfo.InvariantCulture)) + " isn't a '" + _underlying.ToDisplayString() + "'");
                }

                literals.Add(literal);
            }

            string element = _type.ToDisplayString(Symbols.FullyQualifiedNullable);
            string field = _context.AddStaticArg(element + "[]", "new " + element + "[] { " + string.Join(", ", literals) + " }");
            return Call("SetRules", rule, null, ("Values", field));
        }

        private List<Lowered> Compare(AttributeData attribute)
        {
            if (Argument(attribute, 0, 1) is not string otherName
                || Symbols.FindMember(_context.ModelType, otherName) is not { } other)
            {
                return NotLowerable(attribute, "the other property doesn't exist");
            }

            if (!SymbolEqualityComparer.Default.Equals(Symbols.MemberType(other), _type))
            {
                return NotLowerable(attribute, "'" + other.Name + "' has a different type");
            }

            string otherDisplay = Symbols.NamedString(Symbols.Attribute(other, Symbols.Display), "Name") ?? other.Name;
            List<Lowered> lowered = Call("ComparisonRules", "Equal", null, ("ComparisonValue", Selectors.Instance + "." + CodeWriter.Identifier(other.Name)));
            foreach (Lowered rule in lowered)
            {
                rule.Args[0] = new RuleArgModel("ComparisonValue", Literals.String(other.Name));
                rule.ComparisonName = other.Name;
            }

            return lowered.With(1, otherDisplay);
        }

        private List<Lowered> EnumDataType(AttributeData attribute)
        {
            if (Argument(attribute, 0, 1) is not INamedTypeSymbol enumType
                || !SymbolEqualityComparer.Default.Equals(enumType, _underlying)
                || EnumCheck.FailureCondition(_type) is not { } condition)
            {
                return NotLowerable(attribute, "it applies only to members of the enumeration type it names");
            }

            IMethodSymbol? method = Rule("EnumRules", EnumCheck.RuleName);
            return method is null ? [] : [new Lowered(method, condition)];
        }

        private List<Lowered> Call(string type, string name, Func<IMethodSymbol, bool>? filter = null, params (string Name, string Expression)[] arguments)
        {
            IMethodSymbol? method = Rule(type, name, arguments.Length + 1, filter);
            if (method is null)
            {
                return [];
            }

            string call = Target(method) + "(" + string.Join(", ", new[] { Selectors.Value }.Concat(arguments.Select(static a => a.Expression))) + ")";
            var lowered = new Lowered(method, "!" + call);
            foreach ((string argName, string expression) in arguments)
            {
                lowered.Args.Add(new RuleArgModel(argName, expression));
            }

            return [lowered];
        }

        private IMethodSymbol? Rule(string type, string name, int parameters = -1, Func<IMethodSymbol, bool>? filter = null) =>
            _context.Compilation.GetTypeByMetadataName("Iodine.Validation." + type)?
                .GetMembers(name)
                .OfType<IMethodSymbol>()
                .FirstOrDefault(m => RuleResolver.IsRule(m) && (parameters < 0 || m.Parameters.Length == parameters) && (filter is null || filter(m)));

        private static object? Argument(AttributeData attribute, int index, int count) =>
            attribute.ConstructorArguments.Length == count && index < count ? attribute.ConstructorArguments[index].Value : null;

        private static string Target(IMethodSymbol method) => method.ContainingType.ToDisplayString(Symbols.FullyQualified) + "." + method.Name;

        private static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);
    }

    private sealed class Bound
    {
        public Bound(string expression, string text)
        {
            Expression = expression;
            Text = text;
        }

        public string Expression { get; }

        public string Text { get; }
    }

    private static List<Lowered> With(this List<Lowered> rules, int index, string replacement)
    {
        foreach (Lowered rule in rules)
        {
            rule.Placeholders[index] = replacement;
        }

        return rules;
    }
}
