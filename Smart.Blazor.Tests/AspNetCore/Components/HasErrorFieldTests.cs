namespace Smart.AspNetCore.Components;

using System.Linq.Expressions;
using System.Runtime.CompilerServices;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

public sealed class HasErrorFieldTests : BunitContext
{
    [Fact]
    public async Task RendersChildContentOnValidationStateChange()
    {
        var model = new TestModel();
        var editContext = new EditContext(model);
        var messageStore = new ValidationMessageStore(editContext);

        var cut = RenderHost(model, editContext);

        Assert.DoesNotContain("field-error-shown", cut.Markup, StringComparison.Ordinal);

        await cut.InvokeAsync(() =>
        {
            messageStore.Add(editContext.Field(nameof(TestModel.Name)), "error");
            editContext.NotifyValidationStateChanged();
        });

        Assert.Contains("field-error-shown", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReRendersOnlyWhenTargetFieldChanges()
    {
        var model = new TestModel();
        var editContext = new EditContext(model);

        var cut = RenderHost(model, editContext);
        var field = cut.FindComponent<HasErrorField<string>>();

        var countBeforeOther = field.RenderCount;
        await cut.InvokeAsync(() => editContext.NotifyFieldChanged(editContext.Field(nameof(TestModel.Email))));
        Assert.Equal(countBeforeOther, field.RenderCount);

        var countBeforeTarget = field.RenderCount;
        await cut.InvokeAsync(() => editContext.NotifyFieldChanged(editContext.Field(nameof(TestModel.Name))));
        Assert.True(field.RenderCount > countBeforeTarget);
    }

    [Fact]
    public async Task FollowsEditContextSwap()
    {
        var model1 = new TestModel();
        var model2 = new TestModel();
        var editContext2 = new EditContext(model2);
        var messageStore = new ValidationMessageStore(editContext2);
        var cut = RenderHost(model1, new EditContext(model1));

        cut.Render(parameters => parameters
            .Add(p => p.Value, editContext2)
            .Add(p => p.ChildContent, CreateFragment(() => model2.Name)));
        await cut.InvokeAsync(() =>
        {
            messageStore.Add(editContext2.Field(nameof(TestModel.Name)), "error");
            editContext2.NotifyValidationStateChanged();
        });

        Assert.Contains("field-error-shown", cut.Markup, StringComparison.Ordinal);

        await cut.InvokeAsync(() =>
        {
            messageStore.Clear();
            editContext2.NotifyFieldChanged(editContext2.Field(nameof(TestModel.Name)));
        });

        Assert.DoesNotContain("field-error-shown", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public async Task EditContextSwapUnsubscribesFromPrevious()
    {
        var model = new TestModel();
        var editContext1 = new EditContext(model);
        var editContext2 = new EditContext(model);
        var cut = RenderHost(model, editContext1);

        cut.Render(parameters => parameters
            .Add(p => p.Value, editContext2)
            .Add(p => p.ChildContent, CreateFragment(() => model.Name)));
        var field = cut.FindComponent<HasErrorField<string>>();
        var count = field.RenderCount;
        await cut.InvokeAsync(() =>
        {
            editContext1.NotifyValidationStateChanged();
            editContext1.NotifyFieldChanged(editContext1.Field(nameof(TestModel.Name)));
        });

        Assert.Equal(count, field.RenderCount);
    }

    [Fact]
    public async Task FollowsForSwap()
    {
        var model1 = new TestModel();
        var model2 = new TestModel();
        var editContext = new EditContext(model1);
        var messageStore = new ValidationMessageStore(editContext);
        messageStore.Add(new FieldIdentifier(model1, nameof(TestModel.Name)), "error");
        var cut = RenderHost(model1, editContext);

        Assert.Contains("field-error-shown", cut.Markup, StringComparison.Ordinal);

        cut.Render(parameters => parameters
            .Add(p => p.Value, editContext)
            .Add(p => p.ChildContent, CreateFragment(() => model2.Name)));

        Assert.DoesNotContain("field-error-shown", cut.Markup, StringComparison.Ordinal);

        await cut.InvokeAsync(() =>
        {
            messageStore.Add(new FieldIdentifier(model2, nameof(TestModel.Name)), "error");
            editContext.NotifyFieldChanged(new FieldIdentifier(model2, nameof(TestModel.Name)));
        });

        Assert.Contains("field-error-shown", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void EvaluatesForOnceWhileExpressionIsSame()
    {
        var root = new RootModel();
        var fragment = CreateFragment(() => root.Child.Name);
        var cut = Render<CascadingValue<EditContext>>(parameters => parameters
            .Add(p => p.Value, new EditContext(root))
            .Add(p => p.ChildContent, fragment));
        var field = cut.FindComponent<HasErrorField<string>>();
        var count = field.RenderCount;

        cut.Render(parameters => parameters
            .Add(p => p.Value, new EditContext(root))
            .Add(p => p.ChildContent, fragment));

        Assert.True(field.RenderCount > count);
        Assert.Equal(1, root.Reads);
    }

    [Fact]
    public async Task DisposeUnsubscribesFromEditContext()
    {
        var model = new TestModel();
        var editContext = new EditContext(model);
        var reference = RenderAndReference(model, editContext);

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
        var model = new TestModel();

        Assert.Throws<InvalidOperationException>(() => Render(CreateFragment(() => model.Name)));
    }

    [Fact]
    public void ThrowsWithoutFor()
    {
        var editContext = new EditContext(new TestModel());

        Assert.Throws<ArgumentNullException>(() => Render<CascadingValue<EditContext>>(parameters => parameters
            .Add(p => p.Value, editContext)
            .Add(p => p.ChildContent, CreateFragment(null!))));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WeakReference<HasErrorField<string>> RenderAndReference(TestModel model, EditContext editContext) =>
        new(RenderHost(model, editContext).FindComponent<HasErrorField<string>>().Instance);

    private IRenderedComponent<CascadingValue<EditContext>> RenderHost(TestModel model, EditContext editContext) =>
        Render<CascadingValue<EditContext>>(parameters => parameters
            .Add(p => p.Value, editContext)
            .Add(p => p.ChildContent, CreateFragment(() => model.Name)));

    private static RenderFragment CreateFragment(Expression<Func<string>> forExpression) => builder =>
    {
        builder.OpenComponent<HasErrorField<string>>(0);
        builder.AddAttribute(1, nameof(HasErrorField<>.For), forExpression);
        builder.AddAttribute(2, nameof(HasErrorField<>.ChildContent), (RenderFragment)(static b => b.AddContent(0, "field-error-shown")));
        builder.CloseComponent();
    };

    private sealed class RootModel
    {
        public int Reads { get; private set; }

        public TestModel Child
        {
            get
            {
                Reads++;
                return field;
            }
        } = new();
    }

    private sealed class TestModel
    {
        public string Name { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;
    }
}
