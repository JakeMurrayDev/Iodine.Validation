using System;

namespace Iodine.Validation.AspNetCore;

internal abstract class IodineValidatable
{
    internal abstract Type ModelType { get; }
}
