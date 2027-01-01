using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CookWithWhatYouHave.Contracts;

namespace CookWithWhatYouHave.Web.Components.Pages;

public partial class SavedRecipes : IAsyncDisposable
{
    private const int PageSize = 20;
    private const int MaxTake = 200;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly CultureInfo SpanishCulture = CultureInfo.GetCultureInfo("es-ES");

    private readonly CancellationTokenSource disposal = new();
    private string? searchText;
    private string activeSearch = "";
    private bool onlyFavorites;
    private int take = PageSize;
    private bool isLoading;
    private string? errorMessage;
    private Guid? confirmingId;
    private RecipeListResponse? list;

    private string EmptyMessage => (activeSearch.Length > 0, onlyFavorites) switch
    {
        (true, true) => $"No hay favoritas con «{activeSearch}».",
        (true, false) => $"No hay recetas con «{activeSearch}».",
        (false, true) => "Todavía no has marcado ninguna receta como favorita.",
        _ => "Todavía no hay recetas guardadas."
    };

    protected override Task OnInitializedAsync() => LoadAsync();

    private Task SearchAsync()
    {
        activeSearch = searchText?.Trim() ?? "";
        take = PageSize;
        return LoadAsync();
    }

    private Task FilterAsync(bool favorites)
    {
        onlyFavorites = favorites;
        take = PageSize;
        return LoadAsync();
    }

    private Task FavoriteChangedAsync() => LoadAsync();

    private void FavoriteFailed() => errorMessage = "No se ha podido cambiar la favorita.";

    private Task ShowMoreAsync()
    {
        take = Math.Min(take + PageSize, MaxTake);
        return LoadAsync();
    }

    private async Task LoadAsync()
    {
        var requestedSearch = activeSearch;
        var requestedFavorites = onlyFavorites;
        isLoading = true;
        errorMessage = null;
        confirmingId = null;

        try
        {
            var client = HttpClientFactory.CreateClient("Api");
            var result = await client.GetFromJsonAsync<RecipeListResponse>(
                $"/recipes?take={take}&favorites={(requestedFavorites ? "true" : "false")}&search={Uri.EscapeDataString(requestedSearch)}",
                JsonOptions,
                disposal.Token);

            if (requestedSearch == activeSearch && requestedFavorites == onlyFavorites)
            {
                list = result;
            }
        }
        catch (OperationCanceledException) when (disposal.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException)
        {
            errorMessage = "No se han podido cargar las recetas.";
        }
        finally
        {
            isLoading = false;
        }
    }

    private async Task DeleteAsync(Guid id)
    {
        isLoading = true;

        try
        {
            var client = HttpClientFactory.CreateClient("Api");
            using var response = await client.DeleteAsync($"/recipes/{id}", disposal.Token);
            if (!response.IsSuccessStatusCode && response.StatusCode != HttpStatusCode.NotFound)
            {
                errorMessage = "No se ha podido borrar la receta.";
                return;
            }
        }
        catch (OperationCanceledException) when (disposal.IsCancellationRequested)
        {
            return;
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException)
        {
            errorMessage = "No se ha podido borrar la receta.";
            return;
        }
        finally
        {
            isLoading = false;
        }

        await Marks.ClearAsync(id);
        await LoadAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await disposal.CancelAsync();
        disposal.Dispose();
    }
}
