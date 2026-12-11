using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace Iodine.Validation.Generator.Tests.Emitting;

public class PathResolverTests
{
    private const string Source = """
        #nullable enable
        using System.Collections.Generic;
        using Iodine.Validation;

        namespace Sample;

        public sealed class Address
        {
            public string? City { get; set; }
        }

        public sealed class Line
        {
            public string? Sku { get; set; }
            public int Quantity { get; set; }
        }

        public sealed class Field
        {
            public string? Value { get; set; }
        }

        public sealed class Order
        {
            public string? CustomerName { get; set; }
            public Address? ShippingAddress { get; set; }
            public List<Line?>? Lines { get; set; }
            public string[]? Tags { get; set; }
            public Dictionary<string, Line>? ByCode { get; set; }
            public int? Priority { get; set; }
            public Field? Email { get; set; }
            public string[]? Notes { get; set; }
            public string? @event { get; set; }
        }

        [Validator(PathNaming = PathNaming.CamelCase)]
        public sealed partial class LineValidator : Validator<Line>
        {
            static void Rules(RuleSet<Line> r)
            {
                r.RuleFor(x => x.Sku).NotEmpty();
                r.RuleFor(x => x.Quantity).GreaterThan(0);
            }
        }

        [Validator(PathNaming = PathNaming.CamelCase)]
        public sealed partial class AddressValidator : Validator<Address>
        {
            static void Rules(RuleSet<Address> r) => r.RuleFor(x => x.City).NotEmpty();
        }

        [Validator(PathNaming = PathNaming.CamelCase)]
        public sealed partial class OrderValidator : Validator<Order>
        {
            static void Rules(RuleSet<Order> r)
            {
                r.RuleFor(x => x.CustomerName).NotEmpty();
                r.RuleFor(x => x.ShippingAddress).SetValidator<AddressValidator>();
                r.RuleForEach(x => x.Lines!).NotNull().SetValidator<LineValidator>();
                r.RuleForEach(x => x.Tags!).MaximumLength(3);
                r.RuleForEachValue(x => x.ByCode).SetValidator<LineValidator>();
                r.RuleFor(x => x.Priority!.Value).LessThan(10);
                r.RuleFor(x => x.Email!.Value).NotEmpty().WithPath("contact.email");
                r.RuleForEach(x => x.Notes!).NotEmpty().WithPath("remarks");
                r.RuleFor(x => x.@event).NotEmpty();
            }
        }

        public static class Probe
        {
            public static string[] Run()
            {
                var shipping = new Address();
                var second = new Line { Sku = "", Quantity = 0 };
                var coded = new Line { Sku = "A", Quantity = 0 };
                var email = new Field { Value = "" };
                var order = new Order
                {
                    CustomerName = "",
                    ShippingAddress = shipping,
                    Lines = [new Line { Sku = "A", Quantity = 1 }, second, null],
                    Tags = ["ok", "toolong"],
                    ByCode = new Dictionary<string, Line> { ["x\"y"] = coded },
                    Priority = 11,
                    Email = email,
                    Notes = [""],
                    @event = "",
                };

                ValidationResult result = OrderValidator.Instance.Validate(order);
                var resolver = (IValidationPathResolver<Order>)OrderValidator.Instance;
                var output = new List<string>();
                foreach (ValidationError error in result.Errors)
                {
                    output.Add(error.Path + " => " + Describe(resolver, order, error.Path, shipping, second, coded, email));
                }

                output.Add("<root> => " + Describe(resolver, order, "", shipping, second, coded, email));
                output.Add("lines[9].sku => " + Describe(resolver, order, "lines[9].sku", shipping, second, coded, email));
                output.Add("unknown => " + Describe(resolver, order, "unknown", shipping, second, coded, email));
                return [.. output];
            }

            private static string Describe(IValidationPathResolver<Order> resolver, Order order, string path, Address shipping, Line second, Line coded, Field email)
            {
                if (!resolver.TryResolvePath(order, path, out object? owner, out string? member))
                {
                    return "unresolved";
                }

                string name = ReferenceEquals(owner, order) ? "order"
                    : ReferenceEquals(owner, shipping) ? "shipping"
                    : ReferenceEquals(owner, second) ? "second"
                    : ReferenceEquals(owner, coded) ? "coded"
                    : ReferenceEquals(owner, email) ? "email"
                    : owner.GetType().Name;
                return name + "." + member;
            }
        }
        """;

    [Fact]
    public void Resolves_paths_to_the_owner_and_member_in_source()
    {
        GeneratorDriverHelper.CreateDriver().RunGeneratorsAndUpdateCompilation(
            GeneratorDriverHelper.Compile(Source),
            out Compilation output,
            out ImmutableArray<Diagnostic> diagnostics,
            TestContext.Current.CancellationToken);
        diagnostics.Where(d => d.Severity >= DiagnosticSeverity.Warning).Should().BeEmpty();
        EmitterHarness.AssertClean(output);

        EmitterHarness.Run(output).Should().Equal(
            "customerName => order.CustomerName",
            "shippingAddress.city => shipping.City",
            "lines[1].sku => second.Sku",
            "lines[1].quantity => second.Quantity",
            "lines[2] => order.Lines",
            "tags[1] => order.Tags",
            "byCode[\"x\\\"y\"].quantity => coded.Quantity",
            "priority => order.Priority",
            "contact.email => email.Value",
            "remarks[0] => order.Notes",
            "event => order.event",
            "<root> => order.",
            "lines[9].sku => unresolved",
            "unknown => unresolved");
    }
}
