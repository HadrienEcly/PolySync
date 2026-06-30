// Assets/TTS/ReplayTTSProvider.cs
using System.Threading.Tasks;
using UnityEngine;
using System.IO;
using System.Collections.Generic;

public class ReplayTTSProvider : AbstractTTSProvider
{
    private void Awake() => providerName = "Replay";

    [HideInInspector]
    public override TTSProviderKind Kind => TTSProviderKind.Replay;

    [Header("Replay Settings")]
    public bool useTimestampsJson;
    public AudioClip _offlineClip;

    public override Task<TTSResult> SynthesizeAsync(string text)
    {
        string reconstructedText = "";
        
        if (_offlineClip == null)
        {
            PolySyncDebug.LogError("ReplayTTSProvider: No AudioClip assigned in the Inspector.");
            return Task.FromResult<TTSResult>(null);
        }

        TTSResult result = new TTSResult { clip = _offlineClip, text = text, timestamps = null };
        // If no timestamps found, it returns whitout timestamps
        if (!useTimestampsJson)
        {
            PolySyncDebug.Log("ReplayTTSProvider: Timestamps disabled. SyncMerger will use proportional scaling.");
            return Task.FromResult(result);
        }

        // Auto-find timestamps JSON in the Generated folder
        string generatedFolderPath = PolySyncPaths.GeneratedTTS;
        if (Directory.Exists(generatedFolderPath))
        {
            // Search all subdirectories for a file named like "tts_2026-05-22_11-16-04.json"
            string[] files = Directory.GetFiles(generatedFolderPath, _offlineClip.name + ".json", SearchOption.AllDirectories);
            
            if (files.Length > 0)
            {
                string jsonPath = files[0];
                string jsonContent = File.ReadAllText(jsonPath);
                var parsedData = JsonUtility.FromJson<ElevenLabsTimestampsJson>(jsonContent);

                if (parsedData != null && parsedData.characters != null)
                {
                    result.timestamps = new List<CharacterTimestamp>();
                    for (int i = 0; i < parsedData.characters.Count; i++)
                    {
                        char c = parsedData.characters[i].Length > 0 ? parsedData.characters[i][0] : ' ';
                        reconstructedText += c;
                        result.timestamps.Add(new CharacterTimestamp(
                            c, 
                            parsedData.character_start_times_seconds[i], 
                            parsedData.character_end_times_seconds[i]
                        ));
                    }
                    PolySyncDebug.Log($"ReplayTTSProvider: Auto-loaded {result.timestamps.Count} timestamps from {jsonPath}");
                }
            }
            else
            {
                PolySyncDebug.LogWarning($"ReplayTTSProvider: Could not find timestamps JSON for {_offlineClip.name} in {generatedFolderPath}. Audio will play without synchro.");
            }
        }
        else
        {
            PolySyncDebug.LogWarning("ReplayTTSProvider: Generated folder not found.");
        }
        PolySyncDebug.Log("Texte reconstruit : " + reconstructedText);
        result.text = reconstructedText; // Override text with reconstructed version from timestamps, if available
        return Task.FromResult(result); // Already loaded from Inspector, so no WebRequest needed!
    }
}