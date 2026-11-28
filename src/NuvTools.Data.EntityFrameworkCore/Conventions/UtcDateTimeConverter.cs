using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace NuvTools.Data.EntityFrameworkCore.Conventions;

/// <summary>
/// Treats every <see cref="DateTime"/> column as UTC: a <see cref="DateTimeKind.Local"/> value is converted
/// before it is written, an unspecified one is taken as UTC, and what is read back is marked
/// <see cref="DateTimeKind.Utc"/>.
/// </summary>
/// <remarks>
/// Meant for <see cref="DateTime"/> columns an application does not own (a library's entities). Its own
/// instants are better modelled as <see cref="DateTimeOffset"/>, and calendar dates as <see cref="DateOnly"/>.
/// </remarks>
public class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : DateTime.SpecifyKind(value, DateTimeKind.Utc),
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
