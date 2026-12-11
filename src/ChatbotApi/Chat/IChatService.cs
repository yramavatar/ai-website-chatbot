using ChatbotApi.Knowledge;

namespace ChatbotApi.Chat;

/// <summary>Writes the answer to a visitor's question from the matching knowledge sections.</summary>
public interface IChatService
{
    string Mode { get; }

    Task<string> AnswerAsync(
        string question,
        IReadOnlyList<ChatTurn> history,
        IReadOnlyList<ScoredChunk> context,
        CancellationToken cancellationToken);
}
