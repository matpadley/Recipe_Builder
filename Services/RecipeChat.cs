using System.Reflection;
using System.Text.Json;
using RecipeIngredients.Models;

namespace RecipeIngredients.Services;

public sealed record ChatResult(string Reply, Recipe? Recipe);

public interface IRecipeChat
{
    /// <summary>Continues a chat about a saved recipe. Returns null if the recipe doesn't exist.
    /// A changed recipe is returned as a proposal; nothing is saved.</summary>
    Task<ChatResult?> ChatAsync(int recipeId, IReadOnlyList<ChatTurn> messages, CancellationToken ct = default);
}

public sealed class RecipeChat(
    IIngredientStore ingredients,
    IStapleStore staples,
    IRecipeStore recipes,
    IRecipeChatClient client,
    ILogger<RecipeChat>? logger = null) : IRecipeChat
{
    private static readonly Lazy<string> SystemPrompt = new(() =>
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("recipe-chat.md")
            ?? throw new InvalidOperationException("recipe-chat.md prompt is not embedded.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    });

    public async Task<ChatResult?> ChatAsync(int recipeId, IReadOnlyList<ChatTurn> messages, CancellationToken ct = default)
    {
        if (await recipes.GetAsync(recipeId) is not { } current)
        {
            return null;
        }

        var system = BuildSystemPrompt(SystemPrompt.Value, current, await ingredients.GetAllAsync(), await staples.GetAllAsync());

        RecipeGenerationException? last = null;
        for (var attempt = 0; attempt < 2; attempt++)
        {
            var text = await client.CompleteAsync(system, messages, ct);
            try
            {
                return ParseReply(text, current);
            }
            catch (RecipeGenerationException ex)
            {
                logger?.LogWarning(ex, "Chat attempt {Attempt} unusable: {Message}. Raw reply:\n{Reply}",
                    attempt + 1, ex.Message, text);
                last = ex;
            }
        }

        throw last!;
    }

    /// <summary>Returns an error message if the chat history is unusable, otherwise null.</summary>
    public static string? ValidateMessages(IReadOnlyList<ChatTurn>? messages)
    {
        if (messages is not { Count: > 0 })
        {
            return "messages is required";
        }

        for (var i = 0; i < messages.Count; i++)
        {
            var m = messages[i];
            if (m.Role is not ("user" or "assistant"))
            {
                return "role must be 'user' or 'assistant'";
            }

            if (string.IsNullOrWhiteSpace(m.Content))
            {
                return "content must not be blank";
            }

            if (m.Role != (i % 2 == 0 ? "user" : "assistant"))
            {
                return "messages must start with 'user' and alternate user/assistant";
            }
        }

        return messages[^1].Role == "user" ? null : "the last message must be from 'user'";
    }

    public static string BuildSystemPrompt(
        string prompt, Recipe current, IEnumerable<Ingredient> stock, IEnumerable<Staple> staples) =>
        prompt + "\n\n## Current recipe\n\n" +
        JsonSerializer.Serialize(current, RecipeGenerator.Json) + "\n\n" +
        RecipeGenerator.BuildStockSection(stock, staples);

    public static ChatResult ParseReply(string text, Recipe current)
    {
        var start = text.IndexOf('{');
        var end = text.LastIndexOf('}');
        if (start < 0 || end <= start)
        {
            throw new RecipeGenerationException("Claude did not return a JSON reply.");
        }

        ChatReply? reply;
        try
        {
            reply = JsonSerializer.Deserialize<ChatReply>(text[start..(end + 1)], RecipeGenerator.Json);
        }
        catch (JsonException ex)
        {
            throw new RecipeGenerationException("Claude returned an invalid reply: " + ex.Message, inner: ex);
        }

        if (reply is null || string.IsNullOrWhiteSpace(reply.Reply))
        {
            throw new RecipeGenerationException("Claude returned an empty reply.");
        }

        if (reply.Recipe is { } proposed)
        {
            RecipeGenerator.ValidateRecipe(proposed);
            proposed.Id = current.Id;
            proposed.IsFavourite = current.IsFavourite;
            proposed.LastUsedUtc = current.LastUsedUtc;
            proposed.CreatedAtUtc = current.CreatedAtUtc;
        }

        return new ChatResult(reply.Reply.Trim(), reply.Recipe);
    }

    private sealed record ChatReply(string? Reply, Recipe? Recipe);
}
