using RecipesUi.Models;

namespace RecipesUi.Clients;

// One client per microservice. The UI only talks to these interfaces, so the
// fake in-memory implementations can later be swapped for HTTP clients.

public interface IPantryClient
{
    Task<IReadOnlyList<Ingredient>> GetIngredientsAsync(CancellationToken ct = default);
    Task SaveIngredientAsync(Ingredient ingredient, CancellationToken ct = default); // Id 0 = create
    Task DeleteIngredientAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<Staple>> GetStaplesAsync(CancellationToken ct = default);
    Task SaveStapleAsync(Staple staple, CancellationToken ct = default); // Id 0 = create
    Task DeleteStapleAsync(int id, CancellationToken ct = default);
}

public interface IRecipeClient
{
    Task<IReadOnlyList<Recipe>> ListAsync(CancellationToken ct = default);
    Task<Recipe?> GetAsync(int id, CancellationToken ct = default);
    Task CreateAsync(Recipe recipe, CancellationToken ct = default); // Id is assigned by the service
    Task<Recipe> GenerateAsync(string type, CancellationToken ct = default); // Claude writes and saves a recipe from current stock
    Task SetFavouriteAsync(int id, bool favourite, CancellationToken ct = default);
    Task MarkMadeAsync(int id, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

