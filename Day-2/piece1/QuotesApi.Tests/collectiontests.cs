using QuotesApi.Collections;
using QuotesApi.Common;



namespace QuotesApi.Tests;

public class CollectionTests
{
    [Fact]
    public void AddItem_UsesProvidedClockTimestamp()
    {
        var fakeClock = new FakeClock
        {
            UtcNow = new DateTimeOffset(
                2026, 12, 8, 10, 0, 0, TimeSpan.Zero)
        };

        var collection = new Collection("Test Collection", 1);

        collection.AddItem(1, fakeClock.UtcNow);

        var item = collection.Items.First();

        Assert.Equal(fakeClock.UtcNow, item.AddedAt);
    }
}