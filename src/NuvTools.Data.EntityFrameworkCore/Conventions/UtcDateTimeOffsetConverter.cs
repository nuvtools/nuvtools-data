using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace NuvTools.Data.EntityFrameworkCore.Conventions;

/// <summary>
/// Stores every <see cref="DateTimeOffset"/> in UTC: whatever offset a value arrives with (a browser in
/// Brasília sends -03:00), the column holds the same instant at +00:00. Values are read back as stored.
/// </summary>
/// <remarks>Applied to a whole model by <see cref="Extensions.ModelConfigurationBuilderExtensions.StoreDateTimesInUtc"/>.</remarks>
public class UtcDateTimeOffsetConverter() : ValueConverter<DateTimeOffset, DateTimeOffset>(
    value => value.ToUniversalTime(),
    value => value);
