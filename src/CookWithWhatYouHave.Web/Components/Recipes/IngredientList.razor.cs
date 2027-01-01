using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace CookWithWhatYouHave.Web.Components.Recipes;

public partial class IngredientList
{
    private readonly string idPrefix = $"missing-{Guid.NewGuid():N}";
    private readonly HashSet<int> bought = [];
    private IReadOnlyList<string>? currentMissing;
    private IJSObjectReference? module;
    private string? copyMessage;

    [Parameter, EditorRequired]
    public IReadOnlyList<string> Used { get; set; } = [];

    [Parameter, EditorRequired]
    public IReadOnlyList<string> Missing { get; set; } = [];

    protected override void OnParametersSet()
    {
        if (ReferenceEquals(currentMissing, Missing))
        {
            return;
        }

        currentMissing = Missing;
        bought.Clear();
        copyMessage = null;
    }

    private void Toggle(int position)
    {
        if (!bought.Remove(position))
        {
            bought.Add(position);
        }

        copyMessage = null;
    }

    private async Task CopyPendingAsync()
    {
        var pending = Missing.Where((_, position) => !bought.Contains(position));
        module ??= await JS.InvokeAsync<IJSObjectReference>("import", "./Components/Recipes/IngredientList.razor.js");
        var copied = await module.InvokeAsync<bool>("copyText", string.Join('\n', pending.Select(item => $"- {item}")));
        copyMessage = copied ? "Lista copiada." : "El navegador no ha dejado copiar la lista.";
    }

    public async ValueTask DisposeAsync()
    {
        if (module is null)
        {
            return;
        }

        try
        {
            await module.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
        }
    }
}
