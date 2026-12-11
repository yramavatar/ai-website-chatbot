using ChatbotApi.Knowledge;

namespace ChatbotApi.Chat;

/// <summary>
/// Runs without an API key: answers with the best matching section of the knowledge base.
/// Handy for local demos, UI work and tests.
/// </summary>
public sealed class MockChatService : IChatService
{
    public const string NoAnswer =
        "I'm not sure about that one. Please call us or leave your email and the team will get back to you.";

    public string Mode => "mock";

    public Task<string> AnswerAsync(
        string question,
        IReadOnlyList<ChatTurn> history,
        IReadOnlyList<ScoredChunk> context,
        CancellationToken cancellationToken)
    {
        if (context.Count == 0) return Task.FromResult(NoAnswer);

        var best = context[0].Chunk;
        return Task.FromResult($"Here's what I found under \"{best.Heading}\":\n\n{best.Text}");
    }
}
