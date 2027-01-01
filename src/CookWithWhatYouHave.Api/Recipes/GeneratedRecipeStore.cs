using System.Text.Json;
using CookWithWhatYouHave.Api.Data;
using CookWithWhatYouHave.Contracts;
using Microsoft.EntityFrameworkCore;

namespace CookWithWhatYouHave.Api.Recipes;

public sealed class GeneratedRecipeStore(AppDbContext context) : IGeneratedRecipeStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task SaveAsync(RecipeScreenResponse screen, string ingredients, CancellationToken cancellationToken)
    {
        context.GeneratedRecipes.Add(new GeneratedRecipe
        {
            Id = screen.Id,
            Title = screen.Title,
            Ingredients = ingredients,
            CreatedAt = DateTimeOffset.UtcNow,
            ScreenJson = JsonSerializer.Serialize(screen, JsonOptions)
        });

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<RecipeScreenResponse?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var saved = await context.GeneratedRecipes
            .AsNoTracking()
            .Where(recipe => recipe.Id == id)
            .Select(recipe => new { recipe.ScreenJson, recipe.IsFavorite })
            .FirstOrDefaultAsync(cancellationToken);

        if (saved is null)
        {
            return null;
        }

        var screen = JsonSerializer.Deserialize<RecipeScreenResponse>(saved.ScreenJson, JsonOptions);
        return screen is null ? null : screen with { IsFavorite = saved.IsFavorite };
    }

    public async Task<RecipeListResponse> ListAsync(
        string? search,
        bool onlyFavorites,
        int take,
        CancellationToken cancellationToken)
    {
        var recipes = context.GeneratedRecipes.AsNoTracking();
        if (onlyFavorites)
        {
            recipes = recipes.Where(recipe => recipe.IsFavorite);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{EscapeLike(search.Trim())}%";
            recipes = recipes.Where(recipe =>
                EF.Functions.ILike(EF.Functions.Unaccent(recipe.Title), EF.Functions.Unaccent(pattern), "\\")
                || EF.Functions.ILike(EF.Functions.Unaccent(recipe.Ingredients), EF.Functions.Unaccent(pattern), "\\"));
        }

        var total = await recipes.CountAsync(cancellationToken);
        var items = await recipes
            .OrderByDescending(recipe => recipe.CreatedAt)
            .Take(take)
            .Select(recipe => new RecipeListItemResponse(recipe.Id, recipe.Title, recipe.CreatedAt, recipe.IsFavorite))
            .ToListAsync(cancellationToken);

        return new RecipeListResponse(items, total);
    }

    public async Task<bool> SetFavoriteAsync(Guid id, bool isFavorite, CancellationToken cancellationToken)
    {
        var updated = await context.GeneratedRecipes
            .Where(recipe => recipe.Id == id)
            .ExecuteUpdateAsync(
                update => update.SetProperty(recipe => recipe.IsFavorite, isFavorite),
                cancellationToken);

        return updated > 0;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var deleted = await context.GeneratedRecipes
            .Where(recipe => recipe.Id == id)
            .ExecuteDeleteAsync(cancellationToken);

        return deleted > 0;
    }

    private static string EscapeLike(string text) =>
        text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
