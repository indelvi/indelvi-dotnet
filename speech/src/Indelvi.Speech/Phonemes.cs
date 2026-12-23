// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
using Axiotypic.Globalization;

namespace Indelvi.Speech;

/// <summary>
/// Defines commonly recognized phonemes.
/// </summary>
[SuppressMessage("Design", "CA1034:Nested types should not be visible", Justification = "Groups the phonemes by language, as in Phonemes.English.k.")]
public static class Phonemes
{
    /// <summary>
    /// Defines commonly recognized phonemes in the English language.
    /// </summary>
    public static class English
    {
        // ---------------------------------------------------------------------
        // Labial consonants

        /// <summary>
        /// The English phoneme /m/ as in ⟨mouse⟩ and ⟨him⟩.
        /// </summary>
        public static readonly Phoneme m = Create(SpeechSound.VoicedBilabialNasal,
        [
            // ⟨symphony⟩
            SpeechSound.VoicedLabiodentalNasal,
        ]);

        /// <summary>
        /// The English phoneme /p/ as in ⟨pin⟩ and ⟨spin⟩.
        /// </summary>
        public static readonly Phoneme p = Create(SpeechSound.VoicelessBilabialPlosive,
        [
            // ⟨pin⟩
            SpeechSound.ParseInvariant("pʰ"),
        ]);

        /// <summary>
        /// The English phoneme /b/ as in ⟨bin⟩ and ⟨bit⟩.
        /// </summary>
        public static readonly Phoneme b = Create(SpeechSound.VoicedBilabialPlosive,
        [
            // ⟨web⟩
            SpeechSound.ParseInvariant("b̥"),
        ]);

        /// <summary>
        /// The English phoneme /f/ as in ⟨find⟩ and ⟨fad⟩.
        /// </summary>
        public static readonly Phoneme f = Create(SpeechSound.VoicelessLabiodentalFricative,
        [
            SpeechSound.VoicelessBilabialFricative,
        ]);

        /// <summary>
        /// The English phoneme /v/ as in ⟨van⟩ and ⟨vase⟩.
        /// </summary>
        public static readonly Phoneme v = Create(SpeechSound.VoicedLabiodentalFricative,
        [
            SpeechSound.VoicedBilabialFricative,
            SpeechSound.ParseInvariant("v̥"),
        ]);

        // ---------------------------------------------------------------------
        // Dental consonants

        /// <summary>
        /// The English phoneme /θ/ as in ⟨think⟩ and ⟨bath⟩.
        /// </summary>
        /// <remarks>
        /// For a contrast with <see cref="dh"/>, consider ⟨thigh⟩ and ⟨thy⟩.
        /// </remarks>
        public static readonly Phoneme th = Create(SpeechSound.VoicelessDentalFricative,
        [
            SpeechSound.ParseInvariant("t̪ʰ"),
        ]);

        /// <summary>
        /// The English phoneme /ð/ (also respelled <u>th</u>) as in ⟨feather⟩ and ⟨this⟩.
        /// </summary>
        /// <remarks>
        /// For a contrast with <see cref="th"/>, consider ⟨thigh⟩ and ⟨thy⟩.
        /// </remarks>
        public static readonly Phoneme dh = Create(SpeechSound.VoicedDentalFricative);

        // ---------------------------------------------------------------------
        // Alveolar consonants

        /// <summary>
        /// The English phoneme /n/ as in ⟨nod⟩.
        /// </summary>
        public static readonly Phoneme n = Create(SpeechSound.VoicedAlveolarNasal);

        /// <summary>
        /// The English phoneme /t/ as in ⟨top⟩ or ⟨tin⟩.
        /// </summary>
        public static readonly Phoneme t = Create(SpeechSound.VoicelessAlveolarPlosive,
        [
            // ⟨top⟩
            SpeechSound.ParseInvariant("tʰ"),
        ]);

        /// <summary>
        /// The English phoneme /d/ as in ⟨dog⟩ or ⟨din⟩.
        /// </summary>
        public static readonly Phoneme d = Create(SpeechSound.VoicedAlveolarPlosive,
        [
            SpeechSound.VoicedAlveolarTap,
            SpeechSound.ParseInvariant("d̥"),
        ]);

        /// <summary>
        /// The English phoneme /s/ as in ⟨sing⟩.
        /// </summary>
        public static readonly Phoneme s = Create(SpeechSound.VoicelessAlveolarFricative);

        /// <summary>
        /// The English phoneme /z/ as in ⟨zoo⟩.
        /// </summary>
        public static readonly Phoneme z = Create(SpeechSound.VoicedAlveolarFricative);

        /// <summary>
        /// The English phoneme /l/ as in ⟨long⟩.
        /// </summary>
        public static readonly Phoneme l = Create(SpeechSound.VoicedAlveolarLateralApproximant,
        [
            SpeechSound.VoicelessAlveolarLateralFricative,  // ɬ
        ]);

        // ---------------------------------------------------------------------
        // Post-alveolar consonants

        /// <summary>
        /// The English phoneme /t͡ʃ/ as in ⟨church⟩.
        /// </summary>
        public static readonly Phoneme ch = Create(SpeechSound.VoicelessPostalveolarAffricate,
        [
            new(
            [
                SpeechSymbol.VoicelessAlveolarPlosive,
                SpeechSymbol.VoicelessPostalveolarFricative
            ]),
        ]);

        /// <summary>
        /// The English phoneme /d͡ʒ/ as in ⟨judge⟩.
        /// </summary>
        public static readonly Phoneme j = Create(SpeechSound.VoicedPostalveolarAffricate,
        [
            new(
            [
                SpeechSymbol.VoicedAlveolarPlosive,
                SpeechSymbol.VoicedPostalveolarFricative
            ]),
        ]);

        /// <summary>
        /// The English phoneme /ʃ/ as in ⟨ship⟩.
        /// </summary>
        public static readonly Phoneme sh = Create(SpeechSound.VoicelessPostalveolarFricative);

        /// <summary>
        /// The English phoneme /ʒ/ as in ⟨vision⟩.
        /// </summary>
        public static readonly Phoneme zh = Create(SpeechSound.VoicedPostalveolarFricative);

        /// <summary>
        /// The English phoneme /ɹ̠/ as in ⟨run⟩.
        /// </summary>
        /// <remarks>
        /// The abstraction is the <see cref="SpeechSound.VoicedPostalveolarApproximant"/>,
        /// the most common pronunciation of /r/ in English.
        /// </remarks>
        public static readonly Phoneme r = Create(SpeechSound.VoicedPostalveolarApproximant,
        [
            SpeechSound.VoicedAlveolarApproximant,

            // Retroflex, in some North American, West Country and Irish accents.
            SpeechSound.VoicedRetroflexApproximant,

            // Tapped, in many Scottish accents and in some Welsh, Indian and South African ones.
            SpeechSound.VoicedAlveolarTap,

            // Trilled, or rolled, in some Scottish accents.
            SpeechSound.VoicedAlveolarTrill,

            // Uvular, in some Northumbrian accents.
            SpeechSound.VoicedUvularFricative,
        ]);

        // ---------------------------------------------------------------------
        // Palatal consonant

        /// <summary>
        /// The English phoneme /j/ as in ⟨yes⟩.
        /// </summary>
        public static readonly Phoneme y = Create(SpeechSound.VoicedPalatalApproximant);

        // ---------------------------------------------------------------------
        // Velar consonants

        /// <summary>
        /// The English phoneme /ŋ/ as in ⟨sing⟩.
        /// </summary>
        public static readonly Phoneme ng = Create(SpeechSound.VoicedVelarNasal);

        /// <summary>
        /// The English phoneme /k/ as in ⟨kick⟩.
        /// </summary>
        public static readonly Phoneme k = Create(SpeechSound.VoicelessVelarPlosive,
        [
            // ⟨kick⟩
            SpeechSound.ParseInvariant("kʰ"),
        ]);

        /// <summary>
        /// The English phoneme /ɡ/ as in ⟨gate⟩.
        /// </summary>
        public static readonly Phoneme g = Create(SpeechSound.VoicedVelarPlosive);

        /// <summary>
        /// The English phoneme /x/ as in ⟨loch⟩.
        /// </summary>
        public static readonly Phoneme k͟h = Create(SpeechSound.VoicelessVelarFricative);

        /// <summary>
        /// The English phoneme /w/ as in ⟨wine⟩ and ⟨swim⟩.
        /// </summary>
        /// <remarks>
        /// Speakers with the <see href="https://en.wikipedia.org/wiki/Wine%E2%80%93whine_merger">wine–whine merger</see>
        /// pronounce ⟨wine⟩ and ⟨whine⟩ the same. See also <see cref="hw"/>.
        /// </remarks>
        public static readonly Phoneme w = Create(SpeechSound.VoicedLabialVelarApproximant,
        [
            SpeechSound.VoicelessLabialVelarFricative,
            SpeechSound.ParseInvariant("hw"),
        ]);

        /// <summary>
        /// The English phoneme /ʍ/ as in ⟨which⟩.
        /// </summary>
        /// <remarks>
        /// Speakers with the <see href="https://en.wikipedia.org/wiki/Wine%E2%80%93whine_merger">wine–whine merger</see>
        /// pronounce ⟨wine⟩ and ⟨whine⟩ the same. See also <see cref="w"/>.
        /// </remarks>
        public static readonly Phoneme hw = Create(SpeechSound.VoicelessLabialVelarFricative,
        [
            SpeechSound.ParseInvariant("hw"),
        ]);

        // ---------------------------------------------------------------------
        // Glottal consonant

        /// <summary>
        /// The English phoneme /h/ as in ⟨hat⟩ and ⟨ham⟩.
        /// </summary>
        public static readonly Phoneme h = Create(SpeechSound.VoicelessGlottalFricative);

        // ---------------------------------------------------------------------
        // Vowels - front

        /// <summary>
        /// The English phoneme /ɪ/ as in ⟨bit⟩.
        /// </summary>
        public static readonly Phoneme i = Create(SpeechSound.NearCloseNearFrontUnrounded);

        /// <summary>
        /// The English phoneme /ɛ/ as in ⟨let⟩.
        /// </summary>
        public static readonly Phoneme e = Create(SpeechSound.OpenMidFrontUnroundedVowel,
        [
            SpeechSound.ParseInvariant("ɛː")
        ]);

        /// <summary>
        /// The English phoneme /æ/ as in ⟨cat⟩, ⟨trap⟩ and ⟨ham⟩.
        /// </summary>
        public static readonly Phoneme a = Create(SpeechSound.NearOpenFrontUnroundedVowel,
        [
            SpeechSound.OpenFrontUnroundedVowel,
            // See also https://en.wikipedia.org/wiki/Open_central_unrounded_vowel
        ]);

        /// <summary>
        /// The English phoneme /iː/ as in ⟨see⟩.
        /// </summary>
        public static readonly Phoneme ee = Create(SpeechSound.ParseInvariant("iː"),
        [
            SpeechSound.CloseFrontUnroundedVowel
        ]);

        // ---------------------------------------------------------------------
        // Vowels - central

        /// <summary>
        /// The English phoneme /ə/ as in ⟨about⟩, ⟨comma⟩ and ⟨letter⟩.
        /// </summary>
        public static readonly Phoneme uh = Create(SpeechSound.MidCentralVowel,
        [
            SpeechSound.ParseInvariant("ər"),
            SpeechSound.ParseInvariant("ɐ"),   // [ɐbˈaʊt] ⟨about⟩
        ]);

        // ---------------------------------------------------------------------
        // Vowels - back

        /// <summary>
        /// The English phoneme /ʊ/ as in ⟨took⟩.
        /// </summary>
        public static readonly Phoneme uu = Create(SpeechSound.NearCloseNearBackRoundedVowel);

        /// <summary>
        /// The English phoneme /ʌ/ as in ⟨cut⟩.
        /// </summary>
        public static readonly Phoneme u = Create(SpeechSound.OpenMidBackUnroundedVowel);

        /// <summary>
        /// The English phoneme /uː/ as in ⟨soon⟩.
        /// </summary>
        public static readonly Phoneme oo = Create(SpeechSound.ParseInvariant("uː"));

        /// <summary>
        /// The English phoneme /ɔː/ as in ⟨caught⟩.
        /// </summary>
        /// <remarks>
        /// Speakers with both the <see href="https://en.wikipedia.org/wiki/Cot%E2%80%93caught_merger">cot–caught merger</see>
        /// and the father–bother merger pronounce the vowels of ⟨palm⟩, ⟨pot⟩ and ⟨thought⟩ the same.
        /// <para>Also see <see cref="or"/>.</para>
        /// </remarks>
        public static readonly Phoneme aw = Create(SpeechSound.ParseInvariant("ɔː"),
        [
            SpeechSound.OpenMidBackRoundedVowel,    // cot-caught merger
            SpeechSound.OpenBackUnroundedVowel,
        ]);

        /// <summary>
        /// The English phoneme /ɒ/ as in ⟨pot⟩.
        /// </summary>
        /// <remarks>
        /// Speakers with both the <see href="https://en.wikipedia.org/wiki/Cot%E2%80%93caught_merger">cot–caught merger</see>
        /// and the father–bother merger pronounce the vowels of ⟨palm⟩, ⟨pot⟩ and ⟨thought⟩ the same.
        /// </remarks>
        public static readonly Phoneme o = Create(SpeechSound.OpenBackRoundedVowel);

        /// <summary>
        /// The English phoneme /ɑː/ as in ⟨father⟩. (See also <see cref="ar"/>.)
        /// </summary>
        /// <remarks>
        /// <para>
        /// The distinction between /ɑːr/ and /ɑː/ is subtle.
        /// </para>
        /// <para>
        /// Speakers with both the <see href="https://en.wikipedia.org/wiki/Cot%E2%80%93caught_merger">cot–caught merger</see>
        /// and the father–bother merger pronounce the vowels of ⟨palm⟩, ⟨pot⟩ and ⟨thought⟩ the same.
        /// </para>
        /// </remarks>
        public static readonly Phoneme ah = Create(SpeechSound.ParseInvariant("ɑː"),
        [
            SpeechSound.NearOpenFrontUnroundedVowel, // bath like trap
        ]);

        // ---------------------------------------------------------------------
        // Vowels - diphthongs

        /// <summary>
        /// The English phoneme /eɪ/ as in ⟨day⟩.
        /// </summary>
        public static readonly Phoneme ay = Create(SpeechSound.ParseInvariant("eɪ"));

        /// <summary>
        /// The English phoneme /aɪ/ as in ⟨by⟩ or ⟨high⟩.
        /// </summary>
        public static readonly Phoneme igh = Create(SpeechSound.ParseInvariant("aɪ"),
        [
            SpeechSound.OpenFrontUnroundedVowel,
            SpeechSound.ParseInvariant("aɪ"),
            SpeechSound.ParseInvariant("ɐɪ"),
            SpeechSound.ParseInvariant("ɑɪ"),
        ]);

        /// <summary>
        /// The English phoneme /oʊ/ as in ⟨no⟩ and ⟨goat⟩.
        /// </summary>
        public static readonly Phoneme oh = Create(SpeechSound.ParseInvariant("oʊ"),
        [
            SpeechSound.ParseInvariant("əʊ"),
        ]);

        /// <summary>
        /// The English phoneme /ɔɪ/ as in ⟨noise⟩.
        /// </summary>
        public static readonly Phoneme oy = Create(SpeechSound.ParseInvariant("ɔɪ"));

        /// <summary>
        /// The English phoneme /aʊ/ as in ⟨out⟩.
        /// </summary>
        public static readonly Phoneme ow = Create(SpeechSound.ParseInvariant("aʊ"));

        // ---------------------------------------------------------------------
        // Vowels - r-controlled

        /// <summary>
        /// The English phoneme /ɜː/ as in ⟨word⟩ and ⟨nurse⟩.
        /// </summary>
        public static readonly Phoneme ur = Create(SpeechSound.ParseInvariant("ɜː"),
        [
            SpeechSound.ParseInvariant("ɜr"),
            SpeechSound.ParseInvariant("ɜːr"),
            SpeechSound.ParseInvariant("ɜ˞"),
        ]);

        /// <summary>
        /// The English phoneme /ɑːr/ as in ⟨arm⟩. (See also <see cref="ah"/>.)
        /// </summary>
        /// <remarks>
        /// The distinction between /ɑːr/ and /ɑː/ is subtle.
        /// </remarks>
        public static readonly Phoneme ar = Create(SpeechSound.ParseInvariant("ɑːr"), // distinguish from ah,
        [
            SpeechSound.ParseInvariant("ɑr"),
            SpeechSound.ParseInvariant("ɑː"),
            SpeechSound.ParseInvariant("ɑ˞"),
        ]);

        /// <summary>
        /// The English phoneme /ɔːr/ as in ⟨north⟩ and ⟨force⟩.
        /// </summary>
        public static readonly Phoneme or = Create(SpeechSound.ParseInvariant("ɔːr"), // distinguish from aw,
        [
            SpeechSound.ParseInvariant("oʊr"),
        ]);

        /// <summary>
        /// The English phoneme /ɛː/ as in ⟨hair⟩ and ⟨square⟩.
        /// </summary>
        public static readonly Phoneme air = Create(SpeechSound.ParseInvariant("ɛː"),
        [
            SpeechSound.ParseInvariant("ɛr"),
            SpeechSound.ParseInvariant("ɛːr"),
            SpeechSound.ParseInvariant("ɛə"),
            SpeechSound.ParseInvariant("ɛəɹ"),
            SpeechSound.ParseInvariant("eɹ"),
            SpeechSound.ParseInvariant("ɛɹ"),
            SpeechSound.ParseInvariant("eə"),
            SpeechSound.ParseInvariant("eəɹ"),
        ]);

        /// <summary>
        /// The English phoneme /ɪə/ (also respelled ear) as in ⟨here⟩ or ⟨ear⟩.
        /// </summary>
        public static readonly Phoneme eer = Create(SpeechSound.ParseInvariant("ɪə"),
        [
            SpeechSound.ParseInvariant("iə"),
            SpeechSound.ParseInvariant("ɪər"),
            SpeechSound.ParseInvariant("ɪr"),
            SpeechSound.ParseInvariant("iɹ"),
        ]);

        /// <summary>
        /// The English phoneme /ʊər/ as in ⟨tour⟩.
        /// </summary>
        public static readonly Phoneme oor = Create(SpeechSound.ParseInvariant("ʊər"));

        /// <summary>
        /// The English phoneme /ər/ as in ⟨butter⟩.
        /// </summary>
        public static readonly Phoneme er = Create(SpeechSound.ParseInvariant("ər"));

        // ---------------------------------------------------------------------
        // Vowels - other

        /// <summary>
        /// The English phoneme /juː/ as in ⟨view⟩.
        /// </summary>
        public static readonly Phoneme yoo = Create(SpeechSound.ParseInvariant("juː"));

        // ---------------------------------------------------------------------

        /// <summary>
        /// The set of English consonant phonemes defined in <see cref="English"/>.
        /// </summary>
        public static IReadOnlySet<Phoneme> Consonants { get; } = FrozenSet.ToFrozenSet(
        [
            b,
            ch,
            d,
            dh,
            f,
            g,
            h,
            hw,
            j,
            k,
            k͟h,
            l,
            m,
            n,
            ng,
            p,
            r,
            s,
            sh,
            t,
            th,
            v,
            w,
            y,
            z,
            zh,
        ]);

        /// <summary>
        /// The set of English vowel phonemes defined in <see cref="English"/>.
        /// </summary>
        public static IReadOnlySet<Phoneme> Vowels { get; } = FrozenSet.ToFrozenSet(
        [
            a,
            ah,
            air,
            ar,
            aw,
            ay,
            e,
            ee,
            eer,
            er,
            i,
            igh,
            o,
            oh,
            oo,
            oor,
            or,
            ow,
            oy,
            u,
            uh,
            ur,
            uu,
            yoo,
        ]);

        /// <summary>
        /// The set of all English phonemes (the union of <see cref="Consonants"/> and <see cref="Vowels"/>).
        /// </summary>
        public static IReadOnlySet<Phoneme> All { get; } = FrozenSet.ToFrozenSet(Consonants.Union(Vowels));

        private static Phoneme Create(SpeechSound abstraction, ReadOnlySpan<SpeechSound> allophones = default)
        {
            return new()
            {
                Language = LanguageCode2.English,
                Abstraction = abstraction,
                Allophones = [.. allophones],
            };
        }
    }
}
