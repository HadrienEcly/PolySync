using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using System.IO;

public class FrenchG2P : MonoBehaviour, IG2PEngine
{


    [Header("Dictionary")]
    [SerializeField] private CMUDictSO bakedDict;
    private Dictionary<string, string[]> lexicon;

    [Header("Duration Settings")]
    public float defaultVowelDuration = 0.12f;
    public float defaultStopConsonantDuration = 0.055f;
    public float defaultFricativeDuration = 0.075f;
    public float defaultNasalDuration = 0.075f;
    public float defaultLiquidDuration = 0.07f;
    public float defaultOtherDuration = 0.06f;

    private void Awake()
    {
        LoadDictionary();
    }

    public PhonemeQueue ConvertToPhonemes(string text, List<CharacterTimestamp> timestamps = null)
    {
        PhonemeQueue queue = new PhonemeQueue();

        string normalizedText = NormalizeFrenchText(text);
        string[] words = Tokenize(normalizedText);

        foreach (string rawWord in words)
        {
            if (string.IsNullOrWhiteSpace(rawWord))
                continue;

            string word = rawWord.ToLowerInvariant();

            int oldCount = queue.Count;

            if (TryGetDictionaryPhones(word, out string[] frenchPhones))
            {
                foreach (string frPhone in frenchPhones)
                {
                    string canonicalPhone = MapFrenchPhoneToCanonical(frPhone);

                    if (string.IsNullOrEmpty(canonicalPhone))
                        continue;

                    queue.Enqueue(new Phoneme
                    {
                        arpabet = canonicalPhone,
                        duration = GetDefaultDuration(canonicalPhone),
                        amplitude = 1f
                    });
                }
            }
            else
            {
                List<string> fallbackPhones = FallbackWordToPhones(word);

                foreach (string phone in fallbackPhones)
                {
                    queue.Enqueue(new Phoneme
                    {
                        arpabet = phone,
                        duration = GetDefaultDuration(phone),
                        amplitude = 1f
                    });
                }
            }

            queue.WordPhonemeCounts.Add(queue.Count - oldCount);
        }

        return queue;
    }

   private void LoadDictionary()
{
    if (bakedDict != null)
    {
        bakedDict.Initialize();
        return;
    }

    PolySyncDebug.LogError("[FrenchG2P] No CMUDictSO assigned. Check the PolySync prefab.");
}

   private bool TryGetDictionaryPhones(string word, out string[] phones)
{
    phones = null;

    string key = CMUDictSO.NormalizeKey(word);

    if (bakedDict != null && bakedDict.TryGetPhonemes(key, out phones))
        return true;

    if (lexicon != null && lexicon.TryGetValue(key, out phones))
        return true;

    return false;
}

    private string NormalizeFrenchText(string text)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;

        string s = text.ToLowerInvariant();

        s = s.Replace("’", "'");
        s = s.Replace("œ", "oe");
        s = s.Replace("æ", "ae");

        // Basic clitic expansion.
        // Simple and readable. Not perfect, but good for first French G2P.
        s = s.Replace("j'", "je ");
        s = s.Replace("l'", "le ");
        s = s.Replace("d'", "de ");
        s = s.Replace("n'", "ne ");
        s = s.Replace("qu'", "que ");
        s = s.Replace("c'", "ce ");
        s = s.Replace("s'", "se ");
        s = s.Replace("m'", "me ");
        s = s.Replace("t'", "te ");

        return s;
    }

    private string[] Tokenize(string text)
    {
        char[] separators =
        {
            ' ', '\t', '\n', '\r',
            '.', ',', ';', '!', '?', ':',
            '(', ')', '"', '«', '»',
            '[', ']', '{', '}'
        };

        return text.Split(separators, System.StringSplitOptions.RemoveEmptyEntries);
    }

    private string MapFrenchPhoneToCanonical(string phone)
    {
        string p = phone.ToLowerInvariant();

        return p switch
        {
            // Vowels
            "aa" => "AA",
            "ai" => "EH",
            "ei" => "EY",
            "ee" => "AH",
            "ii" => "IY",
            "ou" => "UW",
            "uu" => "UW",
            "au" => "OW",
            "oo" => "AO",

            // Nasal vowels, visually approximated
            "an" => "AA",
            "on" => "OW",
            "in" => "EH",
            "un" => "EH",

            // Consonants
            "pp" => "P",
            "bb" => "B",
            "tt" => "T",
            "dd" => "D",
            "kk" => "K",
            "gg" => "G",

            "ff" => "F",
            "vv" => "V",
            "ss" => "S",
            "zz" => "Z",
            "ch" => "SH",
            "jj" => "ZH",

            "mm" => "M",
            "nn" => "N",
            "ll" => "L",
            "rr" => "R",

            "ww" => "W",
            "yy" => "Y",
            "uy" => "W",

            // Sometimes single consonants may appear
            "p" => "P",
            "b" => "B",
            "t" => "T",
            "d" => "D",
            "k" => "K",
            "g" => "G",
            "f" => "F",
            "v" => "V",
            "s" => "S",
            "z" => "Z",
            "m" => "M",
            "n" => "N",
            "l" => "L",
            "r" => "R",

            _ => null
        };
    }

    private float GetDefaultDuration(string phone)
    {
        if (IsVowel(phone))
            return defaultVowelDuration;

        if (IsStopConsonant(phone))
            return defaultStopConsonantDuration;

        if (IsFricative(phone))
            return defaultFricativeDuration;

        if (IsNasal(phone))
            return defaultNasalDuration;

        if (IsLiquid(phone))
            return defaultLiquidDuration;

        return defaultOtherDuration;
    }

    private bool IsVowel(string p)
    {
        return p is "AA" or "AE" or "AH" or "AO" or "EH" or "EY" or "IY" or "OW" or "UH" or "UW";
    }

    private bool IsStopConsonant(string p)
    {
        return p is "P" or "B" or "T" or "D" or "K" or "G";
    }

    private bool IsFricative(string p)
    {
        return p is "F" or "V" or "S" or "Z" or "SH" or "ZH";
    }

    private bool IsNasal(string p)
    {
        return p is "M" or "N" or "NG";
    }

    private bool IsLiquid(string p)
    {
        return p is "L" or "R" or "W" or "Y";
    }

    private List<string> FallbackWordToPhones(string word)
    {
        List<string> phones = new List<string>();

        int i = 0;

        while (i < word.Length)
        {
            string remaining = word.Substring(i);

            if (remaining.StartsWith("eau"))
            {
                phones.Add("OW");
                i += 3;
            }
            else if (remaining.StartsWith("ain") || remaining.StartsWith("ein"))
            {
                phones.Add("EH");
                i += 3;
            }
            else if (remaining.StartsWith("ch"))
            {
                phones.Add("SH");
                i += 2;
            }
            else if (remaining.StartsWith("ou"))
            {
                phones.Add("UW");
                i += 2;
            }
            else if (remaining.StartsWith("au"))
            {
                phones.Add("OW");
                i += 2;
            }
            else if (remaining.StartsWith("oi"))
            {
                phones.Add("W");
                phones.Add("AA");
                i += 2;
            }
            else if (remaining.StartsWith("ai") || remaining.StartsWith("ei"))
            {
                phones.Add("EH");
                i += 2;
            }
            else if (remaining.StartsWith("an") || remaining.StartsWith("en") ||
                     remaining.StartsWith("am") || remaining.StartsWith("em"))
            {
                phones.Add("AA");
                i += 2;
            }
            else if (remaining.StartsWith("on") || remaining.StartsWith("om"))
            {
                phones.Add("OW");
                i += 2;
            }
            else if (remaining.StartsWith("in") || remaining.StartsWith("im"))
            {
                phones.Add("EH");
                i += 2;
            }
            else if (remaining.StartsWith("qu"))
            {
                phones.Add("K");
                i += 2;
            }
            else if (remaining.StartsWith("gn"))
            {
                phones.Add("N");
                phones.Add("Y");
                i += 2;
            }
            else
            {
                string p = LetterToPhone(word[i]);

                if (!string.IsNullOrEmpty(p))
                    phones.Add(p);

                i++;
            }
        }

        return phones;
    }

    private string LetterToPhone(char c)
    {
        return c switch
        {
            'a' => "AA",
            'à' => "AA",
            'â' => "AA",

            'e' => "AH",
            'é' => "EY",
            'è' => "EH",
            'ê' => "EH",
            'ë' => "EH",

            'i' => "IY",
            'î' => "IY",
            'ï' => "IY",

            'o' => "OW",
            'ô' => "OW",

            'u' => "UW",
            'ù' => "UW",
            'û' => "UW",

            'y' => "IY",

            'b' => "B",
            'c' => "K",
            'd' => "D",
            'f' => "F",
            'g' => "G",
            'j' => "ZH",
            'k' => "K",
            'l' => "L",
            'm' => "M",
            'n' => "N",
            'p' => "P",
            'q' => "K",
            'r' => "R",
            's' => "S",
            't' => "T",
            'v' => "V",
            'w' => "W",
            'x' => "S",
            'z' => "Z",

            _ => null
        };
    }
}