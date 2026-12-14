using KnowledgeQuiz.Api.Domain.Entities;
using KnowledgeQuiz.Api.Infrastructure.Data;
using KnowledgeQuiz.Api.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;

namespace KnowledgeQuiz.Api.UnitTests.Infrastructure.Data;

public class UserModelTests
{
    [Fact]
    public void Email_has_a_unique_index_with_the_name_the_repository_matches()
    {
        // The repository turns a unique violation into "already exists" only when the violated
        // constraint has this name. If the two drift apart, a registration race returns 500 again.
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=unused;Database=unused")
            .Options;
        using var context = new AppDbContext(options);

        var index = context.Model.FindEntityType(typeof(User))!
            .GetIndexes()
            .Single(i => i.Properties.Select(p => p.Name).SequenceEqual([nameof(User.Email)]));

        Assert.True(index.IsUnique);
        Assert.Equal(UserConfiguration.EmailIndexName, index.GetDatabaseName());
    }
}
