// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System;
using System.Linq;
using Indelvi.Observations;
using Indelvi.Observations.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

using var db = new Readings();
db.Database.OpenConnection();
db.Database.EnsureCreated();
var id = ObservationId.FromInt64(42);
db.Add(new Reading { Id = id, Duration = new Amount(1.5m), Frequency = BehaviorFrequency.Never });
db.SaveChanges();
db.ChangeTracker.Clear();

var result = db.Set<Reading>().Single(row => row.Id == id);
if (result.Duration.GetAmount() != 1.5m || result.Frequency != BehaviorFrequency.Never)
{
    throw new InvalidOperationException("The EF Core converters changed the stored values.");
}

internal sealed class Reading
{
    public ObservationId Id { get; init; }
    public Amount Duration { get; init; }
    public BehaviorFrequency Frequency { get; init; }
}

internal sealed class Readings : DbContext
{
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
        optionsBuilder.UseSqlite("Data Source=:memory:");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var reading = modelBuilder.Entity<Reading>();
        reading.Property(x => x.Id).HasConversion(ObservationIdToInt64Converter.Default).ValueGeneratedNever();
        reading.Property(x => x.Duration).HasConversion(AmountToDecimalConverter.Default);
        reading.Property(x => x.Frequency).HasConversion(BehaviorFrequencyToByteConverter.Default);
    }
}
