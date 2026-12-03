using Microsoft.AspNetCore.Components;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.Web.Settings;

/// <summary>
/// Base for components that show a value in the user's units. It loads the
/// units and redraws when they change.
/// </summary>
public abstract class UnitsComponentBase : ComponentBase, IDisposable
{
    [Inject]
    private DisplayUnits Units { get; set; } = default!;

    /// <summary>The user's units; the defaults until they have loaded.</summary>
    protected UserSettingsDto CurrentUnits { get; private set; } = DisplayUnits.Default;

    protected override async Task OnInitializedAsync()
    {
        Units.Changed += OnUnitsChanged;
        CurrentUnits = await Units.GetAsync();
        OnUnitsLoaded();
    }

    /// <summary>Called after <see cref="CurrentUnits"/> is loaded or changes, before the component redraws.</summary>
    protected virtual void OnUnitsLoaded()
    {
    }

    public void Dispose()
    {
        Units.Changed -= OnUnitsChanged;
        GC.SuppressFinalize(this);
    }

    private void OnUnitsChanged() => _ = InvokeAsync(async () =>
    {
        CurrentUnits = await Units.GetAsync();
        OnUnitsLoaded();
        StateHasChanged();
    });
}
