using RecipeIngredients.Models;

namespace RecipeIngredients.Services;

public interface IRecipeGenerator
{
    /// <summary>Generates a recipe from the stock on hand and saves it.</summary>
    Task<Recipe> GenerateAsync(string type, int? servings, CancellationToken ct = default);
}

/// <summary>Thrown when Claude is not configured or its output can't be used.</summary>
public sealed class RecipeGenerationException(string message, bool notConfigured = false, Exception? inner = null)
    : Exception(message, inner)
{
    public bool NotConfigured { get; } = notConfigured;
}

/// <summary>Sends one system + user prompt to a model and returns its text reply.</summary>
public interface IRecipeCompletionClient
{
    Task<string> CompleteAsync(string system, string user, CancellationToken ct);
}

/// <summary>One message in a chat; Role is "user" or "assistant".</summary>
public sealed record ChatTurn(string Role, string Content);

/// <summary>Sends a system prompt plus a conversation to a model and returns its text reply.</summary>
public interface IRecipeChatClient
{
    Task<string> CompleteAsync(string system, IReadOnlyList<ChatTurn> messages, CancellationToken ct);
}
