using FluentAssertions;
using QuotesApi.Models;

namespace QuotesApi.Tests.Domain;

public class QuoteTests
{
    [Fact]
    public void Create_WithValidInput_ReturnsTrimmedQuote()
    {
        var result = Quote.Create("  Seneca ", "  Luck is preparation. ");

        result.IsSuccess.Should().BeTrue();
        result.Value!.Author.Should().Be("Seneca");
        result.Value.Text.Should().Be("Luck is preparation.");
        result.Value.IsDeleted.Should().BeFalse();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyAuthor_ReturnsAuthorError(string? author)
    {
        var result = Quote.Create(author, "Some text");

        result.IsSuccess.Should().BeFalse();
        result.Error!.Field.Should().Be("author");
    }

    [Fact]
    public void Create_WithAuthorOver200Chars_ReturnsAuthorError()
    {
        var result = Quote.Create(new string('A', 201), "Some text");

        result.Error!.Field.Should().Be("author");
    }

    [Fact]
    public void Create_WithTextOver1000Chars_ReturnsTextError()
    {
        var result = Quote.Create("Author", new string('T', 1001));

        result.Error!.Field.Should().Be("text");
    }

    [Fact]
    public void Create_AtMaximumLengths_Succeeds()
    {
        var result = Quote.Create(new string('A', 200), new string('T', 1000));

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Delete_SetsIsDeletedFlag()
    {
        var quote = Quote.Create("Author", "Text").Value!;

        quote.Delete();

        quote.IsDeleted.Should().BeTrue();
    }
}
