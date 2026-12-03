using RecipeIngredients.Models;
using RecipeIngredients.Services;

namespace RecipeIngredients.Tests;

public class RecipeGeneratorTests
{
    private const string Valid = """
        Here you go:
        {"title":"Chickpea curry","servings":2,
         "ingredients":[{"name":"Chickpeas","amount":400,"unit":"g"},{"name":"Salt","note":"to taste"}],
         "nutrition":{"kcal":500,"proteinG":20,"carbsG":60},
         "steps":["Cook."],"tags":["vegetarian","dinner"],"isFavourite":true,"id":99}
        """;

    [Test]
    public void ParseRecipe_ReadsJsonAndResetsAppOwnedFields()
    {
        var r = RecipeGenerator.ParseRecipe(Valid);

        Assert.That(r.Title, Is.EqualTo("Chickpea curry"));
        Assert.That(r.Ingredients[0].Unit, Is.EqualTo(MeasurementUnit.g));
        Assert.That(r.Ingredients[1].Amount, Is.Null);
        Assert.That(r.Id, Is.EqualTo(0));
        Assert.That(r.IsFavourite, Is.False);
    }

    [TestCase("no json at all")]
    [TestCase("""{"title":"x","ingredients":[],"steps":["a"],"nutrition":{"kcal":1}}""")]
    [TestCase("""{"title":"x","ingredients":[{"name":"a","amount":1,"unit":"oz"}],"steps":["a"],"nutrition":{"kcal":1}}""")]
    [TestCase("""{"title":"x","ingredients":[{"name":"a"}],"steps":["a"]}""")]
    public void ParseRecipe_RejectsInvalidOutput(string text) =>
        Assert.Throws<RecipeGenerationException>(() => RecipeGenerator.ParseRecipe(text));

    [Test]
    public void BuildUserMessage_ListsTotalsStaplesAndSavedRecipes()
    {
        var msg = RecipeGenerator.BuildUserMessage(
            "curry", null,
            [new Ingredient { Name = "Chickpeas", Amount = 400, Unit = MeasurementUnit.g, Available = 2, Frozen = true }],
            [new Staple { Name = "Cumin", Available = false }],
            [new Recipe { Title = "Dal", IsFavourite = true }]);

        Assert.That(msg, Does.Contain("Recipe request: curry"));
        Assert.That(msg, Does.Contain("800 g total"));
        Assert.That(msg, Does.Contain("(frozen)"));
        Assert.That(msg, Does.Contain("Cumin: run out"));
        Assert.That(msg, Does.Contain("Dal (favourite)"));
    }

    [Test]
    public async Task GenerateAsync_RetriesOnceThenSaves()
    {
        var client = new FakeClient("garbage", Valid);
        var recipes = new FakeRecipeStore();
        var gen = new RecipeGenerator(new FakeIngredientStore(), new FakeStapleStore(), recipes, client);

        var r = await gen.GenerateAsync("curry", null);

        Assert.That(client.Calls, Is.EqualTo(2));
        Assert.That(recipes.Added, Has.Count.EqualTo(1));
        Assert.That(r.Title, Is.EqualTo("Chickpea curry"));
    }

    [Test]
    public void GenerateAsync_FailsAfterTwoBadReplies()
    {
        var gen = new RecipeGenerator(new FakeIngredientStore(), new FakeStapleStore(),
            new FakeRecipeStore(), new FakeClient("bad", "worse"));

        Assert.ThrowsAsync<RecipeGenerationException>(() => gen.GenerateAsync("curry", null));
    }

    private sealed class FakeClient(params string[] replies) : IRecipeCompletionClient
    {
        public int Calls;
        public Task<string> CompleteAsync(string system, string user, CancellationToken ct) =>
            Task.FromResult(replies[Calls++]);
    }

    private sealed class FakeRecipeStore : IRecipeStore
    {
        public List<Recipe> Added = [];
        public Task<List<Recipe>> GetAllAsync() => Task.FromResult(new List<Recipe>());
        public Task<Recipe?> GetAsync(int id) => Task.FromResult<Recipe?>(null);
        public Task AddAsync(Recipe recipe) { Added.Add(recipe); return Task.CompletedTask; }
        public Task<Recipe?> UpdateAsync(int id, Recipe updated) => Task.FromResult<Recipe?>(null);
        public Task SetFavouriteAsync(int id, bool isFavourite) => Task.CompletedTask;
        public Task MarkUsedAsync(int id) => Task.CompletedTask;
        public Task ReplaceAllAsync(List<Recipe> recipes) => Task.CompletedTask;
        public Task<bool> DeleteAsync(int id) => Task.FromResult(false);
    }

    private sealed class FakeIngredientStore : IIngredientStore
    {
        public Task<List<Ingredient>> GetAllAsync() => Task.FromResult(new List<Ingredient>());
        public Task AddAsync(Ingredient ingredient) => Task.CompletedTask;
        public Task<bool> UpdateAsync(Ingredient updated) => Task.FromResult(false);
        public Task<List<UsageLine>> UseAsync(IEnumerable<RecipeIngredient> used) => Task.FromResult(new List<UsageLine>());
        public Task ReplaceAllAsync(List<Ingredient> ingredients) => Task.CompletedTask;
        public Task<bool> DeleteAsync(int id) => Task.FromResult(false);
    }

    private sealed class FakeStapleStore : IStapleStore
    {
        public Task<List<Staple>> GetAllAsync() => Task.FromResult(new List<Staple>());
        public Task AddAsync(Staple staple) => Task.CompletedTask;
        public Task<bool> UpdateAsync(Staple updated) => Task.FromResult(false);
        public Task ReplaceAllAsync(List<Staple> staples) => Task.CompletedTask;
        public Task<bool> DeleteAsync(int id) => Task.FromResult(false);
    }
}
