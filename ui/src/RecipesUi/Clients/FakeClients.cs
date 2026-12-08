using RecipesUi.Models;

namespace RecipesUi.Clients;

// In-memory demo data so the UI can be reviewed before the services are linked.
// Registered as singletons: changes live until the app restarts.

public sealed class FakePantryClient : IPantryClient
{
    private readonly List<Ingredient> _ingredients =
    [
        new() { Id = 1, Name = "Chickpeas", Amount = 400, Unit = MeasurementUnit.g, Available = 3, Canned = true },
        new() { Id = 2, Name = "Coconut milk", Amount = 400, Unit = MeasurementUnit.ml, Available = 2, Canned = true },
        new() { Id = 3, Name = "Basmati rice", Amount = 1, Unit = MeasurementUnit.kg, Available = 1 },
        new() { Id = 4, Name = "Spinach", Amount = 200, Unit = MeasurementUnit.g, Available = 2, Frozen = true },
        new() { Id = 5, Name = "Red lentils", Amount = 500, Unit = MeasurementUnit.g, Available = 1 },
        new() { Id = 6, Name = "Onion", Amount = 1, Unit = MeasurementUnit.pcs, Available = 6 },
        new() { Id = 7, Name = "Chopped tomatoes", Amount = 400, Unit = MeasurementUnit.g, Available = 4, Canned = true },
        new() { Id = 8, Name = "Tofu", Amount = 280, Unit = MeasurementUnit.g, Available = 2 },
    ];

    private readonly List<Staple> _staples =
    [
        new() { Id = 1, Name = "Ground cumin" }, new() { Id = 2, Name = "Paprika" },
        new() { Id = 3, Name = "Chilli flakes" }, new() { Id = 4, Name = "Olive oil" },
        new() { Id = 5, Name = "Soy sauce" }, new() { Id = 6, Name = "Garam masala", Available = false },
        new() { Id = 7, Name = "Dried oregano" },
    ];

    public Task<IReadOnlyList<Ingredient>> GetIngredientsAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Ingredient>>(_ingredients.OrderBy(i => i.Name).ToList());

    public Task SaveIngredientAsync(Ingredient i, CancellationToken ct = default)
    {
        if (i.Id == 0)
        {
            i.Id = _ingredients.Count == 0 ? 1 : _ingredients.Max(x => x.Id) + 1;
            _ingredients.Add(i);
        }
        else
        {
            var idx = _ingredients.FindIndex(x => x.Id == i.Id);
            if (idx >= 0) _ingredients[idx] = i;
        }
        return Task.CompletedTask;
    }

    public Task DeleteIngredientAsync(int id, CancellationToken ct = default)
    {
        _ingredients.RemoveAll(i => i.Id == id);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Staple>> GetStaplesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Staple>>(_staples.OrderBy(s => s.Name).ToList());

    public Task SaveStapleAsync(Staple s, CancellationToken ct = default)
    {
        if (s.Id == 0)
        {
            s.Id = _staples.Count == 0 ? 1 : _staples.Max(x => x.Id) + 1;
            _staples.Add(s);
        }
        else
        {
            var idx = _staples.FindIndex(x => x.Id == s.Id);
            if (idx >= 0) _staples[idx] = s;
        }
        return Task.CompletedTask;
    }

    public Task DeleteStapleAsync(int id, CancellationToken ct = default)
    {
        _staples.RemoveAll(s => s.Id == id);
        return Task.CompletedTask;
    }
}

public sealed class FakeRecipeClient : IRecipeClient
{
    private readonly List<Recipe> _recipes =
    [
        new()
        {
            Id = 1, Title = "Chickpea & Spinach Curry", Description = "A quick weeknight curry using tinned chickpeas.",
            Servings = 2, PrepMinutes = 10, CookMinutes = 25, IsFavourite = true, LastUsedUtc = DateTime.UtcNow.AddDays(-4),
            Nutrition = new() { Kcal = 520, ProteinG = 22, CarbsG = 68 },
            Ingredients =
            [
                new() { Name = "Chickpeas", Amount = 400, Unit = MeasurementUnit.g, Note = "drained" },
                new() { Name = "Spinach", Amount = 100, Unit = MeasurementUnit.g },
                new() { Name = "Coconut milk", Amount = 200, Unit = MeasurementUnit.ml },
                new() { Name = "Onion", Amount = 1, Unit = MeasurementUnit.pcs, Note = "finely diced" },
                new() { Name = "Ground cumin", Amount = 1, Unit = MeasurementUnit.tsp },
                new() { Name = "Salt", Note = "to taste" },
            ],
            Steps =
            [
                "Soften the onion in a splash of oil over a medium heat for 5 minutes.",
                "Add the cumin and cook for 30 seconds, then add the chickpeas and coconut milk.",
                "Simmer for 15 minutes, stir in the spinach and cook for 3 minutes more.",
            ],
            Tags = ["dinner", "curry", "vegetarian"], Notes = "Keeps in the fridge for 3 days.",
        },
        new()
        {
            Id = 2, Title = "Red Lentil Soup", Description = "Warming and filling, ready in half an hour.",
            Servings = 4, PrepMinutes = 10, CookMinutes = 25,
            Nutrition = new() { Kcal = 380, ProteinG = 20, CarbsG = 55 },
            Ingredients =
            [
                new() { Name = "Red lentils", Amount = 250, Unit = MeasurementUnit.g },
                new() { Name = "Chopped tomatoes", Amount = 400, Unit = MeasurementUnit.g },
                new() { Name = "Onion", Amount = 1, Unit = MeasurementUnit.pcs },
            ],
            Steps = ["Fry the onion until soft.", "Add the lentils, tomatoes and 800 ml water.", "Simmer for 20 minutes and blend."],
            Tags = ["lunch", "soup", "vegetarian"],
        },
        new()
        {
            Id = 3, Title = "Silken Tofu Chocolate Pudding", Description = "A light dessert that needs no cooking.",
            Servings = 2, PrepMinutes = 10, CookMinutes = 0, IsFavourite = true,
            Nutrition = new() { Kcal = 240, ProteinG = 9, CarbsG = 28 },
            Ingredients = [new() { Name = "Tofu", Amount = 280, Unit = MeasurementUnit.g }, new() { Name = "Cocoa powder", Amount = 2, Unit = MeasurementUnit.tbsp }],
            Steps = ["Blend everything until smooth.", "Chill for 1 hour."],
            Tags = ["dessert", "vegetarian"],
        },
    ];

    public Task<IReadOnlyList<Recipe>> ListAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Recipe>>(_recipes.OrderBy(r => r.Title).ToList());

    public Task<Recipe?> GetAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(_recipes.FirstOrDefault(r => r.Id == id));

    public Task CreateAsync(Recipe recipe, CancellationToken ct = default)
    {
        recipe.Id = _recipes.Count == 0 ? 1 : _recipes.Max(r => r.Id) + 1;
        _recipes.Add(recipe);
        return Task.CompletedTask;
    }

    public async Task<Recipe> GenerateAsync(string type, CancellationToken ct = default)
    {
        await Task.Delay(1500, ct);
        var recipe = new Recipe
        {
            Title = $"Demo {type.Trim()}", Description = "A demo recipe (no recipe service configured).",
            Servings = 2, PrepMinutes = 5, CookMinutes = 10,
            Nutrition = new() { Kcal = 400, ProteinG = 15, CarbsG = 50 },
            Ingredients = [new() { Name = "Rice", Amount = 150, Unit = MeasurementUnit.g }],
            Steps = ["Cook the rice for 10 minutes."],
            Tags = ["vegetarian", type.Trim().ToLowerInvariant()],
        };
        await CreateAsync(recipe, ct);
        return recipe;
    }

    public Task SetFavouriteAsync(int id, bool favourite, CancellationToken ct = default)
    {
        var r = _recipes.FirstOrDefault(x => x.Id == id);
        if (r != null) r.IsFavourite = favourite;
        return Task.CompletedTask;
    }

    public Task MarkMadeAsync(int id, CancellationToken ct = default)
    {
        var r = _recipes.FirstOrDefault(x => x.Id == id);
        if (r != null) r.LastUsedUtc = DateTime.UtcNow;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(int id, CancellationToken ct = default)
    {
        _recipes.RemoveAll(r => r.Id == id);
        return Task.CompletedTask;
    }
}

