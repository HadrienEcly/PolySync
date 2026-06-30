using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "CMUDict Baked", menuName = "LipSync/Baked CMU Dictionary")]
public class CMUDictSO : ScriptableObject
{
    public List<string> words = new List<string>();
    public List<string> phonemeStrings = new List<string>();

    private Dictionary<string, string[]> runtimeLexicon;

    public void Initialize()
    {
        if (runtimeLexicon != null)
            return;

        runtimeLexicon = new Dictionary<string, string[]>(words.Count);

        for (int i = 0; i < words.Count; i++)
        {
            if (i >= phonemeStrings.Count)
                break;

            string key = NormalizeKey(words[i]);

            if (string.IsNullOrEmpty(key))
                continue;

            if (!runtimeLexicon.ContainsKey(key))
                runtimeLexicon.Add(key, phonemeStrings[i].Split(' '));
        }
    }

    public bool TryGetPhonemes(string word, out string[] phonemes)
    {
        if (runtimeLexicon == null)
            Initialize();

        string key = NormalizeKey(word);
        return runtimeLexicon.TryGetValue(key, out phonemes);
    }

    public static string NormalizeKey(string word)
    {
        if (string.IsNullOrWhiteSpace(word))
            return string.Empty;

        string key = word.Trim().ToLowerInvariant();

        key = key.Replace("’", "'");

        // CMU-style variants:
        // finalement(2) -> finalement
        int variantIndex = key.IndexOf('(');
        if (variantIndex >= 0)
            key = key.Substring(0, variantIndex);

        return key;
    }
}