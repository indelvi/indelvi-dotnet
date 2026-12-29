// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Indelvi.Elements;

public sealed class ConsumerCompilationTests
{
    // Compile as a separate consumer with the SDK's framework references and the libraries under test.
    // Reuse the metadata across cases. Each expression gets its own syntax tree and diagnostics.
    private static readonly CSharpCompilation s_consumer = CSharpCompilation.Create(
        "Consumer",
        references: References(),
        options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
            nullableContextOptions: NullableContextOptions.Enable));

    private static IEnumerable<MetadataReference> References()
    {
        var output = AppContext.BaseDirectory;
        return Directory.EnumerateFiles(Path.Combine(output, "refs"), "*.dll")
            .Concat(Directory.EnumerateFiles(output, "Indelvi.*.dll"))
            .Concat(Directory.EnumerateFiles(output, "Axiotypic.*.dll"))
            .Select(static path => MetadataReference.CreateFromFile(path));
    }

    [Theory]
    [InlineData("SpeechClarity.Clear == default", "SpeechClarity.Clear == Completeness.Complete")]
    [InlineData("Completeness.Complete == Completeness.Partial", "Completeness.Complete == SpeechClarity.Clear")]
    [InlineData("new Amount(1m) == Amount.Zero", "new Amount(1m) == new Percent(1m)")]
    [InlineData("ratio.ToPercent() == percent", "ratio == percent")]
    [InlineData("percent.ToSignedRatio() == ratio", "percent == ratio")]
    [InlineData("word == default", "word == \"cat\"")]
    [InlineData("word.Equals(\"cat\")", "\"cat\" == word")]
    [InlineData("word.Equals(default(TokenText))", "word == default(TokenText)")]
    [InlineData("word.Equals(default(TokenText))", "default(TokenText) == word")]
    [InlineData("wordId == default(WordId)", "wordId == default(MeasureId)")]
    [InlineData("wordId == default(WordId)", "default(MeasureId) == wordId")]
    public void EqualityRequiresCompatibleOperands(string valid, string invalid)
    {
        AssertPair("bool", valid, invalid, "CS0019");
    }

    [Theory]
    [InlineData("int", "(int)SpeechClarity.Clear + (int)Completeness.Complete",
        "SpeechClarity.Clear + Completeness.Complete", "CS0019")]
    [InlineData("Count", "count - 2", "count - quantity", "CS0019")]
    [InlineData("char", "(char)symbol", "symbol", "CS0266")]
    [InlineData("int", "(int)symbol", "symbol", "CS0266")]
    [InlineData("uint", "(uint)symbol", "symbol", "CS0266")]
    [InlineData("SpeechSound", "SpeechSound.FromSymbol(symbol)", "symbol", "CS0266")]
    [InlineData("ulong", "(ulong)wordId", "wordId", "CS0266")]
    [InlineData("decimal", "(decimal)ratio", "ratio", "CS0266")]
    [InlineData("bool", "YesNo.Yes.ToBoolean()", "YesNo.Yes", "CS0266")]
    [InlineData("long", "(long)count", "count", "CS0266")]
    [InlineData("ulong", "(ulong)count", "count", "CS0266")]
    public void ConversionsRequireAnExplicitChoice(string type, string valid, string invalid, string diagnostic)
    {
        AssertPair(type, valid, invalid, diagnostic);
    }

    [Theory]
    [InlineData("typeof(Measure<Count>)", "typeof(Measure<YesNo>)")]
    [InlineData("typeof(Measure<Binary, WordId>)", "typeof(Measure<Count, WordId>)")]
    [InlineData("typeof(Measure<Binary, Guid>)", "typeof(Measure<SignedRatio, Guid>)")]
    [InlineData("typeof(Observation<SpeechClarity, SpeechSound>)", "typeof(Observation<Amount, SpeechSound>)")]
    public void RecordingRequiresSupportedValueTypes(string valid, string invalid)
    {
        AssertPair("Type", valid, invalid, "CS0315");
    }

    [Fact]
    public void OnlyIdentifiableParametersExposeTheirIdentifier()
    {
        AssertPair("ulong", "wordId.GetIntegerId()", "Guid.Empty.GetIntegerId()", "CS0315");
    }

    [Theory]
    [InlineData("bool", "WordId.TryParse(default, out _)")]
    [InlineData("bool", "SpeechSymbol.TryParse(null, out _)")]
    [InlineData("bool", "count.TryFormat(default, out _)")]
    [InlineData("WordText", "WordText.Parse(default!)")]
    [InlineData("Count", "uint.MaxValue")]
    [InlineData("Binary", "false")]
    [InlineData("YesNo", "true")]
    [InlineData("SpeechSymbolSequence", "SpeechSound.FromSymbol(symbol)")]
    [InlineData("SpeechSymbolSequence", "default(Span<SpeechSymbol>)")]
    [InlineData("SpeechSymbolSequence", "default(ReadOnlySpan<SpeechSymbol>)")]
    public void LiteralOverloadsAndLosslessConversionsRemainUnambiguous(string type, string expression)
    {
        Assert.Empty(Compile(type, expression));
    }

    private static void AssertPair(string type, string valid, string invalid, string expectedDiagnostic)
    {
        Assert.Empty(Compile(type, valid));
        var error = Assert.Single(Compile(type, invalid));
        Assert.Equal(DiagnosticSeverity.Error, error.Severity);
        Assert.Equal(expectedDiagnostic, error.Id);
    }

    private static IEnumerable<Diagnostic> Compile(string type, string expression)
    {
        var tree = CSharpSyntaxTree.ParseText($$"""
            using System;
            using Axiotypic.Language.Annotations;
            using Indelvi.Elements;
            using Indelvi.Observations;
            using Indelvi.Speech;

            public static class Consumer
            {
                public static {{type}} Read(WordText word, WordId wordId, SpeechSymbol symbol,
                    Count count, int quantity, SignedRatio ratio, Percent percent) => {{expression}};
            }
            """);

        return s_consumer.AddSyntaxTrees(tree).GetDiagnostics()
            .Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Warning or DiagnosticSeverity.Error);
    }
}
