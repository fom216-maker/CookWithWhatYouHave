using System.Net.Http.Json;
using System.Text.Json;
using CookWithWhatYouHave.Contracts;
using CookWithWhatYouHave.Web.Components.Recipes;
using Microsoft.AspNetCore.Components;

namespace CookWithWhatYouHave.Web.Components.Pages;

public partial class Home : IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly List<RecipeListItemResponse> recent = [];
    private readonly RecipeFormModel form = new();
    private bool isLoading;
    private string? errorMessage;
    private RecipeScreenResponse? screen;
    private ElementReference result;
    private bool showResult;
    private CancellationTokenSource? requestCancellation;

    protected override async Task OnInitializedAsync()
    {
        await LoadRecentAsync();
    }

    private async Task GenerateAsync()
    {
        errorMessage = null;
        screen = null;
        isLoading = true;
        requestCancellation?.Cancel();
        requestCancellation?.Dispose();
        requestCancellation = new CancellationTokenSource();
        var cancellationToken = requestCancellation.Token;

        try
        {
            var client = HttpClientFactory.CreateClient("Api");
            using var response = await client.PostAsJsonAsync(
                "/recipes/generate",
                form.ToRequest(),
                JsonOptions,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                errorMessage = await ReadProblemAsync(response, cancellationToken);
                return;
            }

            screen = await response.Content.ReadFromJsonAsync<RecipeScreenResponse>(JsonOptions, cancellationToken);
            showResult = screen is not null;
            await LoadRecentAsync();
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && screen is null)
        {
            errorMessage = "La receta está tardando demasiado. Inténtalo de nuevo.";
        }
        catch (OperationCanceledException)
        {
        }
        catch (HttpRequestException)
        {
            errorMessage = "No se ha podido contactar con la API.";
        }
        finally
        {
            isLoading = false;
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (showResult && screen is not null)
        {
            showResult = false;
            await result.FocusAsync();
        }
    }

    private Task CookAgain()
    {
        screen = null;
        return LoadRecentAsync();
    }

    private void CancelGeneration() => requestCancellation?.Cancel();

    private async Task LoadRecentAsync()
    {
        try
        {
            var client = HttpClientFactory.CreateClient("Api");
            var list = await client.GetFromJsonAsync<RecipeListResponse>("/recipes?take=8", JsonOptions);
            recent.Clear();
            if (list is not null)
            {
                recent.AddRange(list.Items);
            }
        }
        catch (HttpRequestException)
        {
            recent.Clear();
        }
    }

    private static async Task<string> ReadProblemAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<ProblemBody>(JsonOptions, cancellationToken);
            if (!string.IsNullOrWhiteSpace(problem?.Detail))
            {
                return problem.Detail;
            }
        }
        catch (JsonException)
        {
        }

        return "No se ha podido generar la receta.";
    }

    public async ValueTask DisposeAsync()
    {
        if (requestCancellation is not null)
        {
            await requestCancellation.CancelAsync();
            requestCancellation.Dispose();
        }
    }

    private sealed class ProblemBody
    {
        public string? Detail { get; set; }
    }
}
