using System;

namespace Iodine.Validation;

internal static class RuleSpecification
{
    public static NotSupportedException NotRunnable() =>
        new("Rule specifications are read by the Iodine.Validation source generator and never run.");
}
