using ChatbotApi.Knowledge;

namespace ChatbotApi.Tests;

public class KnowledgeBaseTests
{
    private static KnowledgeBase Sample()
    {
        var kb = new KnowledgeBase();
        kb.AddMarkdown("about.md", """
            # About

            We are a small bakery.

            ## Opening hours

            Monday to Saturday, 8 AM to 6 PM. Closed on Sunday.

            ## Parking

            Free parking behind the shop.
            """);
        kb.AddMarkdown("prices.md", """
            # Prices

            ## Cakes

            Birthday cakes start at $30. Custom wedding cakes from $250.
            """);
        return kb;
    }

    [Fact]
    public void Splits_markdown_into_sections_by_heading()
    {
        var kb = Sample();

        Assert.Contains(kb.Chunks, c => c.Heading == "Opening hours" && c.Source == "about.md");
        Assert.Contains(kb.Chunks, c => c.Heading == "Cakes" && c.Text.Contains("$30"));
    }

    [Theory]
    [InlineData("When are you open on Sunday?", "Opening hours")]
    [InlineData("Where can I park my car?", "Parking")]
    [InlineData("How much does a birthday cake cost?", "Cakes")]
    public void Finds_the_section_that_answers_the_question(string question, string expectedHeading)
    {
        var results = Sample().Search(question);

        Assert.NotEmpty(results);
        Assert.Equal(expectedHeading, results[0].Chunk.Heading);
    }

    [Fact]
    public void Returns_nothing_for_an_unrelated_question()
    {
        Assert.Empty(Sample().Search("quantum physics homework"));
    }

    [Fact]
    public void Loads_the_demo_knowledge_folder()
    {
        var kb = KnowledgeBase.LoadFromDirectory(Path.Combine(AppContext.BaseDirectory, "knowledge"));

        Assert.True(kb.Chunks.Count >= 10);
        Assert.Equal("Insurance", kb.Search("Do you accept SmileSure insurance?")[0].Chunk.Heading);
    }
}
