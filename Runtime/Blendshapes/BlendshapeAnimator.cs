using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

[RequireComponent(typeof(VisemeMapper))]
public class BlendShapeAnimator : MonoBehaviour
{

     [Header("Information")]
     [TextArea(3, 6)]
        [SerializeField]
        private string note =
            "Groups all animation settings that differ per language. One profile is created per language in the Inspector. Hover over each field for more information.";
    // ─────────────────────────────────────────────────────────────────────────
    // Language profile: groups all animation settings that differ per language.
    // One profile is created per language in the Inspector.
    // ─────────────────────────────────────────────────────────────────────────



        [System.Serializable]
       
    public class LanguageProfile
    {
        [Tooltip("Language this profile applies to.")]
        public Language language = Language.English;
        [Header("Global Smoothing parameters")]

        [Tooltip("Global multiplier on all phoneme amplitudes. Reduce for Japanese (0.65), keep at 1.0 for English.")]
        [Range(0.1f, 1.5f)]
        public float globalAmplitude = 1.0f;

        [Tooltip("Fraction of each phoneme duration spent holding its peak pose.")]
        [Range(0f, 1f)]
        public float coArticulationThreshold = 0.65f;

        [Tooltip("How quickly the face follows the target pose.")]
        [Range(1f, 30f)]
        public float followSpeed = 15f;

        [Tooltip("Multiplier used when a blendshape decreases toward zero or a lower target. Lower = smoother release, less snapping.")]
        [Range(0.05f, 1f)]
        public float releaseSpeedMultiplier = 0.90f;

        [Tooltip("Follow speed used during silence.")]
        [Range(1f, 30f)]
        public float silenceFollowSpeed = 3f;

        [Tooltip("During silence, how much the previous pose is retained. 0 = full neutral, 1 = hold completely.")]
        [Range(0f, 1f)]
        public float silenceRetention = 0.3f;

        [Header("Speech Rate Adaptation")]
        [Tooltip("Phonemes/second below which all visemes are shown fully.")]

        public bool adaptToSpeechRate = true;
        public float slowSpeechThreshold = 8f;

        [Tooltip("Phonemes/second above which merging and consonant suppression activate.")]
        public float fastSpeechThreshold = 18f;

        [Tooltip("Minimum phoneme duration in seconds below this threshold at slow rate. Shorter phonemes are merged.")]
        public float mergeThresholdSlow = 0.02f;

        [Tooltip("Minimum phoneme duration in seconds at fast rate.")]
        public float mergeThresholdFast = 0.04f;

        [Tooltip("Consonant amplitude multiplier at fast speech rate. 1.0 = no suppression.")]
        [Range(0f, 1f)]
        public float consonantWeightFast = 0.35f;

        [Header("High Priority Visemes")]
        public bool enableVisemePriority = true;

        [Tooltip("Forces B/M/P to last long enough visually, even after speech-rate preprocessing.")]
        public bool protectBMPVisualDuration = true;

        [Tooltip("Minimum visual duration for B/M/P closures, in seconds.")]
        [Range(0.02f, 0.12f)]
        public float bmpMinimumVisualDuration = 0.055f;

        [Tooltip("Minimum duration left on neighboring phonemes when borrowing time for B/M/P.")]
        [Range(0f, 0.05f)]
        public float bmpDonorMinimumDuration = 0.015f;

        [Tooltip("Multiplier for M/B/P final blendshape values.")]
        [Range(1f, 4f)]
        public float bilabialAmplitudeMultiplier = 1f;

        [Tooltip("Minimum normalized amplitude used before tuple.weight for M/B/P.")]
        [Range(0f, 1f)]
        public float bilabialMinimumAmplitude = 1.0f;

        [Tooltip("Follow speed multiplier for M/B/P closures.")]
        [Range(1f, 5f)]
        public float bilabialFollowMultiplier = 1f;

        [Tooltip("Follow speed multiplier for F/V contact visemes.")]
        [Range(1f, 4f)]
        public float contactFollowMultiplier = 1f;

        [Tooltip("Follow speed multiplier for W/OW/UW rounded visemes.")]
        [Range(1f, 4f)]
        public float roundFollowMultiplier = 1f;

        [Tooltip("Follow speed multiplier for open vowels.")]
        [Range(1f, 4f)]
        public float openVowelFollowMultiplier = 1f;

        [Tooltip("Final amplitude multiplier for F/V.")]
        [Range(1f, 3f)]
        public float contactAmplitudeMultiplier = 1f;

        [Tooltip("Final amplitude multiplier for W/OW/UW.")]
        [Range(1f, 3f)]
        public float roundAmplitudeMultiplier = 1f;

        [Tooltip("Final amplitude multiplier for AA/AE/AH/AO.")]
        [Range(1f, 3f)]
        public float openVowelAmplitudeMultiplier = 1f;

        // long phoneme
        [Header("Long Phoneme Visual Decay")]
        public bool decayLongPhonemes = true;

        [Tooltip("If a phoneme is longer than this, it can visually relax before its real duration ends.")]
        [Range(0.15f, 1.2f)]
        public float longPhonemeThreshold = 0.35f;

        [Tooltip("Maximum time a long phoneme keeps its full target pose.")]
        [Range(0.08f, 0.6f)]
        public float maxLongPhonemeHold = 0.22f;

        [Tooltip("How much of the long phoneme pose remains during the relaxation part.")]
        [Range(0f, 1f)]
        public float longPhonemeRelaxRetention = 0.20f;

        [Tooltip("How early the next phoneme may be visually anticipated after a long phoneme.")]
        [Range(0.02f, 0.3f)]
        public float longPhonemeNextAnticipation = 0.08f;
        public float highPriorityHoldFraction = 0.88f;
        [Tooltip("Follow speed used during long phoneme visual relaxation.")]
        [Range(1f, 30f)]
        public float longPhonemeRelaxFollowSpeed = 8f;

        
        public float GetMergeThreshold(float phonemesPerSecond)
        {
        float t = Mathf.InverseLerp(slowSpeechThreshold, fastSpeechThreshold, phonemesPerSecond);
        return Mathf.Lerp(mergeThresholdSlow, mergeThresholdFast, t);
        }
        public float GetConsonantWeight(float phonemesPerSecond)
        {
        float t = Mathf.InverseLerp(slowSpeechThreshold, fastSpeechThreshold, phonemesPerSecond);
        return Mathf.Lerp(1f, consonantWeightFast, t);
        }
    

    }

    // ─────────────────────────────────────────────────────────────────────────
    // Inspector fields
    // ─────────────────────────────────────────────────────────────────────────


    private VisemeMapper visemeMapper;

    private Language currentLanguage = Language.English;

    [Header("Language Profiles")]
    [Tooltip("Add one profile per language. The animator picks the profile whose language matches the active G2P engine.")]
    [SerializeField] private List<LanguageProfile> languageProfiles = new List<LanguageProfile>
    {
        new LanguageProfile
        {
            language               = Language.English,
            globalAmplitude        = 0.7f,
            coArticulationThreshold = 0.65f,
        },
        new LanguageProfile
        {
            language               = Language.Japanese,
            globalAmplitude        = 0.60f,
            coArticulationThreshold = 0.75f,
        },
        new LanguageProfile
        {
            language               = Language.French,
            globalAmplitude        = 0.9f,
            coArticulationThreshold = 0.65f,
        }
    };

    [Header("Overshoot")]
    [Tooltip("Adds a subtle overshoot on top of the base smoothing. 0 = no overshoot, 0.3 = noticeable organic bounce.")]
    [Range(0f, 0.5f)]
    [SerializeField] private float overshootStrength = 0.15f;

    [Header("Jitter")]
    [Tooltip("Master switch for the organic jitter layer.")]
    [SerializeField] private bool enableJitter = true;

    [Tooltip("Maximum weight added by the jitter on top of the animated pose.")]
    [Range(0f, 0.1f)]
    [SerializeField] private float jitterAmplitude = 0.02f;

    [Tooltip("How fast the jitter noise scrolls.")]
    [Range(0.1f, 5f)]
    [SerializeField] private float jitterFrequency = 1.4f;

    [Tooltip("Scales jitter by the current blendshape weight. At 1.0, shapes near zero produce no jitter.")]
    [Range(0f, 1f)]
    [SerializeField] private float jitterWeightInfluence = 0.8f;

    [Tooltip("Jitter is reduced during silence by this multiplier.")]
    [Range(0f, 1f)]
    [SerializeField] private float jitterSilenceMultiplier = 0.2f;

    [Header("Runtime Amplitude")]
    [Tooltip("Runtime multiplier injected by AvatarPipeline. 1 = default profile amplitude.")]
    [SerializeField, Range(0f, 2f)] private float runtimeAmplitudeMultiplier = 1f;

    [Header("Debug")]
    public bool logPhonemeQueue = false;
    public bool logSpeechRate = false;
    [SerializeField] private float lastGlobalRatePhPerSec;
    [SerializeField] private int   lastPhonemeCountBeforeProcess;
    [SerializeField] private int   lastPhonemeCountAfterProcess;


    // ─────────────────────────────────────────────────────────────────────────
    // Private state
    // ─────────────────────────────────────────────────────────────────────────

    // The active language profile, resolved each time SetLanguage() is called.
    private LanguageProfile activeProfile;

    private Coroutine animationCoroutine;

    // Where the face WANTS to go. Updated instantly by the coroutine.
// Track blendshapes by an ID composed of their Mesh Hash + Blendshape Index
   
    // Track blendshapes by an ID composed of their Mesh Hash + Blendshape Index
    private Dictionary<int, float> targetFaceState = new Dictionary<int, float>();
    private Dictionary<int, float> currentFaceState = new Dictionary<int, float>();

    // Cache to retrieve the correct mesh and original index for applying weights
    private Dictionary<int, (SkinnedMeshRenderer mesh, int index)> indexToMeshCache = new Dictionary<int, (SkinnedMeshRenderer, int)>();
    
    // We keep track of the current current arpabet playing for transforms natively evaluated inside VisemeMapper
    private Dictionary<string, float> currentArpabetState = new Dictionary<string, float>();
    private Dictionary<string, float> targetArpabetState = new Dictionary<string, float>();

    private HashSet<int> everTouchedIndices = new HashSet<int>();
    private Dictionary<int, float> jitterSeeds = new Dictionary<int, float>();

    private bool currentlyInSilence = false;
    private bool currentlyInLongPhonemeDecay = false;
    private string activeTargetArpabet = "SIL";
    private readonly HashSet<int> allIndicesCache = new HashSet<int>();
    private readonly HashSet<string> allArpabetCache = new HashSet<string>();

    private float animationStartTime = -1f;
    private float audioStartRealTime = -1f;
    private float anticipationDelay = 0f;
    private bool useAnticipation = false;

    // ─────────────────────────────────────────────────────────────────────────
    // Unity lifecycle
    // ─────────────────────────────────────────────────────────────────────────

    private void Start()
    { 
        //little useless trick to make the note field not pop warning logs of not being used
        note = ""+note;

        if (visemeMapper == null)
            visemeMapper = GetComponent<VisemeMapper>();

        // Apply the default language set in the Inspector.
        SetLanguage(currentLanguage);
    }
    private void Update()
    {
        if (visemeMapper == null)
            return;

        AdvanceSmoothingTowardTarget();
        CommitFaceState();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Public API
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Called by AvatarPipeline when the active G2P engine changes.
    /// Finds and activates the matching LanguageProfile.
    /// Falls back to the first profile in the list if no match is found.
    /// </summary>
    /// <summary>
    /// Called by AvatarPipeline when the active G2P engine changes.
    /// Finds and activates the matching LanguageProfile.
    /// </summary>
    public void SetLanguage(Language language)
    {
        currentLanguage = language;
        activeProfile = FindProfile(language);

        if (activeProfile == null)
        {
            PolySyncDebug.LogWarning($"BlendShapeAnimator: No profile found for language '{language}'. Using first available profile.");
            activeProfile = languageProfiles.Count > 0 ? languageProfiles[0] : new LanguageProfile();
        }

        PolySyncDebug.Log($"BlendShapeAnimator: Switched to language profile '{activeProfile.language}'.");
    }


    /// <summary>
    /// Stops any in-progress animation and starts playing a new phoneme sequence.
    /// </summary>
    // Add the AudioSource parameter (default null for your no-audio mode)
   public void PlayQueue(IReadOnlyList<Phoneme> phonemes, Language language, AudioSource syncSource = null)
{
    if (visemeMapper == null) { PolySyncDebug.LogError("VisemeMapper not assigned."); return; }
    
    SetLanguage(language);
    if (animationCoroutine != null) StopCoroutine(animationCoroutine);
    
    List<Phoneme> processed;

    if (activeProfile.adaptToSpeechRate) {
        processed = PreprocessForSpeechRate(phonemes);
    }
    else {
        processed = new List<Phoneme>(phonemes);
    }

    // IMPORTANT:
    // Speech rate may leave B/M/P too short to be visible.
    // This protects them AFTER preprocessing, while preserving the total duration.
    ProtectBMPVisualDurations(processed);

    foreach(var p in processed)
    {
        if (logPhonemeQueue)
        {
            PolySyncDebug.Log($"Phoneme: {p.arpabet}, Duration: {p.duration:0.000}s, Amplitude: {p.amplitude:0.00}");
        }
    }
    // Enregistre le début réel de l’animation
    animationStartTime = Time.time;
    
    if (useAnticipation && syncSource != null && syncSource.clip != null)
    {
        audioStartRealTime = animationStartTime + anticipationDelay;
    }
    else
    {
        audioStartRealTime = -1f;
        if (syncSource != null && syncSource.clip != null)
            syncSource.Play();
    }
    
    animationCoroutine = StartCoroutine(SchedulePhonemeTargetsAdvanced(processed, syncSource));
}

    /// <summary>
    /// Stops animation and lets the face drift to neutral via normal smoothing.
    /// </summary>
    public void Stop()
    {
        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
            animationCoroutine = null;
        }

        targetFaceState.Clear();
        currentlyInSilence = false;
    }

    /// Overload to allow passing audio delay for anticipation
    public void PlayQueue(IReadOnlyList<Phoneme> phonemes, Language language, AudioSource syncSource, float audioDelay)
    {
        anticipationDelay = audioDelay;
        useAnticipation = audioDelay > 0 && syncSource != null;
        PlayQueue(phonemes, language, syncSource);
    }
    

    // ─────────────────────────────────────────────────────────────────────────
    // Coroutine — scheduling only, no direct mesh writes
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// coroutine avec anticipation et synchronisation plus précise
    /// </summary>
    private IEnumerator SchedulePhonemeTargetsAdvanced(IReadOnlyList<Phoneme> phonemes, AudioSource audioSource)
{
    if (phonemes == null || phonemes.Count == 0) yield break;

    targetFaceState.Clear();
    targetArpabetState.Clear();
    currentlyInSilence = false;

    float expectedRealTime = animationStartTime;
    bool audioStarted = !useAnticipation;

    for (int i = 0; i < phonemes.Count; i++)
    {
        Phoneme current = phonemes[i];
        currentlyInSilence = PhoneToVisemeNormalizer.IsSilence(current.arpabet);

        SetTargetFromPhoneme(current);

        float phonemeStartRealTime = expectedRealTime;
        float phonemeEndRealTime = phonemeStartRealTime + current.duration;

        bool useLongDecay = ShouldDecayLongPhoneme(current);

        if (!useLongDecay)
        {
            float holdDuration = current.duration * GetHoldFraction(current.arpabet);
            float holdEndRealTime = phonemeStartRealTime + holdDuration;

            while (Time.time < holdEndRealTime)
            {
                TryStartAnticipatedAudio(audioSource, ref audioStarted);
                yield return null;
            }

            if (i + 1 < phonemes.Count)
            {
                currentlyInSilence = PhoneToVisemeNormalizer.IsSilence(phonemes[i + 1].arpabet);
                SetTargetFromPhoneme(phonemes[i + 1]);
            }

            while (Time.time < phonemeEndRealTime)
            {
                TryStartAnticipatedAudio(audioSource, ref audioStarted);
                yield return null;
            }
        }
        else
        {
            float normalHoldDuration = current.duration * GetHoldFraction(current.arpabet);

            float holdDuration = Mathf.Min(
                normalHoldDuration,
                activeProfile.maxLongPhonemeHold
            );

            float anticipationDuration = 0f;

            if (i + 1 < phonemes.Count)
            {
                anticipationDuration = Mathf.Min(
                    activeProfile.longPhonemeNextAnticipation,
                    Mathf.Max(0f, current.duration - holdDuration)
                );
            }

            float holdEndRealTime = phonemeStartRealTime + holdDuration;
            float anticipationStartRealTime = phonemeEndRealTime - anticipationDuration;

            // 1. Hold the actual phoneme briefly.
            while (Time.time < holdEndRealTime)
            {
                TryStartAnticipatedAudio(audioSource, ref audioStarted);
                yield return null;
            }

            // 2. Relax during the long tail.
            SetLongPhonemeRelaxTarget();

            while (Time.time < anticipationStartRealTime)
            {
                TryStartAnticipatedAudio(audioSource, ref audioStarted);
                yield return null;
            }

            // 3. Only anticipate the next phoneme near the end.
            if (i + 1 < phonemes.Count)
            {
                currentlyInSilence = PhoneToVisemeNormalizer.IsSilence(phonemes[i + 1].arpabet);
                SetTargetFromPhoneme(phonemes[i + 1]);
            }

            while (Time.time < phonemeEndRealTime)
            {
                TryStartAnticipatedAudio(audioSource, ref audioStarted);
                yield return null;
            }
        }

        expectedRealTime = phonemeEndRealTime;
    }

    targetFaceState.Clear();
    targetArpabetState.Clear();
    currentlyInSilence = false;
    animationCoroutine = null;
    useAnticipation = false;
    animationStartTime = -1f;
    audioStartRealTime = -1f;
}
    // ─────────────────────────────────────────────────────────────────────────
    // Speed regulation — runs inside the Coroutine before scheduling targets
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Adjusts phoneme durations and amplitudes based on local speech rate to improve animation at extreme speeds.
    /// </summary>
    private List<Phoneme> PreprocessForSpeechRate(IReadOnlyList<Phoneme> phonemes)
    {
    if (phonemes == null || phonemes.Count == 0)
        return new List<Phoneme>();

    // Make a working copy that we can safely modify
    List<Phoneme> working = new List<Phoneme>(phonemes.Count);
    for (int i = 0; i < phonemes.Count; i++)
        working.Add(new Phoneme(phonemes[i])); // assumes Phoneme has a copy constructor or is a struct
    
    int windowRadius = 3;
    var result = new List<Phoneme>(working.Count);
    
    for (int i = 0; i < working.Count; i++)
    {
        Phoneme current = working[i];
        
        // Compute local rate using the current (unmodified) durations of the working copy
        int start = Mathf.Max(0, i - windowRadius);
        int end = Mathf.Min(working.Count - 1, i + windowRadius);
        float windowDuration = 0f;
        int windowCount = 0;
        for (int w = start; w <= end; w++)
        {
            windowDuration += working[w].duration;
            windowCount++;
        }
        float localRate = windowDuration > 0f ? windowCount / windowDuration : 0f;

        if (logSpeechRate)
        {
            PolySyncDebug.Log($"Local rate for phoneme {i}: {localRate}");
        }

        float mergeThreshold = activeProfile.GetMergeThreshold(localRate);
        float consonantWeight = activeProfile.GetConsonantWeight(localRate);
        
        // Merge short phonemes (except SIL) into the next one
       if (current.duration < mergeThreshold &&
            !PhoneToVisemeNormalizer.IsSilence(current.arpabet) &&
            !IsSpeechRateProtectedViseme(current.arpabet) &&
            i + 1 < working.Count)
        {
            working[i + 1].duration += current.duration;
            continue;
}
        
        // Apply consonant suppression
        Phoneme processed = current;
        if (consonantWeight < 1f &&
            IsConsonant(current.arpabet) &&
            !IsSpeechRateProtectedViseme(current.arpabet))
        {
            processed = new Phoneme(
                current.arpabet,
                current.duration,
                current.amplitude * consonantWeight
            );
        }
        result.Add(processed);
    }
    
    // Ensure the total duration of the result matches the original total duration
    // (already preserved by merging)
    
    // Debug stats
    float totalDuration = 0f;
    foreach (var p in phonemes) totalDuration += p.duration;
    lastGlobalRatePhPerSec = totalDuration > 0f ? phonemes.Count / totalDuration : 0f;
    lastPhonemeCountBeforeProcess = phonemes.Count;
    lastPhonemeCountAfterProcess = result.Count;
    
    return result;
}
private void ProtectBMPVisualDurations(List<Phoneme> phonemes)
{
    if (phonemes == null || phonemes.Count == 0)
        return;

    if (activeProfile == null || !activeProfile.protectBMPVisualDuration)
        return;

    for (int i = 0; i < phonemes.Count; i++)
    {
        Phoneme current = phonemes[i];

        if (!IsBilabialClosure(current.arpabet))
            continue;

        if (current.duration >= activeProfile.bmpMinimumVisualDuration)
            continue;

        float missing = activeProfile.bmpMinimumVisualDuration - current.duration;
        float borrowed = 0f;

        // Prefer borrowing from the previous phoneme:
        // this makes the lip closure start slightly earlier, which looks natural for B/M/P.
        borrowed += BorrowDurationFromNeighbor(phonemes, i - 1, missing - borrowed);

        // If previous was not enough, borrow from the next phoneme.
        borrowed += BorrowDurationFromNeighbor(phonemes, i + 1, missing - borrowed);

        if (borrowed > 0f)
        {
            current.duration += borrowed;
            phonemes[i] = current;

            if (logSpeechRate)
            {
                PolySyncDebug.Log(
                    $"Protected BMP '{current.arpabet}' at index {i}: " +
                    $"duration extended by {borrowed:0.000}s to {current.duration:0.000}s"
                );
            }
        }
    }
}

private float BorrowDurationFromNeighbor(List<Phoneme> phonemes, int donorIndex, float requested)
{
    if (requested <= 0f)
        return 0f;

    if (donorIndex < 0 || donorIndex >= phonemes.Count)
        return 0f;

    Phoneme donor = phonemes[donorIndex];

    // Never steal time from another B/M/P.
    if (IsBilabialClosure(donor.arpabet))
        return 0f;

    float minimumLeft = activeProfile != null ? activeProfile.bmpDonorMinimumDuration : 0.015f;
    float available = donor.duration - minimumLeft;

    if (available <= 0f)
        return 0f;

    float borrowed = Mathf.Min(requested, available);

    donor.duration -= borrowed;
    phonemes[donorIndex] = donor;

    return borrowed;
}
private bool IsConsonant(string phoneCode)
{
    return PhoneToVisemeNormalizer.IsLikelyConsonant(phoneCode);
}

    // ─────────────────────────────────────────────────────────────────────────
    // Target computation
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Resolves a phoneme into a set of blendshape index → weight entries
    /// and writes them into targetFaceState.
    /// For SIL, the target is the current face state scaled down by silenceRetention,
    /// preserving a ghost of the previous pose rather than snapping to neutral.
    /// globalAmplitude from the active profile scales all non-SIL weights.
    /// </summary>
    
    private void SetTargetFromPhoneme(Phoneme phoneme)
    {
        bool isSilence = PhoneToVisemeNormalizer.IsSilence(phoneme.arpabet);

        if (isSilence)
        {
            currentlyInLongPhonemeDecay = false;
            activeTargetArpabet = "SIL";

            targetFaceState.Clear();
            targetArpabetState.Clear();

            foreach (var kvp in currentFaceState)
            {
                float retained = kvp.Value * activeProfile.silenceRetention;
                if (retained > 0.0001f)
                    targetFaceState[kvp.Key] = retained;
            }

            foreach (var kvp in currentArpabetState)
            {
                float retained = kvp.Value * activeProfile.silenceRetention;
                if (retained > 0.0001f)
                    targetArpabetState[kvp.Key] = retained;
            }

            return;
        }
        currentlyInLongPhonemeDecay = false;
        activeTargetArpabet = phoneme.arpabet;

        targetFaceState.Clear();
        targetArpabetState.Clear();

        var resolved = visemeMapper.GetResolvedTargets(phoneme.arpabet);
        if (resolved == null)
            return;

        float amp = phoneme.amplitude;
        amp = Mathf.Clamp01(amp * activeProfile.globalAmplitude * runtimeAmplitudeMultiplier);

        float arpabetWeight = ApplyArpabetVisualPriority(phoneme.arpabet, amp);
        targetArpabetState[phoneme.arpabet] = Mathf.Clamp01(arpabetWeight);

        foreach (var tuple in resolved.blendShapes)
        {
            int uniqueId = tuple.mesh.GetInstanceID() ^ tuple.index;
            indexToMeshCache[uniqueId] = (tuple.mesh, tuple.index);

            float final = tuple.weight * amp;

            // Visual priority happens here: after global amp and tuple.weight.
            final = ApplyFinalVisemePriority(phoneme.arpabet, tuple.weight, amp, final);

            final = Mathf.Clamp01(final);

            if (final > 0.0001f)
                targetFaceState[uniqueId] = final;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Smoothing — runs every frame in Update
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Moves every active blendshape index toward its target using exponential lerp
    /// with a velocity-based overshoot layer for organic feel.
    /// followSpeed and silenceFollowSpeed come from the active language profile.
    /// </summary>
    // Add this as a class-level field to avoid per-frame allocation

private void AdvanceSmoothingTowardTarget()
{
    if (activeProfile == null)
        return;

    float attackSpeed;

    if (currentlyInLongPhonemeDecay)
    {
        attackSpeed = activeProfile.longPhonemeRelaxFollowSpeed;
    }
    else if (currentlyInSilence)
    {
        attackSpeed = activeProfile.silenceFollowSpeed;
    }
    else
    {
        attackSpeed = activeProfile.followSpeed * GetVisemeFollowMultiplier(activeTargetArpabet);
    }

    float releaseSpeed = currentlyInLongPhonemeDecay
        ? activeProfile.longPhonemeRelaxFollowSpeed
        : activeProfile.followSpeed * activeProfile.releaseSpeedMultiplier;


    float dt = Time.deltaTime;

    // Advance Blendshapes
    allIndicesCache.Clear();
    foreach (int idx in currentFaceState.Keys) allIndicesCache.Add(idx);
    foreach (int idx in targetFaceState.Keys) allIndicesCache.Add(idx);

    foreach (int idx in allIndicesCache)
    {
        currentFaceState.TryGetValue(idx, out float current);
        targetFaceState.TryGetValue(idx, out float target);

        bool isAttack = target > current;
        float speed = isAttack ? attackSpeed : releaseSpeed;
        float expFactor = 1f - Mathf.Exp(-speed * dt);

        float smoothed = Mathf.Lerp(current, target, expFactor);
        float next = smoothed;

        // Overshoot only on attack.
        // Overshoot on release makes mouth shapes disappear in a snappy/bouncy way.
        if (isAttack && overshootStrength > 0f)
        {
            float velocity = smoothed - current;
            next = smoothed + velocity * overshootStrength;
        }

        next = Mathf.Clamp01(next);

        if (next > 0.0001f)
            currentFaceState[idx] = next;
        else
            currentFaceState.Remove(idx);
    }

    // Advance ARPAbet weights
    allArpabetCache.Clear();
    foreach (string arp in currentArpabetState.Keys) allArpabetCache.Add(arp);
    foreach (string arp in targetArpabetState.Keys) allArpabetCache.Add(arp);

    foreach (string arp in allArpabetCache)
    {
        currentArpabetState.TryGetValue(arp, out float current);
        targetArpabetState.TryGetValue(arp, out float target);

        bool isAttack = target > current;
        float speed = isAttack ? attackSpeed : releaseSpeed;
        float expFactor = 1f - Mathf.Exp(-speed * dt);

        float smoothed = Mathf.Lerp(current, target, expFactor);
        float next = smoothed;

        if (isAttack && overshootStrength > 0f)
        {
            float velocity = smoothed - current;
            next = smoothed + velocity * overshootStrength;
        }

        next = Mathf.Clamp01(next);

        if (next > 0.0001f)
            currentArpabetState[arp] = next;
        else
            currentArpabetState.Remove(arp);
    }
}

    // ─────────────────────────────────────────────────────────────────────────
    // Commit — writes to the SkinnedMeshRenderer every frame
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Writes currentFaceState to the mesh via VisemeMapper, adding Perlin jitter.
    /// Zeros all previously touched indices first to prevent ghost weights from
    /// stale phonemes persisting on the mesh.
    /// </summary>
   private void CommitFaceState()
    {
        foreach (var kvp in currentFaceState) everTouchedIndices.Add(kvp.Key);
        
        // Zero all touched indices
        foreach (int uniqueId in everTouchedIndices) {
            if (indexToMeshCache.TryGetValue(uniqueId, out var data)) {
                visemeMapper.SetWeight(data.index, 0f, data.mesh);
            }
        }

        float time = Time.time;
        float silenceMult = currentlyInSilence ? jitterSilenceMultiplier : 1f;

        // Apply new values with jitter
        foreach (var kvp in currentFaceState)
        {
            float baseWeight = kvp.Value;
            float jitter = 0f;

            if (enableJitter && jitterAmplitude > 0f)
            {
                if (!jitterSeeds.TryGetValue(kvp.Key, out float seed)) {
                    seed = Random.Range(0f, 100f);
                    jitterSeeds[kvp.Key] = seed;
                }
                float noise = Mathf.PerlinNoise(seed + time * jitterFrequency, seed * 0.5f);
                float noiseNormalized = (noise - 0.5f) * 2f;
                float weightScale = Mathf.Lerp(1f, baseWeight, jitterWeightInfluence);
                jitter = noiseNormalized * jitterAmplitude * weightScale * silenceMult;
            }

            if (indexToMeshCache.TryGetValue(kvp.Key, out var data)) {
                visemeMapper.SetWeight(data.index, Mathf.Clamp01(baseWeight + jitter), data.mesh);
            }
        }

        // Apply Transform Offsets natively passing the ARPAbet weights
        visemeMapper.ApplyCurrentState(currentArpabetState);
    }


    // ─────────────────────────────────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Searches the languageProfiles list for a profile matching the given code.
    /// Returns null if not found.
    /// </summary>
       private LanguageProfile FindProfile(Language language)
    {
        for (int i = 0; i < languageProfiles.Count; i++)
        {
            if (languageProfiles[i].language == language)
                return languageProfiles[i];
        }
        return null;
    }
    private float MeasurePhonemesPerSecond(IReadOnlyList<Phoneme> phonemes)
{
    if (phonemes == null || phonemes.Count == 0) return 0f;
    float totalDuration = 0f;
    foreach (var p in phonemes)
        totalDuration += p.duration;
    return totalDuration > 0f ? phonemes.Count / totalDuration : 0f;
}

    // Basic setter for the Amplitude. 
    // 0.1 as lower bound so that the lips still moves. 
    // 2 is a reasonable upper bound to prevent extreme distortion.
    public void setRTAmplitude(float amp)
    {
        float clamp_amp = Mathf.Clamp(amp, 0.2f, 2f);
        this.runtimeAmplitudeMultiplier = clamp_amp;
    }
    private bool IsBilabialClosure(string arpabet)
    {
        return arpabet == "M" || arpabet == "B" || arpabet == "P";
    }

    private bool IsContactViseme(string arpabet)
    {
        return arpabet == "F" || arpabet == "V";
    }

    private bool IsRoundViseme(string arpabet)
    {
        return arpabet == "W" || arpabet == "OW" || arpabet == "UW" || arpabet == "UH";
    }

    private bool IsOpenVowelViseme(string arpabet)
    {
        return arpabet == "AA" || arpabet == "AE" || arpabet == "AH" || arpabet == "AO";
    }
    private bool IsSpeechRateProtectedViseme(string arpabet)
{
    // Speech-rate protection should only protect real visual contacts.
    // Do NOT protect open vowels here, otherwise the mouth-open poses dominate.
    return IsBilabialClosure(arpabet) || IsContactViseme(arpabet);
}
    private bool IsHighPriorityViseme(string arpabet)
    {
        return IsBilabialClosure(arpabet)
            || IsContactViseme(arpabet)
            || IsRoundViseme(arpabet)
            || IsOpenVowelViseme(arpabet);
    }

    private float GetVisemeFollowMultiplier(string arpabet)
    {
        if (activeProfile == null || !activeProfile.enableVisemePriority)
            return 1f;

        if (IsBilabialClosure(arpabet))
            return activeProfile.bilabialFollowMultiplier;

        if (IsContactViseme(arpabet))
            return activeProfile.contactFollowMultiplier;

        if (IsRoundViseme(arpabet))
            return activeProfile.roundFollowMultiplier;

        if (IsOpenVowelViseme(arpabet))
            return activeProfile.openVowelFollowMultiplier;

        return 1f;
    }

    private float ApplyArpabetVisualPriority(string arpabet, float amp)
    {
        if (activeProfile == null)
            return amp;

        if (IsBilabialClosure(arpabet) && activeProfile.enableVisemePriority)
        {
            amp = Mathf.Max(amp, activeProfile.bilabialMinimumAmplitude);
            return amp;
        }

        return amp;
    }

    private float ApplyFinalVisemePriority(string arpabet, float tupleWeight, float amp, float final)
    {
        if (activeProfile == null || !activeProfile.enableVisemePriority)
            return final;

        if (IsBilabialClosure(arpabet) && activeProfile.enableVisemePriority)
        {
            // Preserve the tuple proportions, but force the driving amplitude high enough.
            float boostedAmp = Mathf.Max(amp, activeProfile.bilabialMinimumAmplitude);
            final = tupleWeight * boostedAmp * activeProfile.bilabialAmplitudeMultiplier;
            return final;
        }

        if (IsContactViseme(arpabet))
        {
            final *= activeProfile.contactAmplitudeMultiplier;
            return final;
        }

        if (IsRoundViseme(arpabet))
        {
            final *= activeProfile.roundAmplitudeMultiplier;
            return final;
        }

        if (IsOpenVowelViseme(arpabet))
        {
            final *= activeProfile.openVowelAmplitudeMultiplier;
            return final;
        }

        return final;
    }

    private float GetHoldFraction(string arpabet)
    {
        if (activeProfile == null)
            return 0.65f;

        if (!activeProfile.enableVisemePriority)
            return activeProfile.coArticulationThreshold;

        // Only hard contact shapes should get the very long protected hold.
        // Open/round vowels can be visually boosted, but should not be held like MBP/FV.
        if (IsBilabialClosure(arpabet))
        {
            return 1f;
        }

        return activeProfile.coArticulationThreshold;
    }
    private bool ShouldDecayLongPhoneme(Phoneme phoneme)
{
    if (activeProfile == null || !activeProfile.decayLongPhonemes)
        return false;

    if (phoneme.duration < activeProfile.longPhonemeThreshold)
        return false;

    if (PhoneToVisemeNormalizer.IsSilence(phoneme.arpabet))
        return false;

    // Do not visually relax important contact shapes.
    if (IsBilabialClosure(phoneme.arpabet) || IsContactViseme(phoneme.arpabet))
        return false;

    return true;
}

private void SetLongPhonemeRelaxTarget()
{
    Dictionary<int, float> relaxedFace = new Dictionary<int, float>();
    Dictionary<string, float> relaxedArpabet = new Dictionary<string, float>();

    foreach (var kvp in targetFaceState)
    {
        float retained = kvp.Value * activeProfile.longPhonemeRelaxRetention;
        if (retained > 0.0001f)
            relaxedFace[kvp.Key] = retained;
    }

    foreach (var kvp in targetArpabetState)
    {
        float retained = kvp.Value * activeProfile.longPhonemeRelaxRetention;
        if (retained > 0.0001f)
            relaxedArpabet[kvp.Key] = retained;
    }

    targetFaceState.Clear();
    targetArpabetState.Clear();

    foreach (var kvp in relaxedFace)
        targetFaceState[kvp.Key] = kvp.Value;

    foreach (var kvp in relaxedArpabet)
        targetArpabetState[kvp.Key] = kvp.Value;

    // Treat the decay part like a soft pause for smoothing/jitter.
    currentlyInLongPhonemeDecay = true;
    currentlyInSilence = false;
}

private void TryStartAnticipatedAudio(AudioSource audioSource, ref bool audioStarted)
{
    if (useAnticipation &&
        !audioStarted &&
        audioSource != null &&
        Time.time >= audioStartRealTime)
    {
        audioSource.Play();
        audioStarted = true;
    }
}
}