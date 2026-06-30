using UnityEngine;

using System.Collections.Generic;
using System.Linq;
using System.Runtime.Versioning;
using System.IO;

public class EnglishG2P : MonoBehaviour, IG2PEngine
{
    [Header("Dictionary")]
[SerializeField] private CMUDictSO bakedDict;
    private TextAsset cmuDictAsset;

    // Keep lexicon as a fallback if the baked asset is not present
    private Dictionary<string, string[]> lexicon;

    [Header("Duration Settings")]
    public float defaultSpeed = 1f;
    public float defaultVowelDuration = 0.13f;
    public float defaultStopConsonantDuration = 0.06f;
    public float defaultFricativeDuration = 0.08f;
    public float defaultNasalDuration = 0.08f;
    public float defaultOtherDuration = 0.07f;


    private void Awake()
    {
        LoadDictionary();

    }

    public PhonemeQueue ConvertToPhonemes(string text, List<CharacterTimestamp> timestamps = null)
{
    // Utilise ta classe PhonemeQueue
    PhonemeQueue queue = new PhonemeQueue();
    string[] words = Tokenize(text);

    foreach (string word in words)
    {
        if (string.IsNullOrWhiteSpace(word))
            continue;

        int oldCount = queue.Count;
        string lower = word.ToLowerInvariant();

        if (bakedDict != null && bakedDict.TryGetPhonemes(lower, out string[] phonemes))
        {
            foreach (string phoneme in phonemes)
            {
                queue.Enqueue(new Phoneme
                {
                    arpabet   = StripStress(phoneme),
                    duration  = GetDefaultDuration(phoneme),
                    amplitude = 1f
                });
            }
        }
        else if (lexicon != null && lexicon.TryGetValue(lower, out phonemes))
        {
            foreach (string phoneme in phonemes)
            {
                queue.Enqueue(new Phoneme
                {
                    arpabet   = StripStress(phoneme),
                    duration  = GetDefaultDuration(phoneme),
                    amplitude = 1f
                });
            }
        }
        else
        {
            // Fallback letter-by-letter (very rough, but better than nothing)
            foreach (char letter in lower)
            {
                string phoneme = LetterToPhoneme(letter);
                if (!string.IsNullOrEmpty(phoneme))
                {
                    queue.Enqueue(new Phoneme
                    {
                        arpabet   = phoneme,
                        duration  = GetDefaultDuration(phoneme),
                        amplitude = 1f
                    });
                }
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

    PolySyncDebug.LogError("[EnglishG2P] No CMUDictSO assigned. Check the PolySync prefab.");
}

    private string[] Tokenize(string text)
    {
        char[] separators = { ' ', '\t', '\n', '\r', '.', ',', ';', '!', '?', ':', '(', ')', '"', '\'' };
        return text.Split(separators, System.StringSplitOptions.RemoveEmptyEntries);
    }

    private string StripStress(string phoneme)
    {
        return new string(phoneme.Where(c => !char.IsDigit(c)).ToArray());
    }

   private float GetDefaultDuration(string phoneme)
    {
        string p = StripStress(phoneme);

        if (IsVowel(p)) return defaultVowelDuration;
        if (IsStopConsonant(p)) return defaultStopConsonantDuration;
        if (IsFricative(p)) return defaultFricativeDuration;
        if (IsNasal(p)) return defaultNasalDuration;

        return defaultOtherDuration;
    }

    private bool IsVowel(string p)
    {
        return p is "AA" or "AE" or "AH" or "AO" or "AW" or "AY" or "EH" or "ER" or "EY" or "IH" or "IY" or "OW" or "OY" or "UH" or "UW";
    }

    private bool IsStopConsonant(string p)
    {
        return p is "P" or "B" or "T" or "D" or "K" or "G";
    }

    private bool IsFricative(string p)
    {
        return p is "F" or "V" or "TH" or "DH" or "S" or "Z" or "SH" or "ZH" or "HH";
    }

    private bool IsNasal(string p)
    {
        return p is "M" or "N" or "NG";
    }

    private string LetterToPhoneme(char letter)
    {
        return letter switch
        {
            'a' => "EY",
            'b' => "B",
            'c' => "K",
            'd' => "D",
            'e' => "IY",
            'f' => "F",
            'g' => "G",
            'h' => "HH",
            'i' => "AY",
            'j' => "JH",
            'k' => "K",
            'l' => "L",
            'm' => "M",
            'n' => "N",
            'o' => "OW",
            'p' => "P",
            'q' => "K",
            'r' => "R",
            's' => "S",
            't' => "T",
            'u' => "UW",
            'v' => "V",
            'w' => "W",
            'x' => "K",
            'y' => "Y",
            'z' => "Z",
            _ => null
        };
    }
}

//