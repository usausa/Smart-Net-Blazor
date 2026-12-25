namespace Smart.AspNetCore.Authentication;

using Microsoft.AspNetCore.Authorization;

[Collection(nameof(AttributeAuthorizeDataCache<>))]
public sealed class AttributeAuthorizeDataCacheTests
{
    [Fact]
    public void ReturnsAllAttributesOfType()
    {
        var result = AttributeAuthorizeDataCache<object>.GetMetadataForType(typeof(AuthorizedType));

        Assert.Equal(typeof(AuthorizedType).GetCustomAttributes(true), result);
    }

    [Fact]
    public void ReturnsNullForAllowAnonymousType()
    {
        var result = AttributeAuthorizeDataCache<object>.GetMetadataForType(typeof(AnonymousType));

        Assert.Null(result);
    }

    [Fact]
    public void ReturnsNullForTypeWithoutAttributes()
    {
        var result = AttributeAuthorizeDataCache<object>.GetMetadataForType(typeof(PlainType));

        Assert.Null(result);
    }

    [Fact]
    public void CachesResultReturnsSameInstance()
    {
        var first = AttributeAuthorizeDataCache<object>.GetMetadataForType(typeof(AuthorizedType));
        var second = AttributeAuthorizeDataCache<object>.GetMetadataForType(typeof(AuthorizedType));

        Assert.Same(first, second);
    }

    [Authorize]
    public sealed class AuthorizedType;

    [AllowAnonymous]
    public sealed class AnonymousType;

    public sealed class PlainType;
}
