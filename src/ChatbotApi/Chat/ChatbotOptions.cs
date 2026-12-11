namespace ChatbotApi.Chat;

public sealed class ChatbotOptions
{
    /// <summary>Shown to the model as the business it works for.</summary>
    public string BusinessName { get; set; } = "Lakeside Dental Care";

    /// <summary>Folder with the business's markdown documents.</summary>
    public string KnowledgePath { get; set; } = "knowledge";

    /// <summary>Claude model id.</summary>
    public string Model { get; set; } = "claude-opus-5-5";

    /// <summary>How many knowledge sections go to the model with each question.</summary>
    public int TopSections { get; set; } = 4;

    /// <summary>How many earlier messages of the conversation are kept.</summary>
    public int MaxHistoryTurns { get; set; } = 8;

    /// <summary>Websites allowed to embed the widget (CORS). Empty allows any origin.</summary>
    public string[] AllowedOrigins { get; set; } = Array.Empty<string>();
}
