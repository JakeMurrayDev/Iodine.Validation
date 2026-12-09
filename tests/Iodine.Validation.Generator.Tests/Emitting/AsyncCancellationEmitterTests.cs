using static Iodine.Validation.Generator.Tests.Emitting.M;

namespace Iodine.Validation.Generator.Tests.Emitting;

public class AsyncCancellationEmitterTests
{
    private const string Types = """
        public sealed record Basket(string? Email, global::System.Collections.Generic.List<string>? Lines, string[]? Codes, global::System.Collections.Generic.Dictionary<string, string>? Notes);

        public static class Seen
        {
            public static int Count;
            public static int CancelAt;
            public static global::System.Threading.CancellationTokenSource Source = new();

            public static bool Visit(string? item)
            {
                if (++Count == CancelAt)
                {
                    Source.Cancel();
                }

                return item != "bad";
            }

            public static global::System.Threading.Tasks.ValueTask<bool> IsFree(string? email, global::System.Threading.CancellationToken cancellationToken) => new(true);
        }

        public sealed partial class BasketValidator : global::Iodine.Validation.Validator<Basket> { }
        """;

    private const string Probe = """
        public static class Probe
        {
            private static string V(Sample.Basket basket, int cancelAt)
            {
                Sample.Seen.Count = 0;
                Sample.Seen.CancelAt = cancelAt;
                Sample.Seen.Source = new global::System.Threading.CancellationTokenSource();
                string outcome;
                try
                {
                    outcome = Fmt.R(Sample.BasketValidator.Instance.ValidateAsync(basket, cancellationToken: Sample.Seen.Source.Token).AsTask().GetAwaiter().GetResult());
                }
                catch (global::System.OperationCanceledException)
                {
                    outcome = "cancelled";
                }

                return outcome + " after " + Sample.Seen.Count;
            }

            private static string[] Items(int count)
            {
                var items = new string[count];
                for (int i = 0; i < count; i++)
                {
                    items[i] = "ok";
                }

                return items;
            }

            private static global::System.Collections.Generic.Dictionary<string, string> Map(int count)
            {
                var map = new global::System.Collections.Generic.Dictionary<string, string>();
                for (int i = 0; i < count; i++)
                {
                    map["k" + i] = "ok";
                }

                return map;
            }

            public static string[] Run()
            {
                return
                [
                    V(new Sample.Basket("a", [.. Items(3000)], null, null), 0),
                    V(new Sample.Basket("a", [.. Items(3000)], null, null), 5),
                    V(new Sample.Basket("a", null, Items(3000), null), 5),
                    V(new Sample.Basket("a", null, null, Map(3000)), 5),
                    V(new Sample.Basket("a", [.. Items(1023)], null, null), 5),
                ];
            }
        }
        """;

    private static ValidatorModel Model() =>
        Validator("Sample", "BasketValidator", "global::Sample.Basket",
            Node(Chain("__instance.Email", "string?", "Email",
                Check("!await global::Sample.Seen.IsFree(__value, __cancellationToken).ConfigureAwait(false)", "EmailFree", "Email") with { IsAsync = true })),
            Node(ForEach("__instance.Lines", "global::System.Collections.Generic.List<string>?", CollectionKind.List, "string", "Lines",
                Check("!global::Sample.Seen.Visit(__value)", "LineOk", "Lines"))),
            Node(ForEach("__instance.Codes", "string[]?", CollectionKind.Array, "string", "Codes",
                Check("!global::Sample.Seen.Visit(__value)", "CodeOk", "Codes"))),
            Node(ForEach("__instance.Notes", "global::System.Collections.Generic.Dictionary<string, string>?", CollectionKind.MapValues, "string", "Notes",
                Check("!global::Sample.Seen.Visit(__value)", "NoteOk", "Notes"))));

    [Fact]
    public void A_cancelled_token_stops_a_sequential_async_RuleForEach_at_the_next_check()
    {
        ValidatorEmitter.CancellationCheckInterval.Should().Be(1024);
        var compilation = EmitterHarness.CompileClean(
            "namespace Sample;\n" + Types + "\n" + EmitterHarness.Format + "\n" + Probe,
            Model());

        EmitterHarness.Run(compilation).Should().Equal(
            "valid[] after 3000",
            "cancelled after 1023",
            "cancelled after 1023",
            "cancelled after 1023",
            "valid[] after 1023");
    }

    [Fact]
    public void Sync_validators_do_not_check_a_token()
    {
        ValidatorModel model = Validator("Sample", "BasketValidator", "global::Sample.Basket",
            Node(ForEach("__instance.Lines", "global::System.Collections.Generic.List<string>?", CollectionKind.List, "string", "Lines",
                Check("!global::Sample.Seen.Visit(__value)", "LineOk", "Lines"))));

        EmitterHarness.Emit(model).Should().NotContain("ThrowIfCancellationRequested");
    }
}
