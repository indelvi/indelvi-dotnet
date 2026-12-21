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
        _ = context.Database.EnsureCreated();

        var original = new Reading
        {
            Id = new ObservationId(42),
            Measure = MeasureId.FromUri(new Uri("https://example.org/measures/distance")),
            Samples = new Count(7u),
            Distance = new Amount(12.3456789012345678m)
        };

        _ = context.Add(original);
        _ = context.SaveChanges();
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
        _ = context.Database.EnsureCreated();
        _ = context.Database.ExecuteSql(
            $"INSERT INTO Readings (Id, Measure, Samples, Distance) VALUES ({id}, {measure}, {samples}, {distance})");

        var error = Assert.Throws<InvalidOperationException>(() => context.Set<Reading>().Single());
        Assert.Contains(type, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ReadsAndQueriesChoicesAndRatingsIncludingFalseAndZero()
    {
        using var context = new ObservationContext();
        context.Database.OpenConnection();
        _ = context.Database.EnsureCreated();

        var original = new Assessment
        {
            Id = 1,
            Flag = Binary.True,
            Answer = YesNo.No,
            Frequency = BehaviorFrequency.Never,
            Clarity = SpeechClarity.Unclear,
            Progress = Completeness.Complete
        };
        _ = context.Add(original);
        _ = context.SaveChanges();
        context.ChangeTracker.Clear();

        var stored = context.Set<Assessment>().Single(row =>
            row.Answer == YesNo.No && row.Frequency == BehaviorFrequency.Never);
        Assert.Equal(original.Flag, stored.Flag);
        Assert.Equal(original.Answer, stored.Answer);
        Assert.Equal(original.Frequency, stored.Frequency);
        Assert.Equal(original.Clarity, stored.Clarity);
        Assert.Equal(original.Progress, stored.Progress);
    }

    [Theory]
    [InlineData(11, 10, 50, nameof(BehaviorFrequency))]
    [InlineData(0, 0, 50, nameof(SpeechClarity))]
    [InlineData(0, 10, 0, nameof(Completeness))]
    public void RejectsInvalidRatingsInTheDatabase(int frequency, int clarity, int progress, string type)
    {
        using var context = new ObservationContext();
        context.Database.OpenConnection();
        _ = context.Database.EnsureCreated();
        _ = context.Database.ExecuteSql($"""
            INSERT INTO Assessments (Id, Flag, Answer, Frequency, Clarity, Progress)
            VALUES (1, 1, 0, {frequency}, {clarity}, {progress})
            """);

        var error = Assert.Throws<InvalidOperationException>(() => context.Set<Assessment>().Single());
        Assert.Contains(type, error.Message, StringComparison.Ordinal);
    }

    private sealed class Assessment
    {
        public int Id { get; init; }
        public Binary Flag { get; init; }
        public YesNo Answer { get; init; }
        public BehaviorFrequency Frequency { get; init; }
        public SpeechClarity Clarity { get; init; }
        public Completeness Progress { get; init; }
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
            _ = optionsBuilder.UseSqlite("Data Source=:memory:");
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            var assessment = modelBuilder.Entity<Assessment>();
            _ = assessment.ToTable("Assessments");
            _ = assessment.Property(a => a.Flag).HasConversion(BinaryToBooleanConverter.Default);
            _ = assessment.Property(a => a.Answer).HasConversion(YesNoToBooleanConverter.Default).HasSentinel(YesNo.No);
            _ = assessment.Property(a => a.Frequency).HasConversion(BehaviorFrequencyToByteConverter.Default);
            _ = assessment.Property(a => a.Clarity).HasConversion(SpeechClarityToByteConverter.Default)
                .HasSentinel(SpeechClarity.Unclear);
            _ = assessment.Property(a => a.Progress).HasConversion(CompletenessToByteConverter.Default)
                .HasSentinel(Completeness.Partial);

            var reading = modelBuilder.Entity<Reading>();
            _ = reading.ToTable("Readings");
            _ = reading.Property(r => r.Id).HasConversion(ObservationIdToInt64Converter.Default).ValueGeneratedNever();
            _ = reading.Property(r => r.Measure).HasConversion(MeasureIdToInt64Converter.Default);
            _ = reading.Property(r => r.Samples).HasConversion(CountToInt64Converter.Default);
            _ = reading.Property(r => r.Distance).HasConversion(AmountToDecimalConverter.Default);
        }
    }
}
