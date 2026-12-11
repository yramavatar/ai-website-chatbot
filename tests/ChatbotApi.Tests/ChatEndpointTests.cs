using System.Net;
using System.Net.Http.Json;
using ChatbotApi.Chat;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace ChatbotApi.Tests;

public class ChatEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public ChatEndpointTests(WebApplicationFactory<Program> factory)
    {
        // Always use mock mode in tests, even if ANTHROPIC_API_KEY is set on this machine.
        _client = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.AddSingleton<IChatService, MockChatService>();
        })).CreateClient();
    }

    [Fact]
    public async Task Health_reports_mode_and_sections()
    {
        var health = await _client.GetFromJsonAsync<Dictionary<string, object>>("/health");

        Assert.Equal("ok", health!["status"].ToString());
        Assert.Equal("mock", health["mode"].ToString());
    }

    [Fact]
    public async Task Chat_answers_from_the_knowledge_base_with_sources()
    {
        var response = await _client.PostAsJsonAsync("/api/chat", new ChatRequest("Are you open on Saturday?", null));
        response.EnsureSuccessStatusCode();
        var reply = await response.Content.ReadFromJsonAsync<ChatReply>();

        Assert.Contains("Saturday", reply!.Answer);
        Assert.Equal("Opening hours", reply.Sources[0].Section);
    }

    [Fact]
    public async Task Empty_message_is_rejected()
    {
        var response = await _client.PostAsJsonAsync("/api/chat", new ChatRequest("   ", null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Widget_script_is_served()
    {
        var js = await _client.GetStringAsync("/widget.js");

        Assert.Contains("/api/chat", js);
    }
}
