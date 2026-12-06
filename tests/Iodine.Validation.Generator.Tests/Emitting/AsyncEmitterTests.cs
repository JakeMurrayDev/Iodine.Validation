using System.Runtime.CompilerServices;
using static Iodine.Validation.Generator.Tests.Emitting.M;

namespace Iodine.Validation.Generator.Tests.Emitting;

public class AsyncEmitterTests
{
    internal const string Types = """
        public sealed record Account(string? Email, string? Name, global::System.Collections.Generic.List<string>? Tags);

        public static class AccountChecks
        {
            public static global::System.Collections.Concurrent.ConcurrentQueue<string> Calls { get; } = new();

            public static global::System.Threading.Tasks.ValueTask<bool> IsFree(string? email, global::System.Threading.CancellationToken cancellationToken)
            {
                Calls.Enqueue("IsFree:" + email);
                return new(email != "taken");
            }

            public static async global::System.Threading.Tasks.ValueTask<bool> IsKnown(string? tag, global::System.Threading.CancellationToken cancellationToken)
            {
                await global::System.Threading.Tasks.Task.Yield();
                Calls.Enqueue("IsKnown:" + tag);
                return tag != "unknown";
            }
        }

        public sealed partial class AccountValidator : global::Iodine.Validation.Validator<Account> { }
        """;

    private const string Probe = """
        public static class Probe
        {
            private static string V(Sample.Account account)
            {
                Sample.AccountChecks.Calls.Clear();
                string result = Fmt.R(Sample.AccountValidator.Instance.ValidateAsync(account).AsTask().GetAwaiter().GetResult());
                string[] calls = Sample.AccountChecks.Calls.ToArray();
                global::System.Array.Sort(calls, global::System.StringComparer.Ordinal);
                return result + " " + string.Join(",", calls);
            }

            public static string[] Run()
            {
                return
                [
                    V(new Sample.Account("ada", "Ada", ["a", "b"])),
                    V(new Sample.Account("taken", "Ada", ["unknown", "b", "unknown"])),
                    V(new Sample.Account("taken", "", ["unknown"])),
                    V(new Sample.Account(null, "Ada", null)),
                    Sample.AccountValidator.Instance.IsValidAsync(new Sample.Account("ada", "Ada", null)).AsTask().GetAwaiter().GetResult() ? "true" : "false",
                    Sample.AccountValidator.Instance.TryValidateAsync(new Sample.Account("taken", "Ada", null)).AsTask().GetAwaiter().GetResult().TryGetValidated(out _) ? "proof" : "no proof",
                ];
            }
        }
        """;

    internal static ValidatorModel AccountModel() =>
        Validator("Sample", "AccountValidator", "global::Sample.Account",
            Node(Chain("__instance.Name", "string?", "Name", Check("string.IsNullOrEmpty(__value)", "NameRequired", "Name"))),
            Node(Chain("__instance.Email", "string?", "Email",
                Check("__value is null", "EmailRequired", "Email"),
                AsyncCheck("!await global::Sample.AccountChecks.IsFree(__value, __cancellationToken).ConfigureAwait(false)", "EmailFree", "Email"))),
            Parallel(
                Node(ForEach("__instance.Tags", "global::System.Collections.Generic.List<string>?", CollectionKind.List, "string", "Tags",
                    AsyncCheck("!await global::Sample.AccountChecks.IsKnown(__value, __cancellationToken).ConfigureAwait(false)", "TagKnown", "Tags")) with { MaxDegree = 2 }),
                Node(Chain("__instance.Email", "string?", "Email",
                    AsyncCheck("!await global::Sample.AccountChecks.IsFree(__value, __cancellationToken).ConfigureAwait(false)", "EmailStillFree", "Email")) with { EvenIfInvalid = true }))) with
        {
            Lifetime = LifetimeKind.Scoped,
        };

    [Fact]
    public void Async_validator_matches_snapshot()
    {
        MatchSnapshot(EmitterHarness.Emit(AccountModel()));
    }

    [Fact]
    public void Async_validator_gates_on_sync_errors_and_joins_in_declaration_order()
    {
        var compilation = EmitterHarness.CompileClean(
            "namespace Sample;\n" + Types + "\n" + EmitterHarness.Format + "\n" + Probe,
            AccountModel());

        EmitterHarness.Run(compilation).Should().Equal(
            "valid[] IsFree:ada,IsFree:ada,IsKnown:a,IsKnown:b",
            "invalid[Email:EmailFree, Tags[0]:TagKnown, Tags[2]:TagKnown, Email:EmailStillFree] IsFree:taken,IsFree:taken,IsKnown:b,IsKnown:unknown,IsKnown:unknown",
            "invalid[Name:NameRequired, Email:EmailStillFree] IsFree:taken",
            "invalid[Email:EmailRequired] IsFree:",
            "true",
            "no proof");
    }

    [Fact]
    public void Async_validator_implements_only_the_async_contract()
    {
        string source = EmitterHarness.Emit(AccountModel());

        source.Should().Contain("partial class AccountValidator : global::Iodine.Validation.IAsyncValidator<global::Sample.Account>");
        source.Should().NotContain("IValidator<global::Sample.Account>");
        source.Should().NotContain(" Validate(");
    }

    private static RuleCallModel AsyncCheck(string failure, string code, string property) =>
        Check(failure, code, property) with { IsAsync = true };

    private static RuleNodeModel Parallel(params RuleNodeModel[] children) =>
        new(RuleNodeKind.Parallel, null, null, null, null, null, Arr(children));

    private static void MatchSnapshot(string actual, [CallerFilePath] string testFile = "", [CallerMemberName] string testName = "") =>
        Snapshot.Match(actual, testFile, testName);
}
