# Smart.Blazor .NET - Blazor support library

[![NuGet](https://img.shields.io/nuget/v/Usa.Smart.Blazor.svg)](https://www.nuget.org/packages/Usa.Smart.Blazor)

## Features

* `ExtendedAuthorizeRouteView` — `AuthorizeRouteView` with a separate layout for the not authorized content
* `CustomValidator` — show validation errors from code
* `HasError` / `HasErrorField` — render content while the form or a field has errors
* `EditContextExtensions` — notify field changes by field name, and that the form is saved
* `LoadingContainer` — render content by loading status
* `ListItem` — render the items of a list, or other content when it is empty
* `Range` — repeat content over a range of numbers
* `Condition` / `HasValue` — render content by a condition, or by whether there is a value
* `ModifiedNavigationLock` — confirm leaving a form with changes

## Usage

### ExtendedAuthorizeRouteView

```razor
<Router AppAssembly="typeof(App).Assembly">
    <Found Context="routeData">
        <ExtendedAuthorizeRouteView RouteData="routeData" DefaultLayout="typeof(MainLayout)" NotAuthorizedLayout="typeof(LoginLayout)">
            <NotAuthorized>
                <Login />
            </NotAuthorized>
        </ExtendedAuthorizeRouteView>
    </Found>
</Router>
```

It takes the parameters of `AuthorizeRouteView` and authorizes pages in the same way. `NotAuthorized` is shown in `NotAuthorizedLayout`, or in `DefaultLayout` when it is not set.

### CustomValidator

```razor
<EditForm Model="model" OnValidSubmit="SaveAsync">
    <DataAnnotationsValidator />
    <CustomValidator @ref="validator" />
    <InputText @bind-Value="model.Name" />
    <ValidationMessage For="() => model.Name" />
</EditForm>
```

```csharp
private async Task SaveAsync()
{
    if (!await Service.SaveAsync(model))
    {
        validator.DisplayError(nameof(Model.Name), "The name is already used.");
    }
}
```

`DisplayError` and `DisplayErrors` take a field by its name, by an expression such as `() => model.Address.City`, or as a `FieldIdentifier`. The errors of a field are cleared when the field is changed, and all of them when the form is validated again or by `ClearErrors()`.

### HasError / HasErrorField

```razor
<EditForm EditContext="editContext">
    <DataAnnotationsValidator />
    <HasError><p>Check the input.</p></HasError>
    <InputText @bind-Value="model.Name" />
    <HasErrorField For="() => model.Name"><span>!</span></HasErrorField>
</EditForm>
```

### EditContextExtensions

```csharp
editContext.NotifyFieldChanged(nameof(Model.Name));
editContext.NotifyFieldsChanged(nameof(Model.Name), nameof(Model.Email));
editContext.NotifyUnmodified();
```

`NotifyUnmodified` marks all the fields as unmodified and notifies the components of the form. Call it after saving.

### LoadingContainer

```razor
<LoadingContainer Status="status" Value="items" Context="list">
    <LoadingContent><p>Loading...</p></LoadingContent>
    <FailedContent><p>Failed to load.</p></FailedContent>
    <ChildContent>
        <ListItem Items="list" Context="item">
            <ItemTemplate><li>@item.Name</li></ItemTemplate>
            <EmptyContent><p>No items.</p></EmptyContent>
        </ListItem>
    </ChildContent>
</LoadingContainer>
```

`Status` is a `LoadingStatus`, one of `NotLoaded`, `Loading`, `Loaded` and `Failed`. `ChildContent` receives `Value` when `Loaded`.

### ListItem

```razor
<ListItem Items="items" Context="item">
    <ItemTemplate><li>@item.Name</li></ItemTemplate>
    <EmptyContent><p>No items.</p></EmptyContent>
    <NullContent><p>Not loaded.</p></NullContent>
</ListItem>
```

Use `ListContent` instead of `ItemTemplate` to receive the whole list.

### Range

```razor
<Range Start="1" Count="5" Context="number">
    <button @onclick="() => MoveTo(number)">@number</button>
</Range>
```

`Start` is `0` and `Step` is `1` by default.

### Condition / HasValue

```razor
<Condition Value="saved">
    <ChildContent><p>Saved.</p></ChildContent>
    <ElseContent><p>Not saved.</p></ElseContent>
</Condition>
<HasValue Value="selected" Context="value">
    <ChildContent><p>Selected: @value</p></ChildContent>
    <NullContent><p>Nothing is selected.</p></NullContent>
</HasValue>
```

### ModifiedNavigationLock

```razor
<EditForm EditContext="editContext" OnValidSubmit="SaveAsync">
    <ModifiedNavigationLock OnConfirm="ConfirmLeaveAsync" />
</EditForm>
```

While the `EditContext` of the form is modified, navigating to another page of the app calls `OnConfirm`, and the navigation is canceled when it returns `false`. Without `OnConfirm`, the navigation goes on. `ConfirmExternalNavigation` (`true` by default) asks the browser to confirm closing the tab, reloading or going to another site while the form is modified. Call `editContext.NotifyUnmodified()` after saving.

### Trimming

Trimming an app, such as publishing a Blazor WebAssembly app, removes the components that are used only by their types, as with `DynamicComponent`. To keep them, add this to the project file of the app:

```xml
<ItemGroup>
  <TrimmerRootAssembly Include="Smart.Blazor" />
</ItemGroup>
```
