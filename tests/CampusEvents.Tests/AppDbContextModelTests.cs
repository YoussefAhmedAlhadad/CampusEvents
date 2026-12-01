using CampusEvents.Web.Data;
using CampusEvents.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Tests;

public class AppDbContextModelTests
{
    private static AppDbContext CreateDummyContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=CampusEventsModelTestDb;Trusted_Connection=True;")
            .Options;

        return new AppDbContext(options);
    }

    [Fact]
    public void Model_ContainsAllFiveCoreEntities()
    {
        using var context = CreateDummyContext();

        Assert.NotNull(context.Model.FindEntityType(typeof(Role)));
        Assert.NotNull(context.Model.FindEntityType(typeof(User)));
        Assert.NotNull(context.Model.FindEntityType(typeof(Category)));
        Assert.NotNull(context.Model.FindEntityType(typeof(Event)));
        Assert.NotNull(context.Model.FindEntityType(typeof(EventRegistration)));
    }

    [Fact]
    public void EventRegistration_HasUniqueIndexOnEventIdAndStudentId()
    {
        using var context = CreateDummyContext();
        var entityType = context.Model.FindEntityType(typeof(EventRegistration));

        Assert.NotNull(entityType);

        var uniqueIndex = entityType!.GetIndexes()
            .FirstOrDefault(i =>
                i.IsUnique &&
                i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(EventRegistration.EventId), nameof(EventRegistration.StudentId) }));

        Assert.NotNull(uniqueIndex);
    }
}
