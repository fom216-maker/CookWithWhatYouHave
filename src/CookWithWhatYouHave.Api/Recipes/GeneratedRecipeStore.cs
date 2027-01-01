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
        var json = await context.GeneratedRecipes
            .AsNoTracking()
            .Where(recipe => recipe.Id == id)
            .Select(recipe => recipe.ScreenJson)
            .FirstOrDefaultAsync(cancellationToken);

        return json is null ? null : JsonSerializer.Deserialize<RecipeScreenResponse>(json, JsonOptions);
    }

    public async Task<RecipeListResponse> ListAsync(string? search, int take, CancellationToken cancellationToken)
    {
        var recipes = context.GeneratedRecipes.AsNoTracking();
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
            .Select(recipe => new RecipeListItemResponse(recipe.Id, recipe.Title, recipe.CreatedAt))
            .ToListAsync(cancellationToken);

        return new RecipeListResponse(items, total);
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
