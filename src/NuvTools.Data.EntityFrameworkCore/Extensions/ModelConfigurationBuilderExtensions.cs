using Microsoft.EntityFrameworkCore;
using NuvTools.Data.EntityFrameworkCore.Conventions;

namespace NuvTools.Data.EntityFrameworkCore.Extensions;

/// <summary>Model-wide conventions, called from <c>DbContext.ConfigureConventions</c>.</summary>
public static class ModelConfigurationBuilderExtensions
{
    /// <summary>
    /// Keeps every date and time in the database in UTC: each <see cref="DateTimeOffset"/> is written at
    /// +00:00 (<see cref="UtcDateTimeOffsetConverter"/>) and each <see cref="DateTime"/> is written and read as
    /// UTC (<see cref="UtcDateTimeConverter"/>). Nullable properties are covered too. Calendar dates
    /// (<see cref="DateOnly"/>) have no time zone and are left alone.
    /// </summary>
    /// <example>
    /// <code>
    /// protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    /// {
    ///     base.ConfigureConventions(configurationBuilder);
    ///     configurationBuilder.StoreDateTimesInUtc();
    /// }
    /// </code>
    /// </example>
    /// <param name="configurationBuilder">The builder passed to <c>ConfigureConventions</c>.</param>
    /// <returns>The same builder, for chaining.</returns>
    public static ModelConfigurationBuilder StoreDateTimesInUtc(this ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);

        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<UtcDateTimeOffsetConverter>();
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();

        return configurationBuilder;
    }
}
