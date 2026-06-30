using UnityEngine;

[CreateAssetMenu(fileName = "ELVoiceEntry", menuName = "LipSync/ElevenLabs Voice Entry", order = 1)]
public class ELVoiceEntry : ScriptableObject
{
    [Header("Voice Settings")]

    [Tooltip("Display name shown in the Inspector.")]
    public string voiceName;

    [Tooltip("ElevenLabs voice ID from dashboard.")]
    public string voiceId;

    [Tooltip("Primary language this voice is trained for.")]
    public Language language;

    [Tooltip("ElevenLabs voice category: cloned, generated, premade, professional.")]
    public string category;

    [Tooltip("Preview URL returned by ElevenLabs, if available.")]
    public string previewUrl;


    [Header("Sync Info")]
    public string lastSyncedAt;

}