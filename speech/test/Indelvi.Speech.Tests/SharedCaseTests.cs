// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Indelvi.Speech;

/// <summary>
/// Checks the list of speech sounds and the cases in <c>SharedCases</c>, which libraries in other languages copy.
/// </summary>
/// <remarks>
/// A library in another language gets its symbols, sounds and phonemes from the list, so the list must have exactly
/// those that .NET has.
/// </remarks>
public sealed class SharedCaseTests
{
    // A misspelled property in a file is an error, and so is a missing one.
    private static readonly JsonSerializerOptions s_options = new(JsonSerializerOptions.Strict)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private static readonly SoundFile s_list = ReadFile<SoundFile>("speech-sounds.json");

    private static readonly Dictionary<string, ReadingCase> s_readings =
        ReadFile<ReadingFile>("speech-sound-readings.json").Cases.ToDictionary(static c => c.Name);

    public static TheoryData<string> ReadingNames => [.. s_readings.Keys];

    [Fact]
    public void TheListedSymbols_AreTheStrictIpaSymbols()
    {
        var names = GetPublicValues<SpeechSymbol>(typeof(SpeechSymbol)).ToLookup(static s => s.Value, static s => s.Name);

        CheckList(s_list.Symbols, SpeechSymbol.StrictIpa.Select(codePoint =>
        {
            var symbol = new SpeechSymbol((char)codePoint);
            return new SymbolEntry(symbol.ToString(), names[symbol].Single(), GetKind(symbol));
        }));
    }

    [Fact]
    public void TheListedSounds_AreTheNamedSoundsAndTheDiphthongs()
    {
        var named = GetPublicValues<SpeechSound>(typeof(SpeechSound)).Where(static s => !s.Value.IsEmpty).ToList();
        var unnamed = SpeechSound.Consonants.Union(SpeechSound.Vowels).Except(named.Select(static s => s.Value));

        CheckList(
            s_list.Sounds,
            [
                .. named.Select(static s => new SoundEntry(s.Value.ToString(), GetSoundType(s.Value)!, s.Name)),
                .. unnamed.Select(static s => new SoundEntry(s.ToString(), GetSoundType(s)!)),
            ]);
    }

    [Fact]
    public void TheListedPhonemes_AreTheEnglishPhonemes()
    {
        // One phoneme has a second name, with a combining mark. The list has the ASCII name.
        var names = GetPublicValues<Phoneme>(typeof(Phonemes.English))
            .Where(static p => Ascii.IsValid(p.Name))
            .ToLookup(static p => p.Value, static p => p.Name);

        CheckList(s_list.Phonemes, Phonemes.English.All.Select(phoneme => new PhonemeEntry(
            names[phoneme].Single(),
            phoneme.Language.ToString(),
            phoneme.Abstraction.ToString(),
            GetSoundType(phoneme.Abstraction)!,
            [.. phoneme.Allophones.Select(static a => a.ToString()).Order(StringComparer.Ordinal)])));
    }

    [Theory]
    [MemberData(nameof(ReadingNames))]
    public void Text_IsReadAsItsCaseSays(string name)
    {
        var c = s_readings[name];
        var json = JsonSerializer.Serialize(c.Text);

        Assert.NotEqual(c.Rejected, c.Sound is not null);
        Assert.Equal(!c.Rejected, SpeechSound.TryParse(c.Text, CultureInfo.InvariantCulture, out var sound));

        if (c.Rejected)
        {
            _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<SpeechSound>(json));
            return;
        }

        Assert.Equal(c.Sound, sound.ToString());
        Assert.Equal(c.Type, GetSoundType(sound));
        Assert.Equal(sound, JsonSerializer.Deserialize<SpeechSound>(json));
    }

    // Many symbols look like another character, so an editor cannot show which one a file has.
    [Theory]
    [InlineData("speech-sounds.json")]
    [InlineData("speech-sound-readings.json")]
    public void AFile_EscapesEveryCharacterOutsideAscii(string name)
    {
        Assert.True(Ascii.IsValid(ReadText(name)));
    }

    private static string ReadText(string name)
    {
        return File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "SharedCases", name));
    }

    private static T ReadFile<T>(string name)
    {
        return JsonSerializer.Deserialize<T>(ReadText(name), s_options)!;
    }

    // Compares the entries as JSON, so that a failure shows the lines to add to the file and to remove from it.
    private static void CheckList<T>(IEnumerable<T> listed, IEnumerable<T> expected)
    {
        var listedLines = listed.Select(static e => JsonSerializer.Serialize(e, s_options)).ToList();
        var expectedLines = expected.Select(static e => JsonSerializer.Serialize(e, s_options)).ToList();
        var missing = expectedLines.Except(listedLines).ToList();
        var extra = listedLines.Except(expectedLines).ToList();

        Assert.True(
            missing.Count == 0 && extra.Count == 0,
            $"Add to the list:\n{string.Join('\n', missing)}\nRemove from the list:\n{string.Join('\n', extra)}");
        Assert.Distinct(listedLines);
    }

    private static IEnumerable<(string Name, T Value)> GetPublicValues<T>(Type type)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly;

        return
        [
            .. type.GetFields(flags)
                .Where(static f => f.FieldType == typeof(T))
                .Select(static f => (f.Name, (T)f.GetValue(null)!)),
            .. type.GetProperties(flags)
                .Where(static p => p.PropertyType == typeof(T))
                .Select(static p => (p.Name, (T)p.GetValue(null)!)),
        ];
    }

    private static string? GetKind(SpeechSymbol symbol)
    {
        return SpeechSymbol.IsConsonant(symbol) ? "Consonant"
            : SpeechSymbol.IsVowel(symbol) ? "Vowel"
            : SpeechSymbol.IsDiacritic(symbol) ? "Diacritic"
            : SpeechSymbol.IsSuprasegmental(symbol) ? "Suprasegmental"
            : null;
    }

    private static string? GetSoundType(SpeechSound sound)
    {
        return SpeechSound.IsConsonant(sound) ? nameof(SpeechSoundType.Consonant)
            : SpeechSound.IsVowel(sound) ? nameof(SpeechSoundType.Vowel)
            : null;
    }

    private sealed record SoundFile(
        string Description, SymbolEntry[] Symbols, SoundEntry[] Sounds, PhonemeEntry[] Phonemes);

    private sealed record SymbolEntry(string Symbol, string Name, string? Kind = null);

    private sealed record SoundEntry(string Sound, string Type, string? Name = null);

    private sealed record PhonemeEntry(
        string Name, string Language, string Abstraction, string Type, string[] Allophones);

    private sealed record ReadingFile(string Description, ReadingCase[] Cases);

    private sealed record ReadingCase(
        string Name, string Text, string? Sound = null, string? Type = null, bool Rejected = false);
}
