// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Speech;

/// <summary>
/// Specifies what a transcription records, which its delimiters show.
/// </summary>
/// <remarks>
/// See <see href="https://en.wikipedia.org/wiki/International_Phonetic_Alphabet#Brackets_and_transcription_delimiters">
/// Brackets and transcription delimiters</see>.
/// </remarks>
public enum TranscriptionNotation
{
    /// <summary>
    /// The notation is unknown. The transcription has no delimiters.
    /// </summary>
    Undefined,

    /// <summary>
    /// The sounds as spoken, in square brackets: <c>[...]</c>.
    /// </summary>
    Phonetic,

    /// <summary>
    /// The phonemes of the language, between slashes: <c>/.../</c>.
    /// </summary>
    Phonemic,

    /// <summary>
    /// The prosody, in braces: <c>{...}</c>.
    /// </summary>
    Prosodic,

    /// <summary>
    /// Speech that could not be made out, or that was mouthed without sound, in parentheses: <c>(...)</c>.
    /// </summary>
    IndistinguishableOrSilentArticulation,

    /// <summary>
    /// Speech hidden by another noise, or the noise itself, in double parentheses: <c>⸨...⸩</c>.
    /// </summary>
    ObscuredSpeechOrObscuringNoise
}
