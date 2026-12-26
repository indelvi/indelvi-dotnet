// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Speech;

public sealed class SpeechSymbolPermissiveTests
{
    [Theory]
    [InlineData('ɡ')]
    [InlineData('g')]
    [InlineData('?')]
    public void AnUndefinedComparisonIsRejected(char value)
    {
        const SpeechSymbolComparison comparison = (SpeechSymbolComparison)99;

        _ = Assert.Throws<ArgumentOutOfRangeException>(() => SpeechSymbol.TryCreate(value, comparison, out _));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => SpeechSymbol.VoicedVelarPlosive.Equals(value, comparison));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => SpeechSymbol.IsConsonant(value, comparison));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => SpeechSymbol.IsVowel(value, comparison));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => SpeechSymbol.IsConsonantOrVowel(value, comparison));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => SpeechSymbol.IsDiacritic(value, comparison));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => SpeechSymbol.IsSuprasegmental(value, comparison));
    }

    [Theory]
    [InlineData('p')]
    [InlineData('t')]
    [InlineData('k')]
    [InlineData('ɡ')]
    public void IsConsonant_StrictConsonant_ReturnsTrueForExactAndPermissive(char c)
    {
        Assert.True(SpeechSymbol.IsConsonant(c, SpeechSymbolComparison.Exact));
        Assert.True(SpeechSymbol.IsConsonant(c, SpeechSymbolComparison.Permissive));
        Assert.True(SpeechSymbol.IsConsonantOrVowel(c, SpeechSymbolComparison.Permissive));
    }

    [Theory]
    [InlineData('a')]
    [InlineData('i')]
    [InlineData('u')]
    [InlineData('ə')]
    public void IsVowel_StrictVowel_ReturnsTrueForExactAndPermissive(char c)
    {
        Assert.True(SpeechSymbol.IsVowel(c, SpeechSymbolComparison.Exact));
        Assert.True(SpeechSymbol.IsVowel(c, SpeechSymbolComparison.Permissive));
        Assert.True(SpeechSymbol.IsConsonantOrVowel(c, SpeechSymbolComparison.Permissive));
    }

    [Theory]
    [InlineData('g')]
    [InlineData('!')]
    public void IsConsonant_EquivalentCharacter_ReturnsFalseForExactAndTrueForPermissive(char c)
    {
        Assert.False(SpeechSymbol.IsConsonant(c, SpeechSymbolComparison.Exact));
        Assert.True(SpeechSymbol.IsConsonant(c, SpeechSymbolComparison.Permissive));
        Assert.True(SpeechSymbol.IsConsonantOrVowel(c, SpeechSymbolComparison.Permissive));
    }

    [Fact]
    public void IsDiacriticAndSuprasegmental_StrictSymbols_ReturnTrueForPermissive()
    {
        var diacritic = (char)SpeechSymbol.Diacritics.First();
        var suprasegmental = (char)SpeechSymbol.Suprasegmentals.First();

        Assert.True(SpeechSymbol.IsDiacritic(diacritic, SpeechSymbolComparison.Permissive));
        Assert.True(SpeechSymbol.IsSuprasegmental(suprasegmental, SpeechSymbolComparison.Permissive));
        Assert.False(SpeechSymbol.IsConsonant('?', SpeechSymbolComparison.Permissive));
        Assert.False(SpeechSymbol.IsVowel('?', SpeechSymbolComparison.Permissive));
    }

    [Fact]
    public void TryCreate_EquivalentCharacters_MapsToCanonicalIpaSymbol()
    {
        Assert.True(SpeechSymbol.TryCreate('g', SpeechSymbolComparison.Permissive, out var g));
        Assert.Equal(SpeechSymbol.VoicedVelarPlosive, g);

        Assert.True(SpeechSymbol.TryCreate('\'', SpeechSymbolComparison.Permissive, out var ejective));
        Assert.Equal(SpeechSymbol.Ejective, ejective);

        Assert.True(SpeechSymbol.TryCreate('!', SpeechSymbolComparison.Permissive, out var click));
        Assert.Equal(SpeechSymbol.VoicelessPostalveolarClick, click);

        Assert.False(SpeechSymbol.TryCreate('?', SpeechSymbolComparison.Permissive, out var unknown));
        Assert.Equal(default, unknown);
    }

    [Fact]
    public void Equals_EquivalentCharacters_IsSymmetricForPermissive()
    {
        var strict = SpeechSymbol.VoicedVelarPlosive;
        var alternate = SpeechSymbol.VoicedVelarPlosiveAlt;

        Assert.True(strict.Equals(alternate.Value, SpeechSymbolComparison.Permissive));
        Assert.True(alternate.Equals(strict.Value, SpeechSymbolComparison.Permissive));
        Assert.False(strict.Equals(alternate.Value));
        Assert.False(alternate.Equals(strict.Value));
        Assert.True(SpeechSymbol.Ejective.Equals('\'', SpeechSymbolComparison.Permissive));
        Assert.True(SpeechSymbol.VoicelessPostalveolarClick.Equals('!', SpeechSymbolComparison.Permissive));
        Assert.False(strict.Equals('k', SpeechSymbolComparison.Permissive));
    }
}
