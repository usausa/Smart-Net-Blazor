namespace Smart.AspNetCore.Authentication;

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

using Microsoft.AspNetCore.Authorization;

internal static class AttributeAuthorizeDataCache<T>
    where T : class
{
    private static readonly ConcurrentDictionary<Type, T[]?> Cache = new();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static T[]? GetMetadataForType(Type type) =>
        Cache.GetOrAdd(type, ComputeMetadataForType);

    private static T[]? ComputeMetadataForType(Type type)
    {
        var attributes = type.GetCustomAttributes(inherit: true);
        if (attributes.Any(static x => x is IAllowAnonymous))
        {
            return null;
        }

        foreach (var data in attributes.OfType<IAuthorizeData>())
        {
            if (!String.IsNullOrEmpty(data.AuthenticationSchemes))
            {
                throw new NotSupportedException($"The authorization data specifies an authentication scheme with value '{data.AuthenticationSchemes}'. Authentication schemes cannot be specified for components.");
            }
        }

        var metadata = attributes.OfType<T>().ToArray();
        return metadata.Length == 0 ? null : metadata;
    }

    public static void ClearCache(Type[]? updatedTypes)
    {
        _ = updatedTypes;
        Cache.Clear();
    }
}
