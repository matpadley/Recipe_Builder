using RecipeIngredients.Models;
using RecipeIngredients.Services;

namespace RecipeIngredients.Tests;

public class RecipeChatTests
{
    private static readonly DateTime Created = new(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Used = new(2026, 3, 4, 0, 0, 0, DateTimeKind.Utc);

    private const string Question = """{"reply":"Try coconut milk.","recipe":null}""";

    private const string Edit = """
        Sure:
        {"reply":"Added chilli.","recipe":{"title":"Spicy curry","servings":4,
         "ingredients":[{"name":"Chickpeas","amount":800,"unit":"g"}],
         "nutrition":{"kcal":520,"proteinG":20,"carbsG":60},
         "steps":["Cook."],"tags":["vegetarian"],"id":99,"isFavourite":false}}
        """;

    private static Recipe Current() => new()
    {
        Id = 7, Title = "Curry", IsFavourite = true, LastUsedUtc = Used, CreatedAtUtc = Created,
        Ingredients = [new RecipeIngredient { Name = "Chickpeas", Amount = 400, Unit = MeasurementUnit.g }],
        Steps = ["Cook."],
    };

    private static readonly List<ChatTurn> Asked = [new("user", "make it spicier")];

    [Test]
    public async Task QuestionOnlyReplyHasNoRecipe()
    {
        var result = await Chat(new FakeClient(Question)).ChatAsync(7, Asked);

        Assert.That(result!.Reply, Is.EqualTo("Try coconut milk."));
        Assert.That(result.Recipe, Is.Null);
    }

    [Test]
    public async Task EditReplyKeepsAppOwnedFields()
    {
        var result = await Chat(new FakeClient(Edit)).ChatAsync(7, Asked);

        var r = result!.Recipe!;
        Assert.That(r.Title, Is.EqualTo("Spicy curry"));
        Assert.That(r.Id, Is.EqualTo(7));
        Assert.That(r.IsFavourite, Is.True);
        Assert.That(r.LastUsedUtc, Is.EqualTo(Used));
        Assert.That(r.CreatedAtUtc, Is.EqualTo(Created));
    }

    [Test]
    public async Task MissingRecipeReturnsNull()
    {
        var client = new FakeClient(Question);
        Assert.That(await Chat(client, null).ChatAsync(7, Asked), Is.Null);
        Assert.That(client.Calls, Is.EqualTo(0));
    }

    [Test]
    public async Task RetriesOnceThenSucceeds()
    {
        var client = new FakeClient("not json", Question);
        Assert.That((await Chat(client).ChatAsync(7, Asked))!.Reply, Is.EqualTo("Try coconut milk."));
        Assert.That(client.Calls, Is.EqualTo(2));
    }

    [Test]
    public void FailsAfterTwoBadReplies()
    {
        var client = new FakeClient("nope", """{"reply":"x","recipe":{"title":"No unit","ingredients":[{"name":"A","amount":1,"unit":"oz"}]}}""");
        Assert.ThrowsAsync<RecipeGenerationException>(() => Chat(client).ChatAsync(7, Asked));
        Assert.That(client.Calls, Is.EqualTo(2));
    }

    [Test]
    public async Task SystemPromptHasRecipeStockAndStaples()
    {
        var client = new FakeClient(Question);
        await Chat(client).ChatAsync(7, Asked);

        Assert.That(client.LastSystem, Does.Contain("\"title\":\"Curry\""));
        Assert.That(client.LastSystem, Does.Contain("- Lentils: 500 g x 2 = 1000 g total"));
        Assert.That(client.LastSystem, Does.Contain("- Cumin: run out"));
        Assert.That(client.LastMessages, Is.EqualTo(Asked));
    }

    [TestCase(null)]
    [TestCase("empty")]
    [TestCase("assistant-first")]
    [TestCase("assistant-last")]
    [TestCase("bad-role")]
    [TestCase("blank")]
    [TestCase("not-alternating")]
    public void RejectsBadHistory(string? kind)
    {
        List<ChatTurn>? messages = kind switch
        {
            null => null,
            "empty" => [],
            "assistant-first" => [new("assistant", "hi"), new("user", "hey")],
            "assistant-last" => [new("user", "hi"), new("assistant", "hey")],
            "bad-role" => [new("system", "hi")],
            "blank" => [new("user", "  ")],
            _ => [new("user", "a"), new("user", "b")],
        };

        Assert.That(RecipeChat.ValidateMessages(messages), Is.Not.Null);
    }

    [Test]
    public void AcceptsAlternatingHistoryEndingWithUser() =>
        Assert.That(RecipeChat.ValidateMessages([new("user", "a"), new("assistant", "b"), new("user", "c")]), Is.Null);

    private static RecipeChat Chat(FakeClient client, Recipe? current) =>
        new(new FakeIngredients(), new FakeStaples(), new FakeRecipes(current), client);

    private static RecipeChat Chat(FakeClient client) => Chat(client, Current());

    private sealed class FakeClient(params string[] replies) : IRecipeChatClient
    {
        public int Calls;
        public string LastSystem = "";
        public IReadOnlyList<ChatTurn> LastMessages = [];

        public Task<string> CompleteAsync(string system, IReadOnlyList<ChatTurn> messages, CancellationToken ct)
        {
            LastSystem = system;
            LastMessages = messages;
            return Task.FromResult(replies[Calls++]);
        }
    }

    private sealed class FakeRecipes(Recipe? recipe) : IRecipeStore
    {
        public Task<List<Recipe>> GetAllAsync() => Task.FromResult(new List<Recipe>());
        public Task<Recipe?> GetAsync(int id) => Task.FromResult(recipe);
        public Task AddAsync(Recipe r) => Task.CompletedTask;
        public Task<Recipe?> UpdateAsync(int id, Recipe updated) => Task.FromResult<Recipe?>(null);
        public Task SetFavouriteAsync(int id, bool isFavourite) => Task.CompletedTask;
        public Task MarkUsedAsync(int id) => Task.CompletedTask;
        public Task ReplaceAllAsync(List<Recipe> recipes) => Task.CompletedTask;
        public Task<bool> DeleteAsync(int id) => Task.FromResult(false);
    }

    private sealed class FakeIngredients : IIngredientStore
    {
        public Task<List<Ingredient>> GetAllAsync() => Task.FromResult(new List<Ingredient>
        {
            new() { Name = "Lentils", Amount = 500, Unit = MeasurementUnit.g, Available = 2 },
        });
        public Task AddAsync(Ingredient ingredient) => Task.CompletedTask;
        public Task<bool> UpdateAsync(Ingredient updated) => Task.FromResult(false);
        public Task<List<UsageLine>> UseAsync(IEnumerable<RecipeIngredient> used) => Task.FromResult(new List<UsageLine>());
        public Task ReplaceAllAsync(List<Ingredient> ingredients) => Task.CompletedTask;
        public Task<bool> DeleteAsync(int id) => Task.FromResult(false);
    }

    private sealed class FakeStaples : IStapleStore
    {
        public Task<List<Staple>> GetAllAsync() => Task.FromResult(new List<Staple>
        {
            new() { Name = "Cumin", Available = false },
        });
        public Task AddAsync(Staple staple) => Task.CompletedTask;
        public Task<bool> UpdateAsync(Staple updated) => Task.FromResult(false);
        public Task ReplaceAllAsync(List<Staple> staples) => Task.CompletedTask;
        public Task<bool> DeleteAsync(int id) => Task.FromResult(false);
    }
}
