using UnityEngine;

public enum Language
{
    English,
    French,
    Japanese
}

public class G2PFactory : MonoBehaviour
{
    private Language currentLanguage {get; set;}

    private IG2PEngine englishEngine;
    private IG2PEngine frenchEngine;
    private IG2PEngine japaneseEngine;

    private void Awake()
    {
        // EnglishG2P is a MonoBehaviour, so it stays as Component
        englishEngine = GetComponent<EnglishG2P>() ?? gameObject.AddComponent<EnglishG2P>();
        
        // FrenchG2P and JapaneseG2P are plain C# classes, it creates new instances
        frenchEngine = GetComponent<FrenchG2P>() ?? gameObject.AddComponent<FrenchG2P>();
        japaneseEngine = new JapaneseG2P();
    }

    public IG2PEngine GetEngine()
    {
        return currentLanguage switch
        {
            Language.English => englishEngine,
            Language.French => frenchEngine,
            Language.Japanese => japaneseEngine,
            _ => englishEngine
        };
    }

    /// <summary>
    /// Detects language from text. Returns "ja", "fr", or "en".
    /// Japanese is detected by Unicode range — reliable and instant.
    /// French vs English is detected by a small set of common French function words.
    /// Falls back to "en" if nothing matches.
    /// </summary>
    public static Language AutoDetect(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Language.English;

        // Japanese: hiragana U+3040–U+309F, katakana U+30A0–U+30FF.
        // One character is enough — mixed scripts are common in Japanese.
        foreach (char c in text)
        {
            if ((c >= 0x3040 && c <= 0x309F) || (c >= 0x30A0 && c <= 0x30FF))
                return Language.Japanese;
        }

        // French accented characters are definitive — English never uses these.
        // Checking these before the word list is faster and more reliable.
        string[] frenchAccents = { "é", "è", "ê", "ë", "à", "â", "ù", "û", "î", "ï", "ô", "ç", "œ", "æ" };
        foreach (string accent in frenchAccents)
        {
            if (text.Contains(accent) || text.Contains(accent.ToUpperInvariant()))
                return Language.French;
        }

        // French function words as fallback for unaccented French text.
        // Spaces around markers prevent false matches inside longer English words.
        string lower = text.ToLowerInvariant();
        string[] frenchMarkers = {
            " je ", " tu ", " il ", " elle ", " nous ", " vous ", " ils ",
            " le ", " la ", " les ", " un ", " une ", " des ",
            " est ", " sont ", " avec ", " pour ", " dans ", " sur ",
            " que ", " qui ", " pas ", " non ", "je ", "bonjour"
        };

        foreach (string marker in frenchMarkers)
        {
            if (lower.Contains(marker))
                return Language.French;
        }

        return Language.English;
    }
    public void SetLanguage(Language lang)
    {
        currentLanguage = lang;
    }

    public Language AutoDetectAndSetLanguage(string text)
    {
        currentLanguage = AutoDetect(text);
        PolySyncDebug.Log($"G2PFactory: Auto-detected language as {currentLanguage} for text: {text}");
        return currentLanguage;
    }
}

