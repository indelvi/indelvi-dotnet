// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Speech;

/// <summary>
/// Broad transcriptions of common English words.
/// </summary>
internal static class TranscriptionData
{
    private static readonly string[] s_words =
    [
        "ˈæpəl", "ˈæftə", "ɑːm", "ˈɑːnsə", "əˈbaʊt", "əˈɡoʊ", "aɪs", "aʊt", "bæt", "biː", "ˈbɪɡə", "buːt",
        "bɹɪdʒ", "ˈbʌtə", "kæt", "kiː", "kʊk", "ˈkɪtʃən", "tʃeə", "tʃiːz", "ˈtʃɪkɪn", "dæd", "dɔː", "ˈdɪnə",
        "ˈdʌɡˌaʊt", "dʒʌmp", "dʒuːs", "ˈdʒɛntəl", "ɪə", "iːt", "ɛɡ", "eɪt", "ˈɛləfənt", "ˈiːvnɪŋ", "fɪʃ",
        "fʊt", "ˈfɑːðə", "ˈfɪŋɡə", "ɡoʊt", "ɡɹiːn", "ˈɡɑːdən", "hæt", "haʊs", "ˈhæpi", "hɛˈloʊ", "ɪn",
        "ˈɪnsɛkt", "jɛs", "ˈjɛloʊ", "jʊə", "kɪŋ", "kwiːn", "lɛɡ", "laɪt", "ˈlɛtə", "ˈlɪtəl", "mæn", "muːn",
        "ˈmʌðə", "ˈmɔːnɪŋ", "noʊz", "naɪt", "ˈnʌmbə", "ɒn", "ˈɒɹɪndʒ", "ˈoʊpən", "ɔːl", "ɔɪl", "pɪn", "spɪn",
        "ˈpeɪpə", "ˈpɛnsəl", "ɹɛd", "ˈɹæbɪt", "ˈɹʌnɪŋ", "sʌn", "siː", "ˈsɪstə", "ʃuː", "ʃɪp", "ˈʃʊɡə", "tɹiː",
        "teɪl", "ˈteɪbəl", "θɪŋk", "θɹiː", "ðɪs", "ˈðeəfɔː", "ʌp", "ˈʌnˌdʌn", "ɜːθ", "væn", "ˈvɪlɪdʒ",
        "ˈvɛɹi", "wɔːk", "wɪnd", "ˈwɪndoʊ", "hwɪtʃ", "zuː", "ˈzɛbɹə", "ˈʒɒnɹə",
    ];

    public static TheoryData<string> Words => [.. s_words];

    public static TheoryData<string> PhoneticWords => [.. s_words.Select(word => $"[{word}]")];
}
