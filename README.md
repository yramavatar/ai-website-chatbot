# AI Website Chatbot (.NET 8 + Claude)

A chatbot that answers your website visitors' questions from **your own business documents**: opening hours, prices, policies, FAQs. It runs on an ASP.NET Core Web API and is added to any website with **one line of JavaScript**.

The demo is set up for a fictional dental clinic, *Lakeside Dental Care*. Swap the markdown files in `knowledge/` and it works for a restaurant, a gym, a SaaS product or an online store.

## What it does

- **Answers only from your content.** Each question is matched against your markdown files, and only the best matching sections are sent to Claude. The assistant is told to say "I don't know" rather than invent prices or policies.
- **Shows its sources.** Every answer returns the sections it was based on, so the business can check it.
- **Embeds anywhere.** A small, dependency-free chat widget (`widget.js`) works on WordPress, Shopify, Wix or plain HTML.
- **Remembers the conversation.** Follow-up questions like "and on Sunday?" keep their context.
- **Safe to put online.** Per-visitor rate limiting, input length checks, CORS allow-list, answers rendered as text (no script injection), and the API key stays on the server.
- **Runs without an API key.** Mock mode returns the best matching section, so you can try the UI and run the tests for free.

## How it works

```
Visitor ──► widget.js ──► POST /api/chat ──► KnowledgeBase (BM25 search over knowledge/*.md)
                                     │                    │ top sections
                                     ▼                    ▼
                               ClaudeChatService ◄── system prompt + sections + question
                                     │
                                     ▼
                          { answer, sources[] } ──► widget shows answer + "Source: ..."
```

Retrieval uses BM25 keyword scoring, so there is no vector database to host or pay for. For a few dozen pages of business content that is fast and accurate; the `KnowledgeBase` class can be swapped for embeddings when a client has thousands of documents.

## Tech stack

- C# / .NET 8, ASP.NET Core minimal API
- Claude API through the official [Anthropic .NET SDK](https://www.nuget.org/packages/Anthropic) (model `claude-opus-5-5`, low effort for quick answers, with server-side refusal fallback)
- Vanilla JavaScript widget (no framework, about 6 KB)
- xUnit + `WebApplicationFactory` integration tests
- Docker and GitHub Actions CI

## Run it locally

You need the [.NET 8 SDK](https://dotnet.microsoft.com/download).

```bash
git clone <this repo>
cd ai-website-chatbot

# Optional: without a key the bot runs in mock mode
export ANTHROPIC_API_KEY=your-key-here        # Windows PowerShell: $env:ANTHROPIC_API_KEY="your-key-here"

dotnet run --project src/ChatbotApi --urls http://localhost:5080
```

Open http://localhost:5080, click the chat button at the bottom right and ask:

- "Are you open on Saturday?"
- "How much is teeth whitening?"
- "Do you take SmileSure insurance?"
- "I have bad toothache, can I come today?"

Run the tests:

```bash
dotnet test
```

Run with Docker:

```bash
docker build -t ai-website-chatbot .
docker run -p 8080:8080 -e ANTHROPIC_API_KEY=your-key-here ai-website-chatbot
```

## API

`POST /api/chat`

```json
{
  "message": "Do you take SmileSure insurance?",
  "history": [
    { "role": "user", "content": "Are you open on Saturday?" },
    { "role": "assistant", "content": "Yes, from 9 AM to 2 PM." }
  ]
}
```

Response (mock mode shown; with an API key the answer is written by Claude):

```json
{
  "answer": "Here's what I found under \"Insurance\":\n\nWe work with BlueShield Dental, CareFirst and SmileSure. Bring your insurance card to the first visit and we will check your cover for you.",
  "sources": [ { "file": "appointments-and-insurance.md", "section": "Insurance" } ],
  "mode": "mock"
}
```

`GET /health` returns `{"status":"ok","mode":"claude","sections":18}`.

## Add it to any website

```html
<script src="https://your-api-host/widget.js"
        data-title="Ask us anything"
        data-color="#0f766e"
        data-greeting="Hi! How can I help?"></script>
```

## Use it for a new business

1. Replace the files in `src/ChatbotApi/knowledge/` with the business's content as markdown. Each `#`, `##` or `###` heading becomes a searchable section.
2. Set `Chatbot:BusinessName` in `appsettings.json`.
3. Set `Chatbot:AllowedOrigins` to the business's website address so only that site can use the API.
4. Deploy (Azure App Service, AWS App Runner or ECS, or any Docker host) with `ANTHROPIC_API_KEY` set as a secret.

## Configuration

| Setting | Default | What it does |
|---|---|---|
| `Chatbot:BusinessName` | Lakeside Dental Care | Name the assistant uses |
| `Chatbot:KnowledgePath` | `knowledge` | Folder with the markdown files |
| `Chatbot:Model` | `claude-opus-5-5` | Claude model |
| `Chatbot:TopSections` | 4 | Sections sent with each question |
| `Chatbot:MaxHistoryTurns` | 8 | Earlier messages kept for follow-ups |
| `Chatbot:AllowedOrigins` | any | Websites allowed to call the API |
| `ANTHROPIC_API_KEY` (env) | not set | Turns on Claude; mock mode without it |

## Project structure

```
src/ChatbotApi/
  Program.cs                 API endpoints, DI, CORS, rate limiting
  Knowledge/KnowledgeBase.cs Markdown loading, section splitting, BM25 search
  Chat/ClaudeChatService.cs  Grounded answers with Claude
  Chat/MockChatService.cs    Free offline mode
  knowledge/*.md             The business's content
  wwwroot/widget.js          Embeddable chat widget
  wwwroot/index.html         Demo website
tests/ChatbotApi.Tests/      Retrieval unit tests and API integration tests
```
