namespace Smart.AspNetCore.Authentication;

using System.Reflection;
using System.Reflection.Metadata;
using System.Security.Claims;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;

[Collection(nameof(AttributeAuthorizeDataCache<>))]
public sealed class ExtendedAuthorizeRouteViewTests : BunitContext
{
    [Fact]
    public void NotAuthorizedFallsBackToDefaultLayoutWhenNotAuthorizedLayoutNotSet()
    {
        AddAuthorization().SetNotAuthorized();

        var cut = Render<ExtendedAuthorizeRouteView>(parameters => parameters
            .Add(p => p.RouteData, new RouteData(typeof(SecurePage), new Dictionary<string, object?>()))
            .Add(p => p.DefaultLayout, typeof(DefaultTestLayout)));

        Assert.Contains("default-layout", cut.Markup, StringComparison.Ordinal);
        Assert.Contains("Not authorized", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void NotAuthorizedUsesNotAuthorizedLayoutWhenSet()
    {
        AddAuthorization().SetNotAuthorized();

        var cut = Render<ExtendedAuthorizeRouteView>(parameters => parameters
            .Add(p => p.RouteData, new RouteData(typeof(SecurePage), new Dictionary<string, object?>()))
            .Add(p => p.DefaultLayout, typeof(DefaultTestLayout))
            .Add(p => p.NotAuthorizedLayout, typeof(NotAuthorizedTestLayout)));

        Assert.Contains("not-authorized-layout", cut.Markup, StringComparison.Ordinal);
        Assert.DoesNotContain("default-layout", cut.Markup, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("user", false)]
    [InlineData("user permission", true)]
    public void AppliesRequirementAttribute(string user, bool authorized)
    {
        AddPolicies(user);

        var cut = RenderPage(typeof(RequirementPage));

        AssertAuthorized(cut, authorized);
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("user", true)]
    public void AppliesFallbackPolicyToPageWithoutAuthorizeAttribute(string user, bool authorized)
    {
        AddPolicies(user, static options => options.FallbackPolicy = AuthenticatedPolicy);

        var cut = RenderPage(typeof(RoutePage));

        AssertAuthorized(cut, authorized);
    }

    [Theory]
    [MemberData(nameof(Pages))]
    public void AuthorizesSameAsStandardRouteView(Type page)
    {
        Assert.Equal(DisplayForAllUsers<AuthorizeRouteView>(page), DisplayForAllUsers<ExtendedAuthorizeRouteView>(page));
    }

    [Fact]
    public async Task ShowsAuthorizingInDefaultLayoutUntilStateIsResolved()
    {
        var state = new TaskCompletionSource<AuthenticationState>();
        AddPolicies(state.Task);

        var cut = RenderPage(typeof(SecureContentPage));
        Assert.Contains("default-layout", cut.Markup, StringComparison.Ordinal);
        Assert.Contains("Authorizing...", cut.Markup, StringComparison.Ordinal);

        await cut.InvokeAsync(() => state.SetResult(CreateState("user")));
        await cut.WaitForAssertionAsync(() => AssertAuthorized(cut, true));
    }

    [Fact]
    public async Task FollowsAuthenticationState()
    {
        var provider = AddPolicies(string.Empty);

        var cut = RenderPage(typeof(SecureContentPage));
        AssertAuthorized(cut, false);

        await cut.InvokeAsync(() => provider.Change("user"));
        AssertAuthorized(cut, true);

        await cut.InvokeAsync(() => provider.Change(string.Empty));
        AssertAuthorized(cut, false);
    }

    [Fact]
    public void FollowsPage()
    {
        AddPolicies(string.Empty);

        var cut = RenderPage(typeof(RoutePage));
        AssertAuthorized(cut, true);

        ChangePage(cut, typeof(SecureContentPage));
        AssertAuthorized(cut, false);

        ChangePage(cut, typeof(RoutePage));
        AssertAuthorized(cut, true);
    }

    [Fact]
    public void FollowsAttributesChangedByHotReload()
    {
        AddPolicies(string.Empty);
        var page = new EditedPageType();

        var cut = RenderPage(page);
        AssertAuthorized(cut, true);

        page.Authorize = new AuthorizeAttribute();
        ApplyHotReload();
        ChangePage(cut, page);
        AssertAuthorized(cut, false);

        page.Authorize = null;
        ApplyHotReload();
        ChangePage(cut, page);
        AssertAuthorized(cut, true);
    }

    [Fact]
    public async Task ShowsAuthorizingAfterPageChangeAndIgnoresLateResult()
    {
        var result = new TaskCompletionSource<bool>();
        AddPolicies("user", options => options.AddPolicy("Pending", policy => policy.RequireAssertion(_ => result.Task)));

        var cut = RenderPage(typeof(RoutePage));
        AssertAuthorized(cut, true);

        ChangePage(cut, typeof(PendingPage));
        Assert.Contains("Authorizing...", cut.Markup, StringComparison.Ordinal);
        Assert.DoesNotContain("page-content", cut.Markup, StringComparison.Ordinal);

        ChangePage(cut, typeof(RoutePage));
        AssertAuthorized(cut, true);

        await Task.Run(() => result.SetResult(false), Xunit.TestContext.Current.CancellationToken);
        await cut.InvokeAsync(static () => { });
        AssertAuthorized(cut, true);
    }

    [Theory]
    [InlineData("owner", true)]
    [InlineData("other", false)]
    public void PassesResourceToPolicy(string resource, bool authorized)
    {
        AddPolicies("user", static options => options.AddPolicy("Pending", static policy => policy.RequireAssertion(static context => context.Resource is "owner")));

        var cut = Render<ExtendedAuthorizeRouteView>(parameters => parameters
            .Add(p => p.RouteData, CreateRouteData(typeof(PendingPage)))
            .Add(p => p.DefaultLayout, typeof(DefaultTestLayout))
            .Add(p => p.NotAuthorizedLayout, typeof(NotAuthorizedTestLayout))
            .Add(p => p.Resource, resource));

        AssertAuthorized(cut, authorized);
    }

    [Fact]
    public async Task PassesAuthenticationStateToNotAuthorized()
    {
        var provider = AddPolicies("user");

        var cut = Render<ExtendedAuthorizeRouteView>(static parameters => parameters
            .Add(static p => p.RouteData, CreateRouteData(typeof(RolePage)))
            .Add(static p => p.NotAuthorized, static state => $"permission=[{state.User.HasClaim(static x => x.Type == "permission")}]"));
        Assert.Equal("permission=[False]", cut.Markup);

        await cut.InvokeAsync(() => provider.Change("user permission"));
        Assert.Equal("permission=[True]", cut.Markup);
    }

    [Fact]
    public void HasSameCacheAttributesAsStandardAuthorizeView()
    {
        var type = typeof(ExtendedAuthorizeRouteView).GetNestedTypes(BindingFlags.NonPublic).Single(static x => x.IsAssignableTo(typeof(IComponent)));

        Assert.Equal(typeof(AuthorizeViewCore).GetCustomAttribute<CacheBehaviorAttribute>()?.Behavior, type.GetCustomAttribute<CacheBehaviorAttribute>()?.Behavior);
        Assert.Equal(typeof(AuthorizeViewCore).GetCustomAttribute<CacheConditionAttribute>()?.VaryBy, type.GetCustomAttribute<CacheConditionAttribute>()?.VaryBy);
    }

    public static TheoryData<Type> Pages =>
    [
        typeof(PlainPage),
        typeof(RoutePage),
        typeof(OwnLayoutPage),
        typeof(SecureContentPage),
        typeof(RolePage),
        typeof(PolicyPage),
        typeof(SchemePage),
        typeof(RequirementPage),
        typeof(TwoRequirementsPage),
        typeof(InheritedRequirementPage),
        typeof(AuthorizeAndRequirementPage),
        typeof(AuthorizeWithRequirementPage),
        typeof(AnonymousPage),
        typeof(AnonymousAuthorizePage),
        typeof(AnonymousRequirementPage)
    ];

    private static AuthorizationPolicy AuthenticatedPolicy { get; } = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();

    private static AuthorizationPolicy PermissionPolicy { get; } = new AuthorizationPolicyBuilder().RequireClaim("permission").Build();

    private static List<string> DisplayForAllUsers<TView>(Type page)
        where TView : RouteView
    {
        Action<AuthorizationOptions>[] settings =
        [
            static _ => { },
            static options => options.FallbackPolicy = AuthenticatedPolicy,
            static options => options.FallbackPolicy = PermissionPolicy,
            static options => options.DefaultPolicy = PermissionPolicy
        ];
        string[] users = [string.Empty, "permission", "user", "user permission", "user admin", "user admin permission"];

        var results = new List<string>();
        foreach (var (index, configure) in settings.Index())
        {
            foreach (var user in users)
            {
                using var context = new ExtendedAuthorizeRouteViewTests();
                context.AddPolicies(user, configure);
                results.Add($"setting=[{index}], user=[{user}], display=[{context.Display<TView>(page)}]");
            }
        }

        return results;
    }

    private string Display<TView>(Type page)
        where TView : RouteView
    {
        var markup = string.Empty;
        var exception = Record.Exception(() => markup = Render<TView>(parameters => parameters
            .Add(p => p.RouteData, CreateRouteData(page))
            .Add(p => p.DefaultLayout, typeof(DefaultTestLayout))).Markup);
        return exception?.GetBaseException().Message ?? markup;
    }

    private static RouteData CreateRouteData(Type page) => new(page, new Dictionary<string, object?>());

    private static AuthenticationState CreateState(string user)
    {
        var names = user.Split(' ');
        var claims = new List<Claim>();
        if (names.Contains("permission"))
        {
            claims.Add(new Claim("permission", "true"));
        }

        if (names.Contains("admin"))
        {
            claims.Add(new Claim(ClaimTypes.Role, "Admin"));
        }

        return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(claims, names.Contains("user") ? "test" : null)));
    }

    private static void AssertAuthorized(IRenderedComponent<ExtendedAuthorizeRouteView> cut, bool authorized)
    {
        Assert.Equal(authorized, cut.Markup.Contains("page-content", StringComparison.Ordinal));
        Assert.Equal(authorized, cut.Markup.Contains("default-layout", StringComparison.Ordinal));
        Assert.Equal(!authorized, cut.Markup.Contains("Not authorized", StringComparison.Ordinal));
        Assert.Equal(!authorized, cut.Markup.Contains("not-authorized-layout", StringComparison.Ordinal));
    }

    private static void ChangePage(IRenderedComponent<ExtendedAuthorizeRouteView> cut, Type page) =>
        cut.Render(parameters => parameters.Add(p => p.RouteData, CreateRouteData(page)));

    private static void ApplyHotReload()
    {
        foreach (var attribute in typeof(ExtendedAuthorizeRouteView).Assembly.GetCustomAttributes<MetadataUpdateHandlerAttribute>())
        {
            attribute.HandlerType.GetMethod("ClearCache")!.CreateDelegate<Action<Type[]?>>()([typeof(ContentPage)]);
        }
    }

    private TestAuthenticationStateProvider AddPolicies(string user, Action<AuthorizationOptions>? configure = null) =>
        AddPolicies(Task.FromResult(CreateState(user)), configure);

    private TestAuthenticationStateProvider AddPolicies(Task<AuthenticationState> state, Action<AuthorizationOptions>? configure = null)
    {
        var provider = new TestAuthenticationStateProvider(state);
        Services.AddAuthorizationCore(options =>
        {
            options.AddPolicy("Permission", PermissionPolicy);
            configure?.Invoke(options);
        });
        Services.AddSingleton<IAuthorizationService, DefaultAuthorizationService>();
        Services.AddSingleton<IAuthorizationPolicyProvider, DefaultAuthorizationPolicyProvider>();
        Services.AddSingleton<AuthenticationStateProvider>(provider);
        return provider;
    }

    private IRenderedComponent<ExtendedAuthorizeRouteView> RenderPage(Type page) =>
        Render<ExtendedAuthorizeRouteView>(parameters => parameters
            .Add(p => p.RouteData, CreateRouteData(page))
            .Add(p => p.DefaultLayout, typeof(DefaultTestLayout))
            .Add(p => p.NotAuthorizedLayout, typeof(NotAuthorizedTestLayout)));

    private sealed class TestAuthenticationStateProvider(Task<AuthenticationState> state) : AuthenticationStateProvider
    {
        private Task<AuthenticationState> current = state;

        public override Task<AuthenticationState> GetAuthenticationStateAsync() => current;

        public void Change(string user)
        {
            current = Task.FromResult(CreateState(user));
            NotifyAuthenticationStateChanged(current);
        }
    }

    private sealed class EditedPageType() : TypeDelegator(typeof(EditedPage))
    {
        public AuthorizeAttribute? Authorize { get; set; }

        public override object[] GetCustomAttributes(bool inherit) => Authorize is null ? [] : [Authorize];
    }

    [Authorize]
    public sealed class SecurePage : ComponentBase;

    public abstract class ContentPage : ComponentBase
    {
        protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, "page-content");
    }

    public sealed class PlainPage : ContentPage;

    public sealed class EditedPage : ContentPage;

    [Route("/")]
    public sealed class RoutePage : ContentPage;

    [Route("/")]
    [Layout(typeof(NotAuthorizedTestLayout))]
    public sealed class OwnLayoutPage : ContentPage;

    [Route("/")]
    [Authorize]
    public sealed class SecureContentPage : ContentPage;

    [Route("/")]
    [Authorize(Roles = "Admin")]
    public sealed class RolePage : ContentPage;

    [Route("/")]
    [Authorize(Policy = "Permission")]
    public sealed class PolicyPage : ContentPage;

    [Route("/")]
    [Authorize(Policy = "Pending")]
    public sealed class PendingPage : ContentPage;

    [Route("/")]
    [Authorize(AuthenticationSchemes = "Cookies")]
    public sealed class SchemePage : ContentPage;

    [Route("/")]
    [PermissionRequirement]
    public class RequirementPage : ContentPage;

    [Route("/")]
    [PermissionRequirement]
    [RoleRequirement]
    public sealed class TwoRequirementsPage : ContentPage;

    [Route("/")]
    public sealed class InheritedRequirementPage : RequirementPage;

    [Route("/")]
    [Authorize]
    [PermissionRequirement]
    public sealed class AuthorizeAndRequirementPage : ContentPage;

    [Route("/")]
    [AuthorizeWithRequirement]
    public sealed class AuthorizeWithRequirementPage : ContentPage;

    [Route("/")]
    [AllowAnonymous]
    public sealed class AnonymousPage : ContentPage;

    [Route("/")]
    [Authorize]
    [AllowAnonymous]
    public sealed class AnonymousAuthorizePage : ContentPage;

    [Route("/")]
    [PermissionRequirement]
    [AllowAnonymous]
    public sealed class AnonymousRequirementPage : ContentPage;

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class PermissionRequirementAttribute : Attribute, IAuthorizationRequirementData
    {
        public IEnumerable<IAuthorizationRequirement> GetRequirements() => [new ClaimsAuthorizationRequirement("permission", null)];
    }

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class RoleRequirementAttribute : Attribute, IAuthorizationRequirementData
    {
        public IEnumerable<IAuthorizationRequirement> GetRequirements() => [new RolesAuthorizationRequirement(["Admin"])];
    }

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class AuthorizeWithRequirementAttribute : AuthorizeAttribute, IAuthorizationRequirementData
    {
        public IEnumerable<IAuthorizationRequirement> GetRequirements() => [new ClaimsAuthorizationRequirement("permission", null)];
    }

    public sealed class DefaultTestLayout : LayoutComponentBase
    {
        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenElement(0, "div");
            builder.AddAttribute(1, "class", "default-layout");
            builder.AddContent(2, Body);
            builder.CloseElement();
        }
    }

    public sealed class NotAuthorizedTestLayout : LayoutComponentBase
    {
        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenElement(0, "div");
            builder.AddAttribute(1, "class", "not-authorized-layout");
            builder.AddContent(2, Body);
            builder.CloseElement();
        }
    }
}
