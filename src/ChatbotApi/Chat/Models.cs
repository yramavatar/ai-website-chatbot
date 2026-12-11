namespace ChatbotApi.Chat;

public sealed record ChatTurn(string Role, string Content);

public sealed record ChatRequest(string Message, List<ChatTurn>? History);

public sealed record ChatSource(string File, string Section);

public sealed record ChatReply(string Answer, IReadOnlyList<ChatSource> Sources, string Mode);
