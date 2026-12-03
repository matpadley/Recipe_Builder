using Anthropic;
using Anthropic.Models.Messages;

namespace RecipeIngredients.Services;

public sealed class ClaudeCompletionClient(IConfiguration config, ILogger<ClaudeCompletionClient> logger)
    : IRecipeCompletionClient, IRecipeChatClient
{
    private const string DefaultModel = "claude-opus-5-5";

    public Task<string> CompleteAsync(string system, string user, CancellationToken ct) =>
        CompleteAsync(system, [new ChatTurn("user", user)], ct);

    public async Task<string> CompleteAsync(string system, IReadOnlyList<ChatTurn> messages, CancellationToken ct)
    {
        var apiKey = config["Anthropic:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new RecipeGenerationException("Anthropic:ApiKey is not configured.", notConfigured: true);
        }

        var model = config["Anthropic:Model"] ?? DefaultModel;
        var userChars = messages.Sum(m => m.Content.Length);
        logger.LogInformation(
            "Calling Anthropic: model={Model}, keyLength={KeyLength}, systemChars={SystemChars}, messages={Messages}, messageChars={MessageChars}",
            model, apiKey.Length, system.Length, messages.Count, userChars);
        logger.LogDebug("Anthropic last message:\n{Prompt}", messages[^1].Content);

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
                Messages = [.. messages.Select(ToParam)],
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

    private static MessageParam ToParam(ChatTurn turn) => turn.Role == "assistant"
        ? new AssistantMessageParam { Content = turn.Content }
        : new UserMessageParam { Content = turn.Content };
}
