using RecipeIngredients.Models;

namespace RecipeIngredients.Services;

public interface IRecipeStore
{
    Task<List<Recipe>> GetAllAsync();
    Task<Recipe?> GetAsync(int id);
    Task AddAsync(Recipe recipe);
    /// <summary>Replaces the editable fields; keeps id, favourite, last used and created date.</summary>
    Task<Recipe?> UpdateAsync(int id, Recipe updated);
    Task SetFavouriteAsync(int id, bool isFavourite);
    Task MarkUsedAsync(int id);
    Task ReplaceAllAsync(List<Recipe> recipes);
    Task<bool> DeleteAsync(int id);
}
