using Anthropic;
using Anthropic.Models.Messages;

namespace RecipeIngredients.Services;

public sealed class ClaudeCompletionClient(IConfiguration config, ILogger<ClaudeCompletionClient> logger) : IRecipeCompletionClient
{
    private const string DefaultModel = "claude-opus-5-5";

    public async Task<string> CompleteAsync(string system, string user, CancellationToken ct)
    {
        var apiKey = config["Anthropic:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new RecipeGenerationException("Anthropic:ApiKey is not configured.", notConfigured: true);
        }

        var model = config["Anthropic:Model"] ?? DefaultModel;
        logger.LogInformation(
            "Calling Anthropic: model={Model}, keyLength={KeyLength}, systemChars={SystemChars}, userChars={UserChars}",
            model, apiKey.Length, system.Length, user.Length);
        logger.LogDebug("Anthropic user prompt:\n{Prompt}", user);

        var client = new AnthropicClient { ApiKey = apiKey };
        var sw = System.Diagnostics.Stopwatch.StartNew();
        Message response;
        try
        {
            response = await client.Messages.Create(new MessageCreateParams
            {
                Model = model,
                MaxTokens = 8000,
                System = system,
                Messages = [new UserMessageParam { Content = user }],
            }, ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Anthropic call failed after {ElapsedMs}ms (model={Model}): {Message}",
                sw.ElapsedMilliseconds, model, ex.Message);
            throw;
        }

        logger.LogInformation(
            "Anthropic responded in {ElapsedMs}ms: stopReason={StopReason}, inputTokens={In}, outputTokens={Out}",
            sw.ElapsedMilliseconds, response.StopReason, response.Usage.InputTokens, response.Usage.OutputTokens);

        var text = string.Concat(response.Content.Select(b => b.Value).OfType<TextBlock>().Select(t => t.Text));
        logger.LogDebug("Anthropic reply:\n{Reply}", text);
        return text;
    }
}
