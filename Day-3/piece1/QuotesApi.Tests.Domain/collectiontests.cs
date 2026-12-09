using FluentAssertions;
using QuotesApi.Collections;

namespace QuotesApi.Tests.Domain;

public class CollectionTests
{
    [Fact]
    public void EmptyName_ShouldThrowArgumentException()
    {
        var act = () => new Collection("", 1);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
public void NameLongerThan80Characters_ShouldThrowArgumentException()
{
    var longName = new string('A', 81);

    var act = () => new Collection(longName, 1);

    act.Should().Throw<ArgumentException>();
}

[Fact]
public void Adding51stItem_ShouldThrowInvalidOperationException()
{
    var collection = new Collection("Test Collection", 1);

    for (int i = 1; i <= 50; i++)
    {
        collection.AddItem(i, DateTimeOffset.UtcNow);
    }

    var act = () => collection.AddItem(51, DateTimeOffset.UtcNow);

    act.Should().Throw<InvalidOperationException>();
}

[Fact]
public void AddingDuplicateQuoteId_ShouldThrowInvalidOperationException()
{
    var collection = new Collection("Test Collection", 1);

    collection.AddItem(1, DateTimeOffset.UtcNow);

    var act = () => collection.AddItem(1, DateTimeOffset.UtcNow);

    act.Should().Throw<InvalidOperationException>();
}

[Fact]
public void RemovingNonExistentItem_ShouldThrowInvalidOperationException()
{
    var collection = new Collection("Test Collection", 1);

    var act = () => collection.RemoveItem(99);

    act.Should().Throw<InvalidOperationException>();
}

[Fact]
public void AddAndRemoveItem_ShouldLeaveCollectionEmpty()
{
    var collection = new Collection("Test Collection", 1);

    collection.AddItem(1, DateTimeOffset.UtcNow);

    collection.RemoveItem(1);

    collection.Items.Should().BeEmpty();
}
}