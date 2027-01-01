using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace CookWithWhatYouHave.Web.Components.Recipes;

public partial class IngredientList
{
    private readonly string idPrefix = $"missing-{Guid.NewGuid():N}";
    private readonly HashSet<int> bought = [];
    private IReadOnlyList<string>? currentMissing;
    private bool marksLoaded;
    private IJSObjectReference? module;
    private string? copyMessage;

    [Parameter, EditorRequired]
    public Guid RecipeId { get; set; }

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
        marksLoaded = false;
        copyMessage = null;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (marksLoaded)
        {
            return;
        }

        marksLoaded = true;
        var missing = Missing;
        var saved = await Marks.LoadAsync(RecipeId, RecipeMarks.Shopping);
        if (ReferenceEquals(missing, Missing) && saved.Length > 0)
        {
            bought.UnionWith(saved.Where(position => position >= 0 && position < missing.Count));
            StateHasChanged();
        }
    }

    private async Task ToggleAsync(int position)
    {
        if (!bought.Remove(position))
        {
            bought.Add(position);
        }

        copyMessage = null;
        await Marks.SaveAsync(RecipeId, RecipeMarks.Shopping, bought);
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
