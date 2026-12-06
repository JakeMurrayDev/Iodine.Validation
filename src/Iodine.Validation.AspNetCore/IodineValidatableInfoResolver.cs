#if NET11_0_OR_GREATER
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Microsoft.Extensions.Validation;

namespace Iodine.Validation.AspNetCore;

internal sealed class IodineValidatableInfoResolver : IValidatableInfoResolver
{
    private readonly Dictionary<Type, IodineValidatable> _types = [];

    internal IodineValidatableInfoResolver(IEnumerable<IodineValidatable> types)
    {
        foreach (IodineValidatable type in types)
        {
            _types.TryAdd(type.ModelType, type);
        }
    }

    public bool TryGetValidatableTypeInfo(Type type, [NotNullWhen(true)] out IValidatableTypeInfo? validatableTypeInfo)
    {
        ArgumentNullException.ThrowIfNull(type);

        validatableTypeInfo = _types.TryGetValue(type, out IodineValidatable? info) ? info as IValidatableTypeInfo : null;
        return validatableTypeInfo is not null;
    }

    public bool TryGetValidatableParameterInfo(ParameterInfo parameterInfo, [NotNullWhen(true)] out IValidatableParameterInfo? validatableParameterInfo)
    {
        ArgumentNullException.ThrowIfNull(parameterInfo);

        Type type = Nullable.GetUnderlyingType(parameterInfo.ParameterType) ?? parameterInfo.ParameterType;
        validatableParameterInfo = _types.TryGetValue(type, out IodineValidatable? info) ? info as IValidatableParameterInfo : null;
        return validatableParameterInfo is not null;
    }
}
#endif
