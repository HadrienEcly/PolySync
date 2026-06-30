#if UNITY_EDITOR
using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

public class ElevenLabsVoiceImporter : EditorWindow
{
    private const string BaseUrl = "https://api.elevenlabs.io/v2/voices";

    private string voiceType = "personal";
    private string category = "";
    private string outputFolder = PolySyncPaths.ElevenLabsVoicesAssetFolder;
    private string cachePath = PolySyncPaths.ElevenLabsCache + "/voices_cache.json";
    private string apiKeyServiceName = ApiKeyServiceNames.ElevenLabs;

    [MenuItem("Tools/PolySync/ElevenLabs Voice Importer")]
    public static void ShowWindow()
    {
        GetWindow<ElevenLabsVoiceImporter>("ElevenLabs Voices");
    }


    private void OnGUI()
    {
        EditorGUILayout.LabelField("ElevenLabs Voice Importer", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        apiKeyServiceName = EditorGUILayout.TextField("API Key Service", apiKeyServiceName);

        string resolvedApiKey = PolySyncApiKeys.GetKey(apiKeyServiceName, throwIfMissing: false);

        if (string.IsNullOrWhiteSpace(resolvedApiKey))
        {
            EditorGUILayout.HelpBox(
                $"No API key found for service '{apiKeyServiceName}'. Expected env var: POLYSYNC_{EnvVarApiKeyProvider.Normalize(apiKeyServiceName)}",
                MessageType.Warning
            );
        }
        else
        {
            EditorGUILayout.HelpBox(
                $"API key found for service '{apiKeyServiceName}'.",
                MessageType.Info
            );
        }

        EditorGUILayout.Space();

        voiceType = EditorGUILayout.TextField("Voice Type", voiceType);
        category = EditorGUILayout.TextField("Category", category);

        EditorGUILayout.HelpBox(
            "Leave Category empty to fetch all categories for the selected voice type.\n\n" +
            "Typical filters:\n" +
            "voice_type: personal, workspace, community, default, non-default, non-community, saved\n" +
            "category: cloned, professional, generated, premade",
            MessageType.Info
        );

        EditorGUILayout.Space();

        using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(resolvedApiKey)))
        {
            if (GUILayout.Button("Fetch Voices, Cache JSON, Generate ScriptableObjects"))
            {
                _ = FetchCacheAndGenerateAsync();
            }
        }
    }

    private async Task FetchCacheAndGenerateAsync()
    {
        try
        {
            string apiKey = PolySyncApiKeys.GetKey(apiKeyServiceName, throwIfMissing: true);

            string json = await FetchAllVoicesJsonAsync(apiKey, voiceType, category);

            PolySyncPaths.EnsureParentDirectory(cachePath);
            File.WriteAllText(cachePath, json);

            PolySyncDebug.Log($"Cache JSON written at: {cachePath}");
            PolySyncDebug.Log($"Cache JSON length: {json.Length}");

            GenerateVoiceAssets(json, outputFolder);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            PolySyncDebug.Log($"ElevenLabs voices imported successfully. Cache saved to: {cachePath}");
        }
        catch (Exception ex)
        {
            PolySyncDebug.LogError($"ElevenLabs import failed: {ex.Message}\n{ex}");
        }
    }

    private static async Task<string> FetchAllVoicesJsonAsync(string apiKey, string voiceType, string category)
    {
        var mergedResponse = new ElevenLabsVoicesResponse
        {
            voices = Array.Empty<ElevenLabsVoiceDto>(),
            has_more = false,
            total_count = 0,
            next_page_token = null
        };

        string nextPageToken = null;

        do
        {
            string url = BuildUrl(voiceType, category, nextPageToken);

            using var client = new HttpClient();
            client.DefaultRequestHeaders.Add("xi-api-key", apiKey);

            string json = await client.GetStringAsync(url);
            var page = JsonUtility.FromJson<ElevenLabsVoicesResponse>(json);

            if (page == null || page.voices == null)
                throw new Exception("Invalid ElevenLabs voices response.");

            mergedResponse.voices = Append(mergedResponse.voices, page.voices);
            mergedResponse.total_count = mergedResponse.voices.Length;

            nextPageToken = page.has_more ? page.next_page_token : null;

        } while (!string.IsNullOrEmpty(nextPageToken));

        return JsonUtility.ToJson(mergedResponse, true);
    }

  private static string BuildUrl(string voiceType, string category, string nextPageToken)
{
    string url = $"{BaseUrl}?page_size=100&include_total_count=true";

    if (!string.IsNullOrWhiteSpace(voiceType))
    {
        url += $"&voice_type={Uri.EscapeDataString(voiceType)}";
    }

    if (!string.IsNullOrWhiteSpace(category))
    {
        url += $"&category={Uri.EscapeDataString(category)}";
    }

    if (!string.IsNullOrEmpty(nextPageToken))
    {
        url += $"&next_page_token={Uri.EscapeDataString(nextPageToken)}";
    }

    return url;
}

    private static void GenerateVoiceAssets(string json, string outputFolder)
    {
        outputFolder = outputFolder.Replace("\\", "/").TrimEnd('/');
        EnsureAssetFolderExists(outputFolder);

        var response = JsonUtility.FromJson<ElevenLabsVoicesResponse>(json);

        if (response == null)
        {
            PolySyncDebug.LogError("Could not parse ElevenLabs JSON response.");
            return;
        }

        if (response.voices == null)
        {
            PolySyncDebug.LogError("Parsed JSON, but response.voices is null.");
            return;
        }

        PolySyncDebug.Log($"Voices parsed from cache: {response.voices.Length}");
            if (response?.voices == null)
            {
                PolySyncDebug.LogWarning("No voices found in cache.");
                return;
            }

        foreach (var voice in response.voices)
        {
            if (string.IsNullOrWhiteSpace(voice.voice_id))
                continue;

            string safeName = MakeSafeAssetName(voice.name);
            string assetPath = $"{outputFolder}/{safeName}_{voice.voice_id}.asset";

            var entry = AssetDatabase.LoadAssetAtPath<ELVoiceEntry>(assetPath);

            if (entry == null)
            {
                entry = CreateInstance<ELVoiceEntry>();
                AssetDatabase.CreateAsset(entry, assetPath);
            }

            entry.voiceName = voice.name;
            entry.voiceId = voice.voice_id;

            // Optional fields if you added them to ELVoiceEntry.
            entry.category = voice.category;
            entry.previewUrl = voice.preview_url;

            entry.lastSyncedAt = DateTime.Now.ToString("o");

            entry.language = ResolveLanguage(voice);

            EditorUtility.SetDirty(entry);
        }
    }

private static Language ResolveLanguage(ElevenLabsVoiceDto voice)
{
    // 1. Preferred: verified_languages.language
    if (voice.verified_languages != null && voice.verified_languages.Length > 0)
    {
        var first = voice.verified_languages[0];

        if (!string.IsNullOrWhiteSpace(first.language) &&
            TryResolveLanguageCode(first.language, out Language languageFromVerified))
        {
            return languageFromVerified;
        }

        if (!string.IsNullOrWhiteSpace(first.locale) &&
            TryResolveLanguageCode(first.locale, out Language languageFromLocale))
        {
            return languageFromLocale;
        }
    }

    // 2. Fallback: labels.language
    if (voice.labels != null &&
        !string.IsNullOrWhiteSpace(voice.labels.language) &&
        TryResolveLanguageCode(voice.labels.language, out Language languageFromLabel))
    {
        return languageFromLabel;
    }

    PolySyncDebug.LogWarning($"Could not resolve language for voice '{voice.name}' ({voice.voice_id}). Defaulting to English.");
    return Language.English;
}
private static bool TryResolveLanguageCode(string code, out Language language)
{
    language = default;

    if (string.IsNullOrWhiteSpace(code))
        return false;

    code = code.Trim().ToLowerInvariant();

    switch (code)
    {
        case "en":
        case "eng":
        case "en-us":
        case "en-gb":
            language = Language.English;
            return true;

        case "fr":
        case "fra":
        case "fre":
        case "fr-fr":
        case "fr-ca":
            language = Language.French;
            return true;

        case "ja":
        case "jp":
        case "jpn":
        case "ja-jp":
            language = Language.Japanese;
            return true;

        default:
            PolySyncDebug.LogWarning($"Unsupported ElevenLabs language code: '{code}'");
            return false;
    }
}

    private static void EnsureFolderExists(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder))
            return;

        string[] parts = folder.Split('/');
        string current = parts[0];

        for (int i = 1; i < parts.Length; i++)
        {
            string next = $"{current}/{parts[i]}";

            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }

            current = next;
        }
    }

    private static string MakeSafeAssetName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "UnnamedVoice";

        foreach (char c in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(c, '_');
        }

        return name.Replace(" ", "_");
    }

    private static T[] Append<T>(T[] first, T[] second)
    {
        if (first == null || first.Length == 0)
            return second ?? Array.Empty<T>();

        if (second == null || second.Length == 0)
            return first;

        var result = new T[first.Length + second.Length];
        Array.Copy(first, result, first.Length);
        Array.Copy(second, 0, result, first.Length, second.Length);
        return result;
    }
    private static void EnsureAssetFolderExists(string assetFolderPath)
{
    if (string.IsNullOrWhiteSpace(assetFolderPath))
    {
        PolySyncDebug.LogError("[ElevenLabsVoiceImporter] Asset folder path is empty.");
        return;
    }

    assetFolderPath = assetFolderPath.Replace("\\", "/").TrimEnd('/');

    if (!assetFolderPath.StartsWith("Assets"))
    {
        PolySyncDebug.LogError(
            $"[ElevenLabsVoiceImporter] Invalid asset folder path: {assetFolderPath}. " +
            "Asset paths must start with 'Assets/'."
        );
        return;
    }

    string[] parts = assetFolderPath.Split('/');
    string current = "Assets";

    for (int i = 1; i < parts.Length; i++)
    {
        string next = current + "/" + parts[i];

        if (!AssetDatabase.IsValidFolder(next))
        {
            AssetDatabase.CreateFolder(current, parts[i]);
        }

        current = next;
    }
}
}

[Serializable]
public class ElevenLabsVoicesResponse
{
    public ElevenLabsVoiceDto[] voices;
    public bool has_more;
    public int total_count;
    public string next_page_token;
}

[Serializable]
public class ElevenLabsVoiceDto
{
    public string voice_id;
    public string name;
    public string category;
    public string description;
    public string preview_url;

    public ElevenLabsVoiceLabelsDto labels;

    public ElevenLabsVerifiedLanguageDto[] verified_languages;
}

[Serializable]
public class ElevenLabsVerifiedLanguageDto
{
    public string language;
    public string model_id;
    public string accent;
    public string locale;
    public string preview_url;
}

[Serializable]
public class ElevenLabsVoiceLabelsDto
{
    public string language;
}
#endif