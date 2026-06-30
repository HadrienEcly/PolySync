using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public class CMUDictBaker : EditorWindow
{
    [MenuItem("Tools/PolySync/Bake Dictionaries/Bake All")]
    public static void BakeAllDictionaries()
    {
        BakeDictionary(
            resourceTextAssetName: "cmudict",
            outputAssetName: "CMUDict Baked",
            logName: "English CMU"
        );

        BakeDictionary(
            resourceTextAssetName: "cmudict_fr",
            outputAssetName: "CMUDictFR Baked",
            logName: "French CMU"
        );
    }

    [MenuItem("Tools/PolySync/Bake Dictionaries/Bake English CMU")]
    public static void BakeEnglishDictionary()
    {
        BakeDictionary(
            resourceTextAssetName: "cmudict",
            outputAssetName: "CMUDict Baked",
            logName: "English CMU"
        );
    }

    [MenuItem("Tools/PolySync/Bake Dictionaries/Bake French CMU")]
    public static void BakeFrenchDictionary()
    {
        BakeDictionary(
            resourceTextAssetName: "cmudict_fr",
            outputAssetName: "CMUDictFR Baked",
            logName: "French CMU"
        );
    }

    private static void BakeDictionary(string resourceTextAssetName, string outputAssetName, string logName)
    {
        TextAsset rawText = Resources.Load<TextAsset>(resourceTextAssetName);

        if (rawText == null)
        {
            PolySyncDebug.LogError($"[{logName}] Could not find '{resourceTextAssetName}' TextAsset in a Resources folder.");
            return;
        }

        CMUDictSO bakedDict = ScriptableObject.CreateInstance<CMUDictSO>();

        Dictionary<string, string> parsed = new Dictionary<string, string>();
        int duplicateCount = 0;
        int skippedCount = 0;

        using (StringReader reader = new StringReader(rawText.text))
        {
            string line;

            while ((line = reader.ReadLine()) != null)
            {
                line = line.Trim();

                if (string.IsNullOrEmpty(line))
                {
                    skippedCount++;
                    continue;
                }

                if (line.StartsWith(";;;") || line.StartsWith("#"))
                {
                    skippedCount++;
                    continue;
                }

                string[] parts = line.Split(
                    new[] { ' ', '\t' },
                    System.StringSplitOptions.RemoveEmptyEntries
                );

                if (parts.Length < 2)
                {
                    skippedCount++;
                    continue;
                }

                string word = CMUDictSO.NormalizeKey(parts[0]);

                if (string.IsNullOrEmpty(word))
                {
                    skippedCount++;
                    continue;
                }

                string phonemes = string.Join(" ", parts.Skip(1));

                // Keep the first pronunciation.
                // Example:
                // finalement      ff ii nn aa ll ee mm an
                // finalement(2)   ff ii nn aa ll ee mm an tt
                //
                // We keep "finalement", not the variant.
                if (!parsed.ContainsKey(word))
                {
                    parsed.Add(word, phonemes);
                }
                else
                {
                    duplicateCount++;
                }
            }
        }

        foreach (KeyValuePair<string, string> entry in parsed)
        {
            bakedDict.words.Add(entry.Key);
            bakedDict.phonemeStrings.Add(entry.Value);
        }

        string folderPath = PolySyncPaths.BakedDictResourcesFolder;

        if (!AssetDatabase.IsValidFolder(folderPath))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }

        string assetPath = $"{folderPath}/{outputAssetName}.asset";

        if (AssetDatabase.LoadAssetAtPath<CMUDictSO>(assetPath) != null)
        {
            AssetDatabase.DeleteAsset(assetPath);
        }

        AssetDatabase.CreateAsset(bakedDict, assetPath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        PolySyncDebug.Log(
            $"[{logName}] Baked {bakedDict.words.Count} words into {assetPath}. " +
            $"Duplicates skipped: {duplicateCount}. Lines skipped: {skippedCount}."
        );
    }
}