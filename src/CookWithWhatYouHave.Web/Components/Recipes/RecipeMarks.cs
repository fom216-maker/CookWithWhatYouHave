using System.Text.Json;
using Microsoft.JSInterop;

namespace CookWithWhatYouHave.Web.Components.Recipes;

/// <summary>Keeps the ticked items of each recipe in the browser's localStorage.</summary>
public sealed class RecipeMarks(IJSRuntime js)
{
    public const string Shopping = "compra";
    public const string Steps = "pasos";

    public async Task<int[]> LoadAsync(Guid recipeId, string list)
    {
        try
        {
            var json = await js.InvokeAsync<string?>("localStorage.getItem", Key(recipeId, list));
            return string.IsNullOrEmpty(json) ? [] : JsonSerializer.Deserialize<int[]>(json) ?? [];
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            return [];
        }
    }

    public async Task SaveAsync(Guid recipeId, string list, IReadOnlyCollection<int> positions)
    {
        try
        {
            if (positions.Count == 0)
            {
                await js.InvokeVoidAsync("localStorage.removeItem", Key(recipeId, list));
                return;
            }

            await js.InvokeVoidAsync("localStorage.setItem", Key(recipeId, list), JsonSerializer.Serialize(positions));
        }
        catch (Exception exception) when (IsExpected(exception))
        {
        }
    }

    public async Task ClearAsync(Guid recipeId)
    {
        await SaveAsync(recipeId, Shopping, []);
        await SaveAsync(recipeId, Steps, []);
    }

    private static string Key(Guid recipeId, string list) => $"receta:{recipeId}:{list}";

    private static bool IsExpected(Exception exception) =>
        exception is JSException or JSDisconnectedException or JsonException or OperationCanceledException;
}
