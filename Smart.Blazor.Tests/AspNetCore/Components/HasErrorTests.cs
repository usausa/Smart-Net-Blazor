namespace Smart.AspNetCore.Components;

using System.Runtime.CompilerServices;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

public sealed class HasErrorTests : BunitContext
{
    [Fact]
    public async Task RendersChildContentOnValidationStateChange()
    {
        var model = new TestModel();
        var editContext = new EditContext(model);
        var messageStore = new ValidationMessageStore(editContext);

        var cut = RenderHost(editContext);

        Assert.DoesNotContain("error-shown", cut.Markup, StringComparison.Ordinal);

        await cut.InvokeAsync(() =>
        {
            messageStore.Add(editContext.Field(nameof(TestModel.Name)), "error");
            editContext.NotifyValidationStateChanged();
        });

        Assert.Contains("error-shown", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FollowsEditContextSwap()
    {
        var editContext1 = new EditContext(new TestModel());
        var editContext2 = new EditContext(new TestModel());
        var messageStore = new ValidationMessageStore(editContext2);
        var cut = RenderHost(editContext1);

        cut.Render(parameters => parameters
            .Add(static p => p.Value, editContext2)
            .Add(static p => p.ChildContent, HasErrorFragment));
        await cut.InvokeAsync(() =>
        {
            messageStore.Add(editContext2.Field(nameof(TestModel.Name)), "error");
            editContext2.NotifyValidationStateChanged();
        });

        Assert.Contains("error-shown", cut.Markup, StringComparison.Ordinal);

        await cut.InvokeAsync(() =>
        {
            messageStore.Clear();
            editContext2.NotifyFieldChanged(editContext2.Field(nameof(TestModel.Name)));
        });

        Assert.DoesNotContain("error-shown", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public async Task EditContextSwapUnsubscribesFromPrevious()
    {
        var editContext1 = new EditContext(new TestModel());
        var editContext2 = new EditContext(new TestModel());
        var cut = RenderHost(editContext1);

        cut.Render(parameters => parameters
            .Add(static p => p.Value, editContext2)
            .Add(static p => p.ChildContent, HasErrorFragment));
        var hasError = cut.FindComponent<HasError>();
        var count = hasError.RenderCount;
        await cut.InvokeAsync(() =>
        {
            editContext1.NotifyValidationStateChanged();
            editContext1.NotifyFieldChanged(editContext1.Field(nameof(TestModel.Name)));
        });

        Assert.Equal(count, hasError.RenderCount);
    }

    [Fact]
    public async Task DisposeUnsubscribesFromEditContext()
    {
        var editContext = new EditContext(new TestModel());
        var reference = RenderAndReference(editContext);

        await DisposeComponentsAsync();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.False(reference.TryGetTarget(out _));
        GC.KeepAlive(editContext);
    }

    [Fact]
    public void ThrowsWithoutEditContext()
    {
        Assert.Throws<InvalidOperationException>(() => Render<HasError>());
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WeakReference<HasError> RenderAndReference(EditContext editContext) =>
        new(RenderHost(editContext).FindComponent<HasError>().Instance);

    private IRenderedComponent<CascadingValue<EditContext>> RenderHost(EditContext editContext) =>
        Render<CascadingValue<EditContext>>(parameters => parameters
            .Add(static p => p.Value, editContext)
            .Add(static p => p.ChildContent, HasErrorFragment));

    private static readonly RenderFragment HasErrorFragment = static builder =>
    {
        builder.OpenComponent<HasError>(0);
        builder.AddAttribute(1, nameof(HasError.ChildContent), (RenderFragment)(static b => b.AddContent(0, "error-shown")));
        builder.CloseComponent();
    };

    private sealed class TestModel
    {
        public string Name { get; set; } = string.Empty;
    }
}
