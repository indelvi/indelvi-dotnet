// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Microsoft.EntityFrameworkCore;

namespace Indelvi.Speech.EntityFrameworkCore.Tests;

public sealed class PersistenceTests
{
    [Fact]
    public void ReadsTheStoredValuesAndQueriesByThem()
    {
        using var context = new PronunciationContext();
        context.Database.OpenConnection();
        _ = context.Database.EnsureCreated();

        var kitten = Parse("/\u02C8k\u026At\u0259n/");
        _ = context.Add(new Pronunciation
        {
            Id = 1,
            Initial = SpeechSound.VoicelessVelarPlosive,
            Preferred = kitten,
            Alternatives = [Parse("[\u02C8k\u02B0\u026At\u0259n]")]
        });
        _ = context.SaveChanges();
        context.ChangeTracker.Clear();

        var stored = context.Set<Pronunciation>().Single(row =>
            row.Initial == SpeechSound.VoicelessVelarPlosive && row.Preferred == kitten);
        Assert.Equal([Parse("[\u02C8k\u02B0\u026At\u0259n]")], stored.Alternatives);

        var columns = context.Database.SqlQuery<string>(
            $"SELECT Initial || ' ' || Preferred || ' ' || Alternatives AS Value FROM Pronunciations").Single();
        Assert.Equal("k /\u02C8k\u026At\u0259n/ [\"[\u02C8k\u02B0\u026At\u0259n]\"]", columns);
    }

    [Fact]
    public void SavesAChangeInsideAListThatHasAComparer()
    {
        using var context = new PronunciationContext();
        context.Database.OpenConnection();
        _ = context.Database.EnsureCreated();

        var row = new Pronunciation { Id = 1, Initial = SpeechSound.VoicelessVelarPlosive, Preferred = Parse("/k/") };
        _ = context.Add(row);
        _ = context.SaveChanges();

        row.Alternatives.Add(Parse("[k]"));
        _ = context.SaveChanges();
        context.ChangeTracker.Clear();

        Assert.Equal([Parse("[k]")], context.Set<Pronunciation>().Single().Alternatives);
    }

    [Fact]
    public void StrictListConversionRejectsAnEditThatLosesAWordBreak()
    {
        using var context = new StrictContext();
        context.Database.OpenConnection();
        _ = context.Database.EnsureCreated();

        var row = new Pronunciation { Id = 1, Initial = SpeechSound.VoicelessVelarPlosive };
        _ = context.Add(row);
        _ = context.SaveChanges();
        row.Alternatives.Add(new SpeechTranscription(SpeechSymbol.WordBreak, TranscriptionNotation.Undefined));

        var error = Assert.Throws<DbUpdateException>(() => context.SaveChanges());
        _ = Assert.IsType<InvalidOperationException>(error.InnerException);
        context.ChangeTracker.Clear();
        Assert.Empty(context.Set<Pronunciation>().Single().Alternatives);
    }

    [Fact]
    public void RejectsAnEmptySoundBeforeItIsSaved()
    {
        using var context = new PronunciationContext();
        context.Database.OpenConnection();
        _ = context.Database.EnsureCreated();
        _ = context.Add(new Pronunciation { Id = 1, Preferred = Parse("/k/") });

        var error = Assert.Throws<DbUpdateException>(() => context.SaveChanges());
        _ = Assert.IsType<InvalidOperationException>(error.InnerException);

        context.ChangeTracker.Clear();
        Assert.Empty(context.Set<Pronunciation>());
    }

    [Fact]
    public void AnEmptySoundInARowIsRepairedWithSql()
    {
        using var context = new PronunciationContext();
        context.Database.OpenConnection();
        _ = context.Database.EnsureCreated();
        _ = context.Database.ExecuteSql(
            $"""
            INSERT INTO Pronunciations (Id, Initial, Preferred, Alternatives)
            VALUES (1, '', '/k/', '[]'), (2, ' ', '/k/', '[]')
            """);

        // EF Core converts the value in the query with the same converter.
        _ = Assert.Throws<InvalidOperationException>(() =>
            context.Set<Pronunciation>().Count(row => row.Initial == SpeechSound.Empty));

        var replacement = "k";
        Assert.Equal(
            1,
            context.Database.ExecuteSql($"UPDATE Pronunciations SET Initial = {replacement} WHERE Initial = ''"));

        // A space is a valid sound, so the statement leaves it as it is.
        Assert.Equal(
            [SpeechSound.VoicelessVelarPlosive, SpeechSound.ParseInvariant(" ")],
            context.Set<Pronunciation>().OrderBy(row => row.Id).Select(row => row.Initial));
    }

    [Theory]
    [InlineData("g", "/k/", "[]", nameof(SpeechSound))]
    [InlineData("k", "/g/", "[]", nameof(SpeechTranscription))]
    [InlineData("k", "/k/", "[\"/g/\"]", "JSON array")]
    public void RejectsInvalidRows(string initial, string preferred, string alternatives, string message)
    {
        using var context = new PronunciationContext();
        context.Database.OpenConnection();
        _ = context.Database.EnsureCreated();
        _ = context.Database.ExecuteSql($"""
            INSERT INTO Pronunciations (Id, Initial, Preferred, Alternatives)
            VALUES (1, {initial}, {preferred}, {alternatives})
            """);

        var error = Assert.Throws<InvalidOperationException>(() => context.Set<Pronunciation>().Single());
        Assert.Contains(message, error.Message, StringComparison.Ordinal);
    }

    private static SpeechTranscription Parse(string text)
    {
        return SpeechTranscription.Parse(text, CultureInfo.InvariantCulture);
    }

    private sealed class Pronunciation
    {
        public int Id { get; init; }
        public SpeechSound Initial { get; init; }
        public SpeechTranscription Preferred { get; init; }
        public IList<SpeechTranscription> Alternatives { get; init; } = [];
    }

    private class PronunciationContext : DbContext
    {
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            _ = optionsBuilder.UseSqlite("Data Source=:memory:");
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            var pronunciation = modelBuilder.Entity<Pronunciation>();
            _ = pronunciation.ToTable("Pronunciations");
            _ = pronunciation.Property(p => p.Initial).HasConversion(SpeechSoundToStringConverter.Default);
            _ = pronunciation.Property(p => p.Preferred).HasConversion(SpeechTranscriptionToStringConverter.Default);
            _ = pronunciation.Property(p => p.Alternatives).HasSpeechTranscriptionListConversion();
        }
    }

    private sealed class StrictContext : PronunciationContext
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            _ = modelBuilder.Entity<Pronunciation>().Property(p => p.Alternatives)
                .HasSpeechTranscriptionListConversion(SpeechTranscriptionListToJsonStringConverter.Strict);
        }
    }
}
