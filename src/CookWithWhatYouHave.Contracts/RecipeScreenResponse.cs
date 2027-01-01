namespace CookWithWhatYouHave.Contracts;

/// <summary>A saved recipe screen made of ordered UI blocks.</summary>
public sealed record RecipeScreenResponse(
    Guid Id,
    string Title,
    IReadOnlyList<UiBlock> Blocks,
    bool IsFavorite = false);

/// <summary>A saved recipe shown in the recent list.</summary>
public sealed record RecipeListItemResponse(Guid Id, string Title, DateTimeOffset CreatedAt, bool IsFavorite);

/// <summary>A page of saved recipes, newest first, and how many match in total.</summary>
public sealed record RecipeListResponse(IReadOnlyList<RecipeListItemResponse> Items, int Total);
