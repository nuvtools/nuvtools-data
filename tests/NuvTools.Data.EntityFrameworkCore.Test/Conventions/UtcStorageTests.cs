using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using NuvTools.Data.EntityFrameworkCore.Extensions;

namespace NuvTools.Data.EntityFrameworkCore.Test.Conventions;

public class Stamp
{
    public int Id { get; set; }
    public DateTimeOffset At { get; set; }
    public DateTimeOffset? Optional { get; set; }
    public DateTime Legacy { get; set; }
}

public class UtcTestContext(DbContextOptions options) : DbContext(options)
{
    public DbSet<Stamp> Stamp => Set<Stamp>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        => configurationBuilder.StoreDateTimesInUtc();
}

[TestFixture]
public class UtcStorageTests
{
    private static readonly DateTimeOffset Brasilia = new(2026, 11, 28, 8, 0, 0, TimeSpan.FromHours(-3));

    [Test]
    public async Task InstantsAreStoredAtUtcAndDateTimesAreReadAsUtc()
    {
        var options = new DbContextOptionsBuilder<UtcTestContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;

        await using (var write = new UtcTestContext(options))
        {
            write.Stamp.Add(new Stamp
            {
                Id = 1,
                At = Brasilia,
                Optional = Brasilia,
                Legacy = DateTime.SpecifyKind(new DateTime(2026, 11, 28, 11, 0, 0), DateTimeKind.Unspecified)
            });
            await write.SaveChangesAsync();
        }

        await using var read = new UtcTestContext(options);
        var stamp = await read.Stamp.SingleAsync();

        Assert.Multiple(() =>
        {
            Assert.That(stamp.At.Offset, Is.EqualTo(TimeSpan.Zero));
            Assert.That(stamp.At, Is.EqualTo(Brasilia));
            Assert.That(stamp.At.Hour, Is.EqualTo(11));
            Assert.That(stamp.Optional!.Value.Offset, Is.EqualTo(TimeSpan.Zero));
            Assert.That(stamp.Legacy.Kind, Is.EqualTo(DateTimeKind.Utc));
            Assert.That(stamp.Legacy.Hour, Is.EqualTo(11));
        });
    }
}
