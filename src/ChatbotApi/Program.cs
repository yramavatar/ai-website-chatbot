using System.Threading.RateLimiting;
using Anthropic;
using ChatbotApi.Chat;
using ChatbotApi.Knowledge;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<ChatbotOptions>(builder.Configuration.GetSection("Chatbot"));

builder.Services.AddSingleton(sp =>
{
    var options = sp.GetRequiredService<IOptions<ChatbotOptions>>().Value;
    var path = Path.IsPathRooted(options.KnowledgePath)
        ? options.KnowledgePath
        : Path.Combine(builder.Environment.ContentRootPath, options.KnowledgePath);
    return KnowledgeBase.LoadFromDirectory(path);
});

// Use Claude when an API key is set, otherwise fall back to mock mode so the demo always runs.
var apiKey = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
if (!string.IsNullOrWhiteSpace(apiKey))
{
    builder.Services.AddSingleton(new AnthropicClient { ApiKey = apiKey });
    builder.Services.AddSingleton<IChatService, ClaudeChatService>();
}
else
{
    builder.Services.AddSingleton<IChatService, MockChatService>();
}

var allowedOrigins = builder.Configuration.GetSection("Chatbot:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
{
    if (allowedOrigins.Length == 0) p.AllowAnyOrigin(); else p.WithOrigins(allowedOrigins);
    p.AllowAnyHeader().WithMethods("POST", "GET");
}));

// Simple protection against a visitor (or bot) running up the API bill.
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("chat", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseCors();
app.UseRateLimiter();

app.MapGet("/health", (IChatService chat, KnowledgeBase kb) =>
    Results.Ok(new { status = "ok", mode = chat.Mode, sections = kb.Chunks.Count }));

app.MapPost("/api/chat", async (ChatRequest request, KnowledgeBase kb, IChatService chat,
    IOptions<ChatbotOptions> options, ILogger<Program> logger, CancellationToken ct) =>
{
    var message = request.Message?.Trim() ?? "";
    if (message.Length == 0) return Results.BadRequest(new { error = "Message is empty." });
    if (message.Length > 1000) return Results.BadRequest(new { error = "Message is too long (1000 characters max)." });

    var context = kb.Search(message, options.Value.TopSections);
    try
    {
        var answer = await chat.AnswerAsync(message, request.History ?? new List<ChatTurn>(), context, ct);
        var sources = context.Select(c => new ChatSource(c.Chunk.Source, c.Chunk.Heading)).ToList();
        return Results.Ok(new ChatReply(answer, sources, chat.Mode));
    }
    catch (Exception ex) when (ex is not OperationCanceledException)
    {
        logger.LogError(ex, "Chat request failed");
        return Results.Problem("The assistant is unavailable right now. Please try again shortly.", statusCode: 503);
    }
}).RequireRateLimiting("chat");

app.Run();

public partial class Program { }
