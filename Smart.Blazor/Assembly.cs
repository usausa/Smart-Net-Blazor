[assembly: CLSCompliant(false)]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Smart.Blazor.Tests")]
#if NET11_0_OR_GREATER
[assembly: System.Reflection.Metadata.MetadataUpdateHandler(typeof(Smart.AspNetCore.Authentication.AttributeAuthorizeDataCache<object>))]
#else
[assembly: System.Reflection.Metadata.MetadataUpdateHandler(typeof(Smart.AspNetCore.Authentication.AttributeAuthorizeDataCache<Microsoft.AspNetCore.Authorization.IAuthorizeData>))]
#endif
