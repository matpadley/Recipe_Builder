using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using RecipeIngredients.Models;

namespace RecipeIngredients.Services;

public sealed class RecipeGenerator(
    IIngredientStore ingredients,
    IStapleStore staples,
    IRecipeStore recipes,
    IRecipeCompletionClient client,
    ILogger<RecipeGenerator>? logger = null) : IRecipeGenerator
{
    private static readonly Lazy<string> SystemPrompt = new(() =>
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("pantry-recipe.md")
            ?? throw new InvalidOperationException("pantry-recipe.md prompt is not embedded.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    });

    internal static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public async Task<Recipe> GenerateAsync(string type, int? servings, CancellationToken ct = default)
    {
        var user = BuildUserMessage(
            type, servings,
            await ingredients.GetAllAsync(), await staples.GetAllAsync(), await recipes.GetAllAsync());

        RecipeGenerationException? last = null;
        for (var attempt = 0; attempt < 2; attempt++)
        {
            var text = await client.CompleteAsync(SystemPrompt.Value, user, ct);
            try
            {
                var recipe = ParseRecipe(text);
                await recipes.AddAsync(recipe);
                return recipe;
            }
            catch (RecipeGenerationException ex)
            {
                logger?.LogWarning(ex, "Recipe attempt {Attempt} unusable: {Message}. Raw reply:\n{Reply}",
                    attempt + 1, ex.Message, text);
                last = ex;
            }
        }

        throw last!;
    }

    public static string BuildUserMessage(
        string type, int? servings,
        IEnumerable<Ingredient> stock, IEnumerable<Staple> staples, IEnumerable<Recipe> saved)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Recipe request: {type}");
        sb.AppendLine($"Servings: {servings ?? 2}");
        sb.AppendLine();
        sb.Append(BuildStockSection(stock, staples));

        sb.AppendLine();
        sb.AppendLine("Saved recipes:");
        foreach (var r in saved)
        {
            sb.AppendLine($"- {r.Title}" + (r.IsFavourite ? " (favourite)" : "") +
                          (r.LastUsedUtc is { } d ? $" (last made {d:yyyy-MM-dd})" : ""));
        }

        return sb.ToString();
    }

    /// <summary>The stock and staples lists, shared by the generate and chat prompts.</summary>
    public static string BuildStockSection(IEnumerable<Ingredient> stock, IEnumerable<Staple> staples)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Stock on hand (total = amount x available):");
        foreach (var i in stock.Where(i => i.Available > 0))
        {
            sb.AppendLine($"- {i.Name}: {i.Amount:0.##} {i.Unit} x {i.Available} = {i.Amount * i.Available:0.##} {i.Unit} total" +
                          (i.Frozen ? " (frozen)" : ""));
        }

        sb.AppendLine();
        sb.AppendLine("Kitchen staples:");
        foreach (var s in staples)
        {
            sb.AppendLine($"- {s.Name}: {(s.Available ? "available" : "run out")}");
        }

        return sb.ToString();
    }

    /// <summary>Throws if a model-written recipe is missing the parts a recipe needs.</summary>
    public static void ValidateRecipe(Recipe recipe)
    {
        if (string.IsNullOrWhiteSpace(recipe.Title) || recipe.Ingredients.Count == 0 || recipe.Steps.Count == 0)
        {
            throw new RecipeGenerationException("Generated recipe is missing title, ingredients or steps.");
        }

        if (recipe.Nutrition is null)
        {
            throw new RecipeGenerationException("Generated recipe is missing nutrition.");
        }
    }

    public static Recipe ParseRecipe(string text)
    {
        var start = text.IndexOf('{');
        var end = text.LastIndexOf('}');
        if (start < 0 || end <= start)
        {
            throw new RecipeGenerationException("Claude did not return a JSON recipe.");
        }

        Recipe recipe;
        try
        {
            recipe = JsonSerializer.Deserialize<Recipe>(text[start..(end + 1)], Json)
                ?? throw new RecipeGenerationException("Claude returned an empty recipe.");
        }
        catch (JsonException ex)
        {
            throw new RecipeGenerationException("Claude returned an invalid recipe: " + ex.Message, inner: ex);
        }

        ValidateRecipe(recipe);

        // The model doesn't set these; the app does.
        recipe.Id = 0;
        recipe.IsFavourite = false;
        recipe.LastUsedUtc = null;
        recipe.CreatedAtUtc = DateTime.UtcNow;
        return recipe;
    }
}
