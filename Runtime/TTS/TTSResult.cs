using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The unified output of any TTS mode.
/// Both offline and online paths produce this before reaching the pipeline.
/// </summary>
public class TTSResult
{
    public AudioClip clip;
    public string text;
    public List<CharacterTimestamp> timestamps;

    // Optional source data for saving/replay
    public byte[] audioBytes;
    public string audioExtension = "mp3";
    public string alignmentJson;

    // Metadata
    public Language language;
    public string providerName;
    public string voiceId;
    public string modelId;
}