using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using NuvTools.Data.EntityFrameworkCore.Context;
using NuvTools.Data.EntityFrameworkCore.Sqlite.Extensions;

namespace NuvTools.Data.EntityFrameworkCore.Sqlite.Test;

public class Note
{
    public Guid Id { get; set; }
    public required string Title { get; set; }
}

public class NoteContext(DbContextOptions<NoteContext> options) : DbContextBase(options)
{
    public DbSet<Note> Note { get; set; } = null!;
}

[TestFixture]
public class ServiceCollectionExtensionsTests
{
    [Test]
    public void AddDatabaseRegistersTheSqliteProvider()
    {
        using var provider = new ServiceCollection()
            .AddDatabase<NoteContext>("DataSource=:memory:")
            .BuildServiceProvider();

        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<NoteContext>();

        Assert.That(context.Database.IsSqlite(), Is.True);
    }

    [Test]
    public void AddDatabaseByConnectionNameReadsTheSettingsFile()
    {
        using var provider = new ServiceCollection()
            .AddDatabaseByConnectionName<NoteContext>("Default")
            .BuildServiceProvider();

        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<NoteContext>();

        Assert.That(context.Database.GetConnectionString(), Is.EqualTo("DataSource=:memory:"));
    }

    [Test]
    public void AddDatabaseByConnectionNameReadsTheGivenConfiguration()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Local"] = "DataSource=local.db" })
            .Build();

        using var provider = new ServiceCollection()
            .AddDatabaseByConnectionName<NoteContext>(configuration, "Local")
            .BuildServiceProvider();

        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<NoteContext>();

        Assert.That(context.Database.GetConnectionString(), Is.EqualTo("DataSource=local.db"));
    }

    [Test]
    public void TheOptionsActionIsApplied()
    {
        using var provider = new ServiceCollection()
            .AddDatabase<NoteContext>("DataSource=:memory:", sqlite => sqlite.CommandTimeout(77))
            .BuildServiceProvider();

        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<NoteContext>();

        Assert.That(context.Database.GetCommandTimeout(), Is.EqualTo(77));
    }

    /// <summary>
    /// The CRUD helpers of <see cref="DbContextBase"/> and the transaction lock, which no SQLite
    /// implementation backs, against a real SQLite engine. The connection is kept open by hand
    /// because an in-memory database lives only as long as its connection.
    /// </summary>
    [Test]
    public async Task DbContextBaseCommandsWorkOnSqlite()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        await using var provider = new ServiceCollection()
            .AddDbContext<NoteContext>(options => options.UseSqlite(connection))
            .BuildServiceProvider();

        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<NoteContext>();
        await context.Database.EnsureCreatedAsync();

        var note = new Note { Id = Guid.NewGuid(), Title = "First" };

        var added = await context.AddAndSaveAsync<Note, Guid>(note);
        Assert.That(added.Succeeded, Is.True);
        Assert.That(added.Data, Is.EqualTo(note.Id));

        await context.BeginTransactionAsync();
        await context.AcquireTransactionLockAsync("note");
        note.Title = "Second";
        var updated = await context.UpdateAndSaveAsync(note, [note.Id]);
        await context.CommitTransactionAsync();

        Assert.That(updated.Succeeded, Is.True);
        Assert.That(await context.Note.Select(e => e.Title).SingleAsync(), Is.EqualTo("Second"));

        var removed = await context.RemoveAndSaveAsync<Note>([note.Id]);
        Assert.That(removed.Succeeded, Is.True);
        Assert.That(await context.Note.AnyAsync(), Is.False);
    }
}
