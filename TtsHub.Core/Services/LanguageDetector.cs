namespace TtsHub.Core.Services;

/// <summary>Simple heuristic language detector based on Unicode script ranges.</summary>
public static class LanguageDetector
{
    // CJK Unified Ideographs ranges
    private static readonly (int Start, int End)[] _chineseRanges =
    [
        (0x4E00, 0x9FFF),   // CJK Unified Ideographs
        (0x3400, 0x4DBF),   // CJK Extension A
        (0x20000, 0x2A6DF), // CJK Extension B
        (0x2A700, 0x2B73F), // CJK Extension C/D/E
        (0x3000, 0x303F),   // CJK Symbols and Punctuation
        (0xFF00, 0xFFEF),   // Halfwidth/Fullwidth Forms
    ];

    // Vietnamese diacritics (Latin Extended Additional)
    private static bool IsVietnamese(string text)
    {
        // Vietnamese-specific characters with tonal marks
        const string viChars = "ắặằẳẵăấầẩẫậâáàảãạđếềểễệêéèẻẽẹíìỉĩịốồổỗộôớờởỡợơóòỏõọúùủũụứừửữựưýỳỷỹỵ"
                               + "ẮẶẰẲẴĂẤẦẨẪẬÂÁÀẢÃẠĐẾỀỂỄỆÊÉÈẺẼẸÍÌỈĨỊỐỒỔỖỘÔỚỜỞỠỢƠÓÒỎÕỌÚÙỦŨỤỨỪỬỮỰƯÝỲỶỸỴ";
        return text.Any(c => viChars.Contains(c));
    }

    private static bool IsChinese(string text) =>
        text.Any(c => _chineseRanges.Any(r => c >= r.Start && c <= r.End));

    private static bool IsJapanese(string text) =>
        text.Any(c => (c >= 0x3040 && c <= 0x30FF) || (c >= 0xFF65 && c <= 0xFF9F));

    private static bool IsKorean(string text) =>
        text.Any(c => c >= 0xAC00 && c <= 0xD7A3);

    private static bool IsArabic(string text) =>
        text.Any(c => c >= 0x0600 && c <= 0x06FF);

    private static bool IsRussian(string text) =>
        text.Any(c => c >= 0x0400 && c <= 0x04FF);

    private static bool IsFrench(string text)
    {
        const string frChars = "œæçéèêëàâîïôùûüŒÆÇÉÈÊËÀÂÎÏÔÙÛÜ";
        int frCount = text.Count(c => frChars.Contains(c));
        return frCount > 0;
    }

    private static bool IsGerman(string text)
    {
        const string deChars = "äöüßÄÖÜ";
        return text.Any(c => deChars.Contains(c));
    }

    private static bool IsSpanish(string text)
    {
        const string esChars = "ñáéíóú¡¿ÑÁÉÍÓÚ";
        return text.Any(c => esChars.Contains(c));
    }

    public static string Detect(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "en";

        if (IsChinese(text)) return "zh";
        if (IsJapanese(text)) return "ja";
        if (IsKorean(text)) return "ko";
        if (IsArabic(text)) return "ar";
        if (IsVietnamese(text)) return "vi";
        if (IsRussian(text)) return "ru";

        // Simple heuristic for Latin-based European languages
        if (IsGerman(text)) return "de";
        if (IsSpanish(text)) return "es";
        if (IsFrench(text)) return "fr";

        // Default to English for general Latin scripts
        return "en";
    }
}
