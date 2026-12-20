// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Microsoft.EntityFrameworkCore;

namespace Indelvi.Observations.EntityFrameworkCore.Tests;

public sealed class PersistenceTests
{
    [Fact]
    public void ReadsTheStoredValuesAndQueriesByIdentifier()
    {
        using var context = new ObservationContext();
        context.Database.OpenConnection();
        context.Database.EnsureCreated();

        var original = new Reading
        {
            Id = new ObservationId(42),
            Measure = MeasureId.FromUri(new Uri("https://example.org/measures/distance")),
            Samples = new Count(7u),
            Distance = new Amount(12.3456789012345678m)
        };

        context.Add(original);
        context.SaveChanges();
        context.ChangeTracker.Clear();

        var stored = context.Set<Reading>().Single(row => row.Id == original.Id);
        Assert.Equal(original.Id, stored.Id);
        Assert.Equal(original.Measure, stored.Measure);
        Assert.Equal(original.Samples, stored.Samples);
        Assert.Equal(original.Distance, stored.Distance);
    }

    [Theory]
    [InlineData(0L, 100000000001L, 7L, "2.5", nameof(ObservationId))]
    [InlineData(42L, 0L, 7L, "2.5", nameof(MeasureId))]
    [InlineData(42L, 100000000001L, -1L, "2.5", nameof(Count))]
    [InlineData(42L, 100000000001L, 7L, "-2.5", nameof(Amount))]
    public void DefaultConvertersRejectInvalidRows(long id, long measure, long samples, string distance, string type)
    {
        using var context = new ObservationContext();
        context.Database.OpenConnection();
        context.Database.EnsureCreated();
        context.Database.ExecuteSql(
            $"INSERT INTO Readings (Id, Measure, Samples, Distance) VALUES ({id}, {measure}, {samples}, {distance})");

        var error = Assert.Throws<InvalidOperationException>(() => context.Set<Reading>().Single());
        Assert.Contains(type, error.Message, StringComparison.Ordinal);
    }

    private sealed class Reading
    {
        public ObservationId Id { get; init; }
        public MeasureId Measure { get; init; }
        public Count Samples { get; init; }
        public Amount Distance { get; init; }
    }

    private sealed class ObservationContext : DbContext
    {
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlite("Data Source=:memory:");
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            var reading = modelBuilder.Entity<Reading>();
            reading.ToTable("Readings");
            reading.Property(r => r.Id).HasConversion(ObservationIdToInt64Converter.Default).ValueGeneratedNever();
            reading.Property(r => r.Measure).HasConversion(MeasureIdToInt64Converter.Default);
            reading.Property(r => r.Samples).HasConversion(CountToInt64Converter.Default);
            reading.Property(r => r.Distance).HasConversion(AmountToDecimalConverter.Default);
        }
    }
}
