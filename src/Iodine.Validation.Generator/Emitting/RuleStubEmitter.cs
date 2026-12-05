using System.Collections.Generic;
using System.Collections.Immutable;

namespace Iodine.Validation.Generator;

internal static class RuleStubEmitter
{
    public static IEnumerable<(string HintName, string Source)> Emit(ImmutableArray<RuleStubModel> models)
    {
        yield break;
    }
}
