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
    [InlineData("/recipes", null, false, 12)]
    [InlineData("/recipes?search=pan%20duro&take=24", "pan duro", false, 24)]
    [InlineData("/recipes?favorites=true", null, true, 12)]
    [InlineData("/recipes?take=0", null, false, 1)]
    [InlineData("/recipes?take=5000", null, false, 200)]
    public async Task List_passes_the_filters_and_a_bounded_size(string url, string? search, bool favorites, int take)
    {
        var store = new RecordingStore();
        await using var factory = CreateFactory(store);
        using var client = factory.CreateClient();

        var list = await client.GetFromJsonAsync<RecipeListResponse>(url);

        Assert.Equal(1, list?.Total);
        Assert.Equal(search, store.Search);
        Assert.Equal(favorites, store.OnlyFavorites);
        Assert.Equal(take, store.Take);
    }

    [Fact]
    public async Task Favorite_can_be_added_and_removed()
    {
        var store = new RecordingStore();
        await using var factory = CreateFactory(store);
        using var client = factory.CreateClient();

        using var added = await client.PutAsync($"/recipes/{store.SavedId}/favorite", null);
        var afterAdding = store.IsFavorite;
        using var removed = await client.DeleteAsync($"/recipes/{store.SavedId}/favorite");
        using var unknown = await client.PutAsync($"/recipes/{Guid.NewGuid()}/favorite", null);

        Assert.Equal(HttpStatusCode.NoContent, added.StatusCode);
        Assert.True(afterAdding);
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.False(store.IsFavorite);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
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

        public bool OnlyFavorites { get; private set; }

        public bool IsFavorite { get; private set; }

        public Task SaveAsync(RecipeScreenResponse screen, string ingredients, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<RecipeScreenResponse?> GetAsync(Guid id, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<RecipeListResponse> ListAsync(
            string? search,
            bool onlyFavorites,
            int take,
            CancellationToken cancellationToken)
        {
            OnlyFavorites = onlyFavorites;
            Search = search;
            Take = take;
            return Task.FromResult(new RecipeListResponse([new(SavedId, "Migas", DateTimeOffset.UtcNow, IsFavorite)], 1));
        }

        public Task<bool> SetFavoriteAsync(Guid id, bool isFavorite, CancellationToken cancellationToken)
        {
            if (id != SavedId)
            {
                return Task.FromResult(false);
            }

            IsFavorite = isFavorite;
            return Task.FromResult(true);
        }

        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
        {
            var found = id == SavedId && !deleted;
            deleted |= found;
            return Task.FromResult(found);
        }
    }
}
