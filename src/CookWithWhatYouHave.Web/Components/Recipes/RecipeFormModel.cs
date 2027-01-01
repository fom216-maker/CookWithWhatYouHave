using System.ComponentModel.DataAnnotations;
using CookWithWhatYouHave.Contracts;

namespace CookWithWhatYouHave.Web.Components.Recipes;

/// <summary>Editable values of the recipe form, with the same limits the API applies.</summary>
public sealed class RecipeFormModel
{
    [Required(ErrorMessage = "Cuéntanos qué tienes en casa.")]
    [RegularExpression(@"\s*\S[\s\S]*\S\s*", ErrorMessage = "Escribe al menos un ingrediente.")]
    [MaxLength(2000, ErrorMessage = "Usa 2000 caracteres como máximo.")]
    public string Ingredients { get; set; } = "";

    [RegularExpression(@"\s*[0-9]{8,14}\s*", ErrorMessage = "El código de barras tiene entre 8 y 14 números.")]
    public string? Barcode { get; set; }

    public CookingMethod CookingMethod { get; set; } = CookingMethod.PanOven;

    public bool UseLeftovers { get; set; }

    public GenerateRecipeRequest ToRequest() => new()
    {
        Ingredients = Ingredients.Trim(),
        UseLeftovers = UseLeftovers,
        CookingMethod = CookingMethod,
        Barcode = string.IsNullOrWhiteSpace(Barcode) ? null : Barcode.Trim()
    };
}
