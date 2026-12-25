namespace Smart.AspNetCore.Components;

using System.Linq.Expressions;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

public sealed class CustomValidator : ComponentBase, IDisposable
{
    private ValidationMessageStore? messageStore;

    private EditContext? subscribedEditContext;

    [CascadingParameter]
    private EditContext? CurrentEditContext { get; set; }

    protected override void OnParametersSet()
    {
        if (CurrentEditContext is null)
        {
            throw new InvalidOperationException($"{nameof(EditContext)} is required.");
        }

        if (ReferenceEquals(CurrentEditContext, subscribedEditContext))
        {
            return;
        }

        Unsubscribe();

        subscribedEditContext = CurrentEditContext;

        CurrentEditContext.OnValidationRequested += HandleValidationRequested;
        CurrentEditContext.OnFieldChanged += HandleFieldChanged;
    }

    public void Dispose()
    {
        Unsubscribe();
    }

    private void Unsubscribe()
    {
        if (subscribedEditContext is not null)
        {
            subscribedEditContext.OnValidationRequested -= HandleValidationRequested;
            subscribedEditContext.OnFieldChanged -= HandleFieldChanged;
            if (messageStore is not null)
            {
                messageStore.Clear();
                subscribedEditContext.NotifyValidationStateChanged();
                messageStore = null;
            }

            subscribedEditContext = null;
        }
    }

    private void HandleValidationRequested(object? sender, ValidationRequestedEventArgs e) =>
        messageStore?.Clear();

    private void HandleFieldChanged(object? sender, FieldChangedEventArgs e) =>
        messageStore?.Clear(e.FieldIdentifier);

    public void DisplayError<TField>(Expression<Func<TField>> expression, string error)
    {
        if (subscribedEditContext is not null)
        {
            messageStore ??= new(subscribedEditContext);
            messageStore.Add(FieldIdentifier.Create(expression), error);

            subscribedEditContext.NotifyValidationStateChanged();
        }
    }

    public void DisplayError(FieldIdentifier fieldIdentifier, string error)
    {
        if (subscribedEditContext is not null)
        {
            messageStore ??= new(subscribedEditContext);
            messageStore.Add(fieldIdentifier, error);

            subscribedEditContext.NotifyValidationStateChanged();
        }
    }

    public void DisplayErrors<TField>(Expression<Func<TField>> expression, IEnumerable<string> errors)
    {
        if (subscribedEditContext is not null)
        {
            messageStore ??= new(subscribedEditContext);
            messageStore.Add(FieldIdentifier.Create(expression), errors);

            subscribedEditContext.NotifyValidationStateChanged();
        }
    }

    public void DisplayErrors(FieldIdentifier fieldIdentifier, IEnumerable<string> errors)
    {
        if (subscribedEditContext is not null)
        {
            messageStore ??= new(subscribedEditContext);
            messageStore.Add(fieldIdentifier, errors);

            subscribedEditContext.NotifyValidationStateChanged();
        }
    }

    public void DisplayError(string name, string error)
    {
        if (subscribedEditContext is not null)
        {
            messageStore ??= new(subscribedEditContext);
            messageStore.Add(subscribedEditContext.Field(name), error);

            subscribedEditContext.NotifyValidationStateChanged();
        }
    }

    public void DisplayErrors(string name, IEnumerable<string> errors)
    {
        if (subscribedEditContext is not null)
        {
            messageStore ??= new(subscribedEditContext);
            messageStore.Add(subscribedEditContext.Field(name), errors);

            subscribedEditContext.NotifyValidationStateChanged();
        }
    }

    public void ClearErrors()
    {
        messageStore?.Clear();
        CurrentEditContext?.NotifyValidationStateChanged();
    }
}
