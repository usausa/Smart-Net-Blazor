namespace Smart.AspNetCore.Authentication;

using System.Diagnostics.CodeAnalysis;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Rendering;

using RouteData = Microsoft.AspNetCore.Components.RouteData;

public sealed class ExtendedAuthorizeRouteView : RouteView
{
    private static readonly RenderFragment<AuthenticationState> DefaultNotAuthorizedContent
        = static _ => static builder => builder.AddContent(0, "Not authorized");

    private static readonly RenderFragment DefaultAuthorizingContent
        = static builder => builder.AddContent(0, "Authorizing...");

    private readonly RenderFragment renderAuthorizeRouteViewCoreDelegate;
    private readonly RenderFragment<AuthenticationState> renderAuthorizedDelegate;
    private readonly RenderFragment<AuthenticationState> renderNotAuthorizedDelegate;
    private readonly RenderFragment renderAuthorizingDelegate;

    public ExtendedAuthorizeRouteView()
    {
        void RenderBaseRouteViewDelegate(RenderTreeBuilder builder) => base.Render(builder);
        renderAuthorizedDelegate = _ => RenderBaseRouteViewDelegate;
        renderNotAuthorizedDelegate = authenticationState => builder => RenderNotAuthorizedInDefaultLayout(builder, authenticationState);
        renderAuthorizingDelegate = RenderAuthorizingInDefaultLayout;
        renderAuthorizeRouteViewCoreDelegate = RenderAuthorizeRouteViewCore;
    }

    [Parameter]
    public RenderFragment<AuthenticationState>? NotAuthorized { get; set; }

    [Parameter]
    public RenderFragment? Authorizing { get; set; }

    [Parameter]
    public object? Resource { get; set; }

    [Parameter]
    public Type? NotAuthorizedLayout { get; set; }

    [CascadingParameter]
    private Task<AuthenticationState>? ExistingCascadedAuthenticationState { get; set; }

    protected override void Render(RenderTreeBuilder builder)
    {
        if (ExistingCascadedAuthenticationState != null)
        {
            renderAuthorizeRouteViewCoreDelegate(builder);
        }
        else
        {
            builder.OpenComponent<CascadingAuthenticationState>(0);
            builder.AddAttribute(1, nameof(CascadingAuthenticationState.ChildContent), renderAuthorizeRouteViewCoreDelegate);
            builder.CloseComponent();
        }
    }

    private void RenderAuthorizeRouteViewCore(RenderTreeBuilder builder)
    {
        builder.OpenComponent<AuthorizeRouteViewCore>(0);
        builder.AddAttribute(1, nameof(AuthorizeRouteViewCore.RouteData), RouteData);
        builder.AddAttribute(2, nameof(AuthorizeRouteViewCore.Authorized), renderAuthorizedDelegate);
        builder.AddAttribute(3, nameof(AuthorizeRouteViewCore.Authorizing), renderAuthorizingDelegate);
        builder.AddAttribute(4, nameof(AuthorizeRouteViewCore.NotAuthorized), renderNotAuthorizedDelegate);
        builder.AddAttribute(5, nameof(AuthorizeRouteViewCore.Resource), Resource);
        builder.CloseComponent();
    }

    [UnconditionalSuppressMessage("Trimming", "IL2111", Justification = "LayoutView.Layout is set via RenderTreeBuilder which handles DynamicallyAccessedMembers correctly at runtime.")]
    [UnconditionalSuppressMessage("Trimming", "IL2110", Justification = "LayoutView internal field with DynamicallyAccessedMembers is accessed via RenderTreeBuilder at runtime.")]
    private void RenderContentInDefaultLayout(RenderTreeBuilder builder, RenderFragment content)
    {
        builder.OpenComponent<LayoutView>(0);
        builder.AddAttribute(1, nameof(LayoutView.Layout), DefaultLayout);
        builder.AddAttribute(2, nameof(LayoutView.ChildContent), content);
        builder.CloseComponent();
    }

    [UnconditionalSuppressMessage("Trimming", "IL2111", Justification = "LayoutView.Layout is set via RenderTreeBuilder which handles DynamicallyAccessedMembers correctly at runtime.")]
    [UnconditionalSuppressMessage("Trimming", "IL2110", Justification = "LayoutView internal field with DynamicallyAccessedMembers is accessed via RenderTreeBuilder at runtime.")]
    private void RenderContentInNotAuthorizedLayout(RenderTreeBuilder builder, RenderFragment content)
    {
        builder.OpenComponent<LayoutView>(0);
        builder.AddAttribute(1, nameof(LayoutView.Layout), NotAuthorizedLayout ?? DefaultLayout);
        builder.AddAttribute(2, nameof(LayoutView.ChildContent), content);
        builder.CloseComponent();
    }

    private void RenderNotAuthorizedInDefaultLayout(RenderTreeBuilder builder, AuthenticationState authenticationState)
    {
        var content = NotAuthorized ?? DefaultNotAuthorizedContent;
        RenderContentInNotAuthorizedLayout(builder, content(authenticationState));
    }

    private void RenderAuthorizingInDefaultLayout(RenderTreeBuilder builder)
    {
        var content = Authorizing ?? DefaultAuthorizingContent;
        RenderContentInDefaultLayout(builder, content);
    }

#pragma warning disable CA1812
#if NET11_0_OR_GREATER
    [CacheBehavior(CacheBehavior.Throw)]
    [CacheCondition(CacheVaryBy.User)]
#endif
    private sealed class AuthorizeRouteViewCore : ComponentBase
    {
        private AuthenticationState currentState = default!;
        private bool? isAuthorized;
        private int version;

        [Inject]
        private IAuthorizationPolicyProvider PolicyProvider { get; set; } = default!;

        [Inject]
        private IAuthorizationService AuthorizationService { get; set; } = default!;

        [CascadingParameter]
        private Task<AuthenticationState> AuthenticationState { get; set; } = default!;

        [Parameter]
        public RouteData RouteData { get; set; } = default!;

        [Parameter]
        public RenderFragment<AuthenticationState> Authorized { get; set; } = default!;

        [Parameter]
        public RenderFragment Authorizing { get; set; } = default!;

        [Parameter]
        public RenderFragment<AuthenticationState> NotAuthorized { get; set; } = default!;

        [Parameter]
        public object? Resource { get; set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder) =>
            builder.AddContent(0, isAuthorized switch
            {
                null => Authorizing,
                true => Authorized(currentState),
                false => NotAuthorized(currentState)
            });

        protected override async Task OnParametersSetAsync()
        {
            version++;
            var current = version;
            isAuthorized = null;

            var state = await AuthenticationState.ConfigureAwait(true);
#if NET11_0_OR_GREATER
            var metadata = AttributeAuthorizeDataCache<object>.GetMetadataForType(RouteData.PageType);
#else
            var metadata = AttributeAuthorizeDataCache<IAuthorizeData>.GetMetadataForType(RouteData.PageType);
#endif
            var policy = metadata is null ? null : await AuthorizationPolicy.CombineAsync(PolicyProvider, metadata).ConfigureAwait(true);
            var authorized = (policy is null) || (await AuthorizationService.AuthorizeAsync(state.User, Resource, policy).ConfigureAwait(true)).Succeeded;
            if (current == version)
            {
                currentState = state;
                isAuthorized = authorized;
            }
        }
    }
#pragma warning restore CA1812
}
