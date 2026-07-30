using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

[RequireComponent(typeof(VisemeMapper))]
public class VisemeShuffling : MonoBehaviour
{

    // Attribut public — visible et modifiable dans l'Inspector
    public ShuffleType actualShuffleType = ShuffleType.All;

    public enum ShuffleType
    {
        All,
        VowelsOnly,
        ConsonantsOnly,
        Test
    }

    [System.Serializable]
    public class ActiveShuffledWindow
    {
        public string Word;
        public float StartTime;
        public float EndTime;
        public float Strength = 1f;
        public ShuffleType Category = ShuffleType.All;
    }

    [Header("Deterministic Random Settings")]
    [Tooltip("Static seed to guarantee deterministic, non-chaotic shuffling.")]
    public int Seed = 91774;

    [Header("Debug Info")]
    [TextArea(2, 5)]
    [Tooltip("Registers remappings in 'SOURCE>TARGET' format (e.g. 'A_OPEN>E_WIDE U_ROUND>O_ROUND').")]
    public string LastShuffleLog = "";

    private VisemeMapper visemeMapper;
    private VisemeProfile visemeProfile;
    private Coroutine shuffleRoutine;

    // Cache to restore original profile mappings
    private Dictionary<VisemeId, string> originalAssignments = new Dictionary<VisemeId, string>();

    private void Awake()
    {
        visemeMapper = GetComponent<VisemeMapper>();
    }

    /// <summary>
    /// Initializes and caches original viseme assignments from the active VisemeProfile.
    /// </summary>
    public void Initialize(VisemeProfile profile)
    {
        visemeProfile = profile;
        CacheOriginalAssignments();
    }

    /// <summary>
    /// Cycles through shuffle types in order.
    /// Call from a button in the Inspector or from code.
    /// </summary>
    [ContextMenu("Switch Shuffle Type")]
    public void SwitchShuffleType()
    {
        int count = System.Enum.GetValues(typeof(ShuffleType)).Length;
        actualShuffleType = (ShuffleType)(((int)actualShuffleType + 1) % count);
        Debug.Log($"[VisemeShuffling] Shuffle type switched to: {actualShuffleType}");
    }
    /// <summary>
    /// Sets a specific shuffle type directly.
    /// </summary>
    public void SetShuffleType(ShuffleType type)
    {
        actualShuffleType = type;
    }

    private void CacheOriginalAssignments()
    {
        originalAssignments.Clear();
        if (visemeProfile == null || visemeProfile.visemeAssignments == null) return;

        foreach (var assignment in visemeProfile.visemeAssignments)
        {
            if (assignment != null && assignment.active)
            {
                originalAssignments[assignment.visemeId] = assignment.poseName;
            }
        }
    }

    /// <summary>
    /// Restores the original VisemeProfile mappings to the VisemeMapper.
    /// </summary>
    public void RestoreOriginalMappings()
    {
        if (visemeProfile == null || visemeProfile.visemeAssignments == null) return;

        foreach (var assignment in visemeProfile.visemeAssignments)
        {
            if (assignment != null && originalAssignments.TryGetValue(assignment.visemeId, out string originalPose))
            {
                assignment.poseName = originalPose;
            }
        }

        visemeMapper.ResolveMappings();
    }

    /// <summary>
/// Calculates exact word timing windows by matching tagged words against aligned phonemes or audio timestamps.
/// </summary>
public List<ActiveShuffledWindow> CalculateWordWindows(
    List<PolySyncTagParser.TaggedWord> taggedWords, 
    List<Phoneme> alignedPhonemes,
    TtsTimestampsJson timestamps = null)
{
    var windows = new List<ActiveShuffledWindow>();
    if (taggedWords == null || taggedWords.Count == 0) return windows;

    foreach (var taggedWord in taggedWords)
    {
        if (taggedWord.tag != "r") continue;

        string targetWord = taggedWord.content.Trim().ToLowerInvariant();
        float windowStart = -1f;
        float windowEnd = -1f;

        // Method A: Match directly using ElevenLabs Timestamps if available (Replay Mode)
        if (timestamps != null && timestamps.characters != null && timestamps.characters.Count > 0)
        {
            StringBuilder reconstructedText = new StringBuilder();
            foreach (var ch in timestamps.characters) reconstructedText.Append(ch);

            string fullAudioText = reconstructedText.ToString().ToLowerInvariant();
            int matchIndex = fullAudioText.IndexOf(targetWord);

            if (matchIndex != -1 && matchIndex < timestamps.character_start_times_seconds.Count)
            {
                int endIndex = Math.Min(matchIndex + targetWord.Length - 1, timestamps.character_end_times_seconds.Count - 1);
                
                windowStart = timestamps.character_start_times_seconds[matchIndex];
                windowEnd = timestamps.character_end_times_seconds[endIndex];
            }
        }

        // Method B: Fallback to Aligned Phoneme Timings
        if (windowStart < 0f && alignedPhonemes != null && alignedPhonemes.Count > 0)
        {
            float accumTime = 0f;
            foreach (var p in alignedPhonemes)
            {
                float pStart = accumTime;
                float pEnd = accumTime + p.duration;

                // Match phoneme word association or timestamp coverage
                if (windowStart < 0f) windowStart = pStart;
                windowEnd = pEnd;

                accumTime += p.duration;
            }
        }

        // Add window if valid timing was calculated
        if (windowStart >= 0f && windowEnd > windowStart)
        {
            windows.Add(new ActiveShuffledWindow
            {
                Word = taggedWord.content,
                StartTime = windowStart,
                EndTime = windowEnd,
                Strength = taggedWord.strength,
                Category = ShuffleType.All
            });
        }
    }

    return windows;
}

    /// <summary>
    /// Starts real-time monitoring of shuffled time windows during speech.
    /// </summary>
    public void PlayShuffledWindows(List<ActiveShuffledWindow> windows, AudioSource source = null)
    {
        if (shuffleRoutine != null) StopCoroutine(shuffleRoutine);
        shuffleRoutine = StartCoroutine(MonitorShufflingRoutine(windows, source));
    }

   private IEnumerator MonitorShufflingRoutine(List<ActiveShuffledWindow> windows, AudioSource source)
{
    if (windows == null || windows.Count == 0) yield break;

    // Wait until the AudioSource actually starts playing before starting the clock.
    // This handles both live and replay modes where Play() may be called after this coroutine starts.
    if (source != null)
    {
        float waitTimeout = 2f;
        float waited = 0f;
        while (!source.isPlaying && waited < waitTimeout)
        {
            waited += Time.deltaTime;
            yield return null;
        }
    }

    // Start the clock from the moment audio is confirmed playing.
    float startTime = Time.time;
    bool isShuffled = false;

    float maxEndTime = 0f;
    foreach (var w in windows)
        if (w.EndTime > maxEndTime) maxEndTime = w.EndTime;

    while (true)
    {
        // Always use wall clock relative to audio start — never source.time.
        // source.time can reset, stutter, or be unreliable on short clips.
        float elapsed = Time.time - startTime;

        ActiveShuffledWindow currentActive = null;
        foreach (var w in windows)
        {
            if (elapsed >= w.StartTime && elapsed <= w.EndTime)
            {
                currentActive = w;
                break;
            }
        }

        if (currentActive != null)
        {
            if (!isShuffled)
            {
                ShuffleVisemeAssignments(actualShuffleType, currentActive.Strength);
                isShuffled = true;
            }
        }
        else
        {
            if (isShuffled)
            {
                RestoreOriginalMappings();
                isShuffled = false;
            }
        }

        if (elapsed > maxEndTime + 0.2f) break;

        yield return null;
    }

    RestoreOriginalMappings();
    shuffleRoutine = null;
}

   public void ShuffleVisemeAssignments(ShuffleType type, float strength)
{
    if (visemeProfile == null || visemeProfile.visemeAssignments == null) return;

    System.Random rng = new System.Random(Seed);
    StringBuilder logBuilder = new StringBuilder();

    // Build the pool of valid shuffle targets — SIL and U_UNROUNDED are never targets.
    Dictionary<VisemeId, string> pool = new Dictionary<VisemeId, string>();
    foreach (var assignment in visemeProfile.visemeAssignments)
    {
        if (assignment == null || !assignment.active || string.IsNullOrEmpty(assignment.poseName)) continue;
        if (assignment.visemeId == VisemeId.SIL || assignment.visemeId == VisemeId.U_UNROUNDED) continue;
        pool[assignment.visemeId] = assignment.poseName;
    }

    if (pool.Count <= 1) return;

    // Test mode: force every viseme to O_ROUND to verify timing and pose application.
    if (type == ShuffleType.Test)
    {
        if (!originalAssignments.TryGetValue(VisemeId.O_ROUND, out string oRoundPose))
        {
            Debug.LogWarning("[VisemeShuffling] Test mode: O_ROUND not found in original assignments.");
            return;
        }

        foreach (var assignment in visemeProfile.visemeAssignments)
        {
            if (assignment == null || !assignment.active) continue;
            if (assignment.visemeId == VisemeId.SIL || assignment.visemeId == VisemeId.U_UNROUNDED) continue;
            assignment.poseName = oRoundPose;
            logBuilder.Append($"{assignment.visemeId}>O_ROUND ");
        }

        LastShuffleLog = logBuilder.ToString().TrimEnd();
        visemeMapper.ResolveMappings();
        return;
    }

    // Main shuffle loop — SIL and U_UNROUNDED are skipped and handled after.
    foreach (var assignment in visemeProfile.visemeAssignments)
    {
        if (assignment == null || !assignment.active) continue;

        VisemeId source = assignment.visemeId;
        if (source == VisemeId.SIL || source == VisemeId.U_UNROUNDED) continue;

        bool isCandidate = type switch
        {
            ShuffleType.VowelsOnly     => IsVowelViseme(source),
            ShuffleType.ConsonantsOnly => !IsVowelViseme(source),
            _                          => true
        };

        if (!isCandidate || rng.NextDouble() > strength) continue;

        // Targets must be in the same category (vowel↔vowel, consonant↔consonant)
        // and cannot map to themselves.
        bool sourceIsVowel = IsVowelViseme(source);
        List<KeyValuePair<VisemeId, string>> validTargets = new List<KeyValuePair<VisemeId, string>>();

        foreach (var kvp in pool)
        {
            if (kvp.Value == originalAssignments[source]) continue;
            if (IsVowelViseme(kvp.Key) != sourceIsVowel) continue;
            validTargets.Add(kvp);
        }

        if (validTargets.Count == 0) continue;

        var target = validTargets[rng.Next(validTargets.Count)];
        assignment.poseName = target.Value;
        logBuilder.Append($"{source}>{target.Key} ");
    }

    // U_UNROUNDED always mirrors U_ROUND's final result.
    string uRoundPose = null;
    foreach (var assignment in visemeProfile.visemeAssignments)
    {
        if (assignment != null && assignment.visemeId == VisemeId.U_ROUND)
        {
            uRoundPose = assignment.poseName;
            break;
        }
    }

    foreach (var assignment in visemeProfile.visemeAssignments)
    {
        if (assignment != null && assignment.visemeId == VisemeId.U_UNROUNDED)
        {
            assignment.poseName = uRoundPose;
            logBuilder.Append($"U_UNROUNDED>U_ROUND(mirror) ");
            break;
        }
    }

    LastShuffleLog = logBuilder.ToString().TrimEnd();
    visemeMapper.ResolveMappings();
}

    private bool IsVowelViseme(VisemeId viseme)
    {
        return viseme == VisemeId.A_OPEN ||
               viseme == VisemeId.E_WIDE ||
               viseme == VisemeId.O_ROUND ||
               viseme == VisemeId.U_ROUND ||
               viseme == VisemeId.U_UNROUNDED ||
               viseme == VisemeId.I_CLOSE ||
               viseme == VisemeId.Y;
    }

    private void OnDisable()
    {
        RestoreOriginalMappings();
    }
}