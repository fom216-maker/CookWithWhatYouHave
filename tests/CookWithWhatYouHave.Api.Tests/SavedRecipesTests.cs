using System.Net;
using System.Net.Http.Json;
using CookWithWhatYouHave.Api.Recipes;
using CookWithWhatYouHave.Contracts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace CookWithWhatYouHave.Api.Tests;

public sealed class SavedRecipesTests
{
    [Fact]
    public async Task Deleting_a_saved_recipe_returns_no_content_and_then_not_found()
    {
        var store = new RecordingStore();
        await using var factory = CreateFactory(store);
        using var client = factory.CreateClient();

        using var first = await client.DeleteAsync($"/recipes/{store.SavedId}");
        using var second = await client.DeleteAsync($"/recipes/{store.SavedId}");

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, second.StatusCode);
    }

    [Theory]
    [InlineData("/recipes", null, 12)]
    [InlineData("/recipes?search=pan%20duro&take=24", "pan duro", 24)]
    [InlineData("/recipes?take=0", null, 1)]
    [InlineData("/recipes?take=5000", null, 200)]
    public async Task List_passes_the_search_and_a_bounded_size(string url, string? search, int take)
    {
        var store = new RecordingStore();
        await using var factory = CreateFactory(store);
        using var client = factory.CreateClient();

        var list = await client.GetFromJsonAsync<RecipeListResponse>(url);

        Assert.Equal(1, list?.Total);
        Assert.Equal(search, store.Search);
        Assert.Equal(take, store.Take);
    }

    private static WebApplicationFactory<Program> CreateFactory(IGeneratedRecipeStore store) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureTestServices(services => services.AddSingleton(store));
        });

    private sealed class RecordingStore : IGeneratedRecipeStore
    {
        private bool deleted;

        public Guid SavedId { get; } = Guid.NewGuid();

        public string? Search { get; private set; }

        public int Take { get; private set; }

        public Task SaveAsync(RecipeScreenResponse screen, string ingredients, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<RecipeScreenResponse?> GetAsync(Guid id, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<RecipeListResponse> ListAsync(string? search, int take, CancellationToken cancellationToken)
        {
            Search = search;
            Take = take;
            return Task.FromResult(new RecipeListResponse([new(SavedId, "Migas", DateTimeOffset.UtcNow)], 1));
        }

        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
        {
            var found = id == SavedId && !deleted;
            deleted |= found;
            return Task.FromResult(found);
        }
    }
}
