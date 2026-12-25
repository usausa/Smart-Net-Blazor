namespace Smart.AspNetCore.Components;

using System.Runtime.CompilerServices;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

public sealed class CustomValidatorTests : BunitContext
{
    [Fact]
    public void DisplayErrorWithExpressionAddsMessage()
    {
        var model = new TestModel();
        var editContext = new EditContext(model);
        var validator = RenderValidator(editContext).Instance;

        validator.DisplayError(() => model.Name, "name error");

        Assert.Contains("name error", editContext.GetValidationMessages());
    }

    [Fact]
    public void DisplayErrorWithFieldIdentifierAddsMessage()
    {
        var model = new TestModel();
        var editContext = new EditContext(model);
        var validator = RenderValidator(editContext).Instance;

        validator.DisplayError(editContext.Field(nameof(TestModel.Name)), "field error");

        Assert.Contains("field error", editContext.GetValidationMessages());
    }

    [Fact]
    public void DisplayErrorWithFieldNameAddsMessage()
    {
        var model = new TestModel();
        var editContext = new EditContext(model);
        var validator = RenderValidator(editContext).Instance;

        validator.DisplayError(nameof(TestModel.Name), "named error");

        Assert.Contains("named error", editContext.GetValidationMessages());
    }

    [Fact]
    public void DisplayErrorsAddsMultipleMessages()
    {
        var model = new TestModel();
        var editContext = new EditContext(model);
        var validator = RenderValidator(editContext).Instance;

        validator.DisplayErrors(nameof(TestModel.Name), ["error1", "error2"]);

        var messages = editContext.GetValidationMessages().ToArray();
        Assert.Contains("error1", messages);
        Assert.Contains("error2", messages);
    }

    [Fact]
    public void ClearErrorsRemovesMessages()
    {
        var model = new TestModel();
        var editContext = new EditContext(model);
        var validator = RenderValidator(editContext).Instance;
        validator.DisplayError(nameof(TestModel.Name), "error");

        validator.ClearErrors();

        Assert.Empty(editContext.GetValidationMessages());
    }

    [Fact]
    public void FieldChangedClearsFieldMessages()
    {
        var model = new TestModel();
        var editContext = new EditContext(model);
        var validator = RenderValidator(editContext).Instance;
        validator.DisplayError(nameof(TestModel.Name), "error");

        editContext.NotifyFieldChanged(editContext.Field(nameof(TestModel.Name)));

        Assert.Empty(editContext.GetValidationMessages());
    }

    [Fact]
    public async Task ValidationRequestedClearsMessages()
    {
        var model = new TestModel();
        var editContext = new EditContext(model);
        var validator = RenderValidator(editContext).Instance;
        validator.DisplayError(nameof(TestModel.Name), "error");

        await editContext.ValidateAsync(Xunit.TestContext.Current.CancellationToken);

        Assert.Empty(editContext.GetValidationMessages());
    }

    [Fact]
    public void FollowsEditContextSwap()
    {
        var editContext1 = new EditContext(new TestModel());
        var editContext2 = new EditContext(new TestModel());

        var cut = Render<CascadingValue<EditContext>>(parameters => parameters
            .Add(static p => p.Value, editContext1)
            .Add(static p => p.ChildContent, ValidatorFragment));

        cut.Render(parameters => parameters
            .Add(static p => p.Value, editContext2)
            .Add(static p => p.ChildContent, ValidatorFragment));

        var validator = cut.FindComponent<CustomValidator>().Instance;
        validator.DisplayError(nameof(TestModel.Name), "swapped");

        Assert.Contains("swapped", editContext2.GetValidationMessages());
        Assert.DoesNotContain("swapped", editContext1.GetValidationMessages());
    }

    [Fact]
    public void EditContextSwapClearsOwnMessages()
    {
        var editContext1 = new EditContext(new TestModel());
        var editContext2 = new EditContext(new TestModel());
        var cut = Render<CascadingValue<EditContext>>(parameters => parameters
            .Add(static p => p.Value, editContext1)
            .Add(static p => p.ChildContent, ValidatorFragment));
        var validator = cut.FindComponent<CustomValidator>().Instance;
        validator.DisplayError(nameof(TestModel.Name), "error");

        cut.Render(parameters => parameters
            .Add(static p => p.Value, editContext2)
            .Add(static p => p.ChildContent, ValidatorFragment));
        validator.DisplayError(nameof(TestModel.Name), "swapped");

        Assert.Empty(editContext1.GetValidationMessages());
        string[] expected = ["swapped"];
        Assert.Equal(expected, editContext2.GetValidationMessages());
    }

    [Fact]
    public async Task DisposeClearsOwnMessages()
    {
        var editContext = new EditContext(new TestModel());
        var otherStore = new ValidationMessageStore(editContext);
        otherStore.Add(editContext.Field(nameof(TestModel.Name)), "other");
        RenderValidator(editContext).Instance.DisplayError(nameof(TestModel.Name), "error");
        var notified = 0;
        editContext.OnValidationStateChanged += (_, _) => notified++;

        await DisposeComponentsAsync();

        string[] expected = ["other"];
        Assert.Equal(expected, editContext.GetValidationMessages());
        Assert.Equal(1, notified);
    }

    [Fact]
    public async Task DisposeDoesNotNotifyWithoutErrors()
    {
        var editContext = new EditContext(new TestModel());
        RenderValidator(editContext);
        var notified = 0;
        editContext.OnValidationStateChanged += (_, _) => notified++;

        await DisposeComponentsAsync();

        Assert.Equal(0, notified);
    }

    [Fact]
    public async Task DisplayErrorIsIgnoredAfterDispose()
    {
        var model = new TestModel();
        var editContext = new EditContext(model);
        var field = editContext.Field(nameof(TestModel.Name));
        var validator = RenderValidator(editContext).Instance;

        await DisposeComponentsAsync();
        validator.DisplayError(() => model.Name, "error");
        validator.DisplayError(field, "error");
        validator.DisplayError(nameof(TestModel.Name), "error");
        validator.DisplayErrors(() => model.Name, ["error"]);
        validator.DisplayErrors(field, ["error"]);
        validator.DisplayErrors(nameof(TestModel.Name), ["error"]);

        Assert.Empty(editContext.GetValidationMessages());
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

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WeakReference<CustomValidator> RenderAndReference(EditContext editContext) =>
        new(RenderValidator(editContext).Instance);

    private IRenderedComponent<CustomValidator> RenderValidator(EditContext editContext)
    {
        var cut = Render<CascadingValue<EditContext>>(parameters => parameters
            .Add(static p => p.Value, editContext)
            .Add(static p => p.ChildContent, ValidatorFragment));
        return cut.FindComponent<CustomValidator>();
    }

    private static readonly RenderFragment ValidatorFragment = static builder =>
    {
        builder.OpenComponent<CustomValidator>(0);
        builder.CloseComponent();
    };

    private sealed class TestModel
    {
        public string? Name { get; set; }
    }
}
