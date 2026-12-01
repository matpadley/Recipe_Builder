using Anthropic;
using Anthropic.Models.Messages;

namespace RecipeIngredients.Services;

public sealed class ClaudeCompletionClient(IConfiguration config) : IRecipeCompletionClient
{
    private const string DefaultModel = "claude-opus-5-5";

    public async Task<string> CompleteAsync(string system, string user, CancellationToken ct)
    {
        var apiKey = config["Anthropic:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new RecipeGenerationException("Anthropic:ApiKey is not configured.", notConfigured: true);
        }

        var client = new AnthropicClient { ApiKey = apiKey };
        var response = await client.Messages.Create(new MessageCreateParams
        {
            Model = config["Anthropic:Model"] ?? DefaultModel,
            MaxTokens = 8000,
            System = system,
            Messages = [new UserMessageParam { Content = user }],
        }, ct);

        return string.Concat(response.Content.Select(b => b.Value).OfType<TextBlock>().Select(t => t.Text));
    }
}
