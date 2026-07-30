using System.Net;
using UnityEngine;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine.Networking;
using System.IO;
using System.Text;
using Newtonsoft.Json;

public class PolySyncPipeline : MonoBehaviour
{   
    private G2PFactory g2pFactory;
    private PhonemeVisualizer visualizer;
    private BlendShapeAnimator blendShapeAnimator;
    private VisemeShuffling visemeShuffling;

    private PolySyncTagParser parsed;


public enum TTSMode
{
    Replay,
    Live,
    None
}

[Header("General properties")]
[Tooltip("The avatar rig used by PolySync to resolve meshes, blendshapes, and transforms on the character.")]
[SerializeField]
private CloneRig cloneRig;

[Tooltip("The viseme profile used to map universal visemes to the avatar's blendshapes and transform poses.")]
[SerializeField]
private VisemeProfile visemeProfile;
[Tooltip("If enabled, the response intensity value is used to scale the global lip-sync animation amplitude.")]
[SerializeField]
private bool useIntensity;

[Header("TTS Settings")]


[Tooltip("Additional playback latency in milliseconds. Increase this if the animation starts too early compared to the audio.")]
[SerializeField]
private int latencyInMs = 100;

[Tooltip("If enabled, generated TTS audio, timestamps, and metadata are saved to the PolySync Generated folder.")]
[SerializeField]
private bool saveGeneratedTTSFiles = false;

private readonly TTSFileRecorder ttsFileRecorder = new TTSFileRecorder();

[Tooltip("Selects how the pipeline provides speech audio: Replay uses a pre-recorded clip, Live calls a TTS provider, None runs without audio.")]
[SerializeField]
private TTSMode ttsMode = TTSMode.Replay;

[Tooltip("If enabled, PolySync automatically searches the scene for compatible TTS providers.")]
[SerializeField]
private bool autoDetectTTSProviders = true;

[Tooltip("Live TTS provider used when TTS Mode is set to Live, for example ElevenLabs.")]
[SerializeField]
private AbstractTTSProvider liveTTSProvider;

// Don't use Abstract class because we need specific methods for ReplayTTSProvider.
[Tooltip("Replay TTS provider used when TTS Mode is set to Replay. It provides a pre-recorded AudioClip and optional timestamp data.")]
[SerializeField]
private ReplayTTSProvider replayTTSProvider;

[SerializeField, HideInInspector]
private AudioSource audioSource;

[Header("G2P Settings")]

[HideInInspector]
public Language currentLanguage;

[Tooltip("Language selected manually for G2P, TTS voice selection, and language-specific animation.")]
[SerializeField]
private Language chosenLanguage = Language.Japanese;

[Header("Debug Settings")]
public bool enablePhonemeVisualizer = false;
[Tooltip("Message used when running the pipeline in test mode. This text is sent through the G2P/TTS/lip-sync pipeline.")]
[SerializeField]
private string testMessage = "This is a test message to demonstrate the PolySync Pipeline.";

[Tooltip("Test intensity value used to scale the animation amplitude when intensity support is enabled.")]
[SerializeField]
private float testIntensity = 1f;






    private ConversationLogger conversationLogger;

    [ContextMenu("Play PolySync")]
    private void EditorTestPlay()
    {
        EditorTestMessage(testMessage);
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
     void Start()
    {
        g2pFactory = GetComponent<G2PFactory>();
        if (g2pFactory == null) PolySyncDebug.LogError("G2PFactory component not found!");

        visualizer = GetComponent<PhonemeVisualizer>();
        if (visualizer == null && enablePhonemeVisualizer) PolySyncDebug.LogWarning("PhonemeVisualizer component not found!");

        blendShapeAnimator = GetComponent<BlendShapeAnimator>();
        if (blendShapeAnimator == null) PolySyncDebug.LogError("BlendShapeAnimator component not found!");

        audioSource = GetComponentInChildren<AudioSource>();
        if (audioSource == null) PolySyncDebug.LogError("AudioSource component not found!");
        ResolveTTSProviderReferences();

        conversationLogger = GetComponent<ConversationLogger>();
        if (conversationLogger == null)
        {
            conversationLogger = gameObject.AddComponent<ConversationLogger>();
        }
        VisemeMapper visemeMapper = GetComponent<VisemeMapper>();

        if (visemeProfile != null && cloneRig != null && visemeMapper != null)
        {
            visemeMapper.SetUp(cloneRig, visemeProfile);
        }
        else
        {
            PolySyncDebug.LogWarning("VisemeMapper, cloneRig, or VisemeProfile is not assigned. Please assign them in the inspector.");
        }
        visemeShuffling = GetComponent<VisemeShuffling>();
        if (visemeShuffling != null && visemeProfile != null)
        {
            visemeShuffling.Initialize(visemeProfile);
        }
}       

    public void EditorTestMessage(string message)
    {
        CloneReply reply = new CloneReply
        {
            written_text = message,
            spoken_text = message,
            emotion = "neutral",
            intensity = testIntensity
        };

        PolySync(reply);
    }

    // Overloaded method to allow direct string input for PolySync
    public void PolySync(string message, string emotion = "neutral", float intensity = 1)
    {
        CloneReply reply = new CloneReply
        {
            written_text = message,
            spoken_text = message,
            emotion = emotion,
            intensity = intensity
        };

        PolySync(reply);
    }
    
    // Main PolySync method that handles the entire pipeline

    public async void PolySync(CloneReply reply = null)
    {
        currentLanguage = chosenLanguage;
        
        PluginProfiler.BeginModule("PolySync Pipeline");

        try 
        {

        PolySyncDebug.Log($"Received: {reply.written_text} | Spoken: {reply.spoken_text}");
        

        // Inject intensity into animator runtime Amplitude to be effective during phoneme computing

        if (useIntensity)
                {
                    blendShapeAnimator.setRTAmplitude(reply.intensity);
                }
        else
                {
                    blendShapeAnimator.setRTAmplitude(1);
                }


        PluginProfiler.EndStep();

        // Parsing the text to find tag and clean it. TAg are stored in PSTagParser
        parsed = PolySyncTagParser.Parse(reply.spoken_text);
        reply.spoken_text = parsed.CleanText;
        Debug.Log("Spoken text = " + reply.spoken_text);


        PluginProfiler.SetCharacterCount(reply.spoken_text.Length);
        if (ttsMode == TTSMode.Live){
            conversationLogger.LogConversation(
                userInput: reply.written_text,
                writtenText: reply.written_text,
                spokenText: reply.spoken_text,
                emotion: reply.emotion,
                intensity: reply.intensity,
                language: currentLanguage,
                ttsMode: ttsMode.ToString()
            );
        }


        await PlayLipSync(reply);

        }
        catch (System.Exception ex)
        {
            PolySyncDebug.LogError($"Error in MainEntryText2LipSync: {ex.Message}");
        }
        finally
        {
            PluginProfiler.EndModuleAndPrint();
        }
    }
    
private async Task PlayLipSync(CloneReply reply)
{
    PluginProfiler.BeginStep("1. TTS Synthesis");

    // === DÉTECTION AVANT TTS (Pour les modes Online et None) ===
    // En Online/None, nous avons déjà le bon texte venant du LLM
    if (ttsMode != TTSMode.Replay)
    {
        g2pFactory.SetLanguage(currentLanguage);
    }


    // Preserve tagged words from original input before TTS synthesis
    var originalTaggedWords = parsed != null ? new List<PolySyncTagParser.TaggedWord>(parsed.TaggedWords) : new List<PolySyncTagParser.TaggedWord>();

    // --- NO TTS MODE ---
    if (ttsMode == TTSMode.None)
        {
            PluginProfiler.EndStep();

            PolySyncDebug.Log("No TTS Mode: Proceeding visually without audio.");
                
            PhonemeQueue rawQueue = g2pFactory.GetEngine().ConvertToPhonemes(reply.spoken_text);
            var originalPhonemes = rawQueue.AsReadOnlyList();

            PluginProfiler.BeginStep("2. Visual-only Animation Start");
            blendShapeAnimator.PlayQueue(originalPhonemes, currentLanguage);
            if (enablePhonemeVisualizer)
            {
                visualizer?.PlayQueue(reply.written_text, originalPhonemes);
            }
            PluginProfiler.EndStep();
            PluginProfiler.EndModuleAndPrint();
            return;
        }

    AbstractTTSProvider provider;

    if (ttsMode == TTSMode.Live && liveTTSProvider != null)
    {
        provider = liveTTSProvider;
    }
    else if (ttsMode == TTSMode.Replay && replayTTSProvider != null)
    {
        provider = replayTTSProvider;
    }
    else
    {
        PolySyncDebug.LogError($"No TTS provider assigned for the selected mode: {ttsMode}. Please assign a provider in the inspector.");
        return;
    }

    TTSResult ttsResult = await provider.SynthesizeAsync(reply.spoken_text);

    if (ttsResult == null){   PluginProfiler.EndStep();
    return;}


    // Save generated TTS files in the background if the option is enabled
    if (saveGeneratedTTSFiles && ttsResult != null && ttsMode == TTSMode.Live)
    {
        ttsFileRecorder.SaveInGenerated(ttsResult, currentLanguage);
    }

    // === DÉTECTION APRÈS TTS (Pour le mode Offline uniquement) ===
    // En mode Offline, le vrai texte vient d'être reconstruit et remplacé par le Provider
    if (ttsMode == TTSMode.Replay)
    {
        reply.spoken_text = ttsResult.text;
        reply.written_text = ttsResult.text;
        g2pFactory.SetLanguage(currentLanguage);

    }
    PluginProfiler.EndStep();
    // Build and align the phoneme queue to match the Audio.
    PluginProfiler.BeginStep("2. G2P");
    PhonemeQueue rawAudioQueue = g2pFactory.GetEngine().ConvertToPhonemes(reply.spoken_text);
    PluginProfiler.EndStep();
    PluginProfiler.BeginStep("3. SyncMerger Align");
    List<Phoneme> alignedPhonemes = SyncMerger.Align(rawAudioQueue, ttsResult,currentLanguage);
    PluginProfiler.EndStep();

   // === APPLY VISME SHUFFLING ===
    if (visemeShuffling != null && originalTaggedWords.Count > 0)
    {
        visemeShuffling.Initialize(visemeProfile);

        // Build timestamp data from ttsResult.timestamps directly.
        TtsTimestampsJson jsonTimestamps = null;

        if (ttsResult.timestamps != null && ttsResult.timestamps.Count > 0)
        {
            jsonTimestamps = new TtsTimestampsJson
            {
                characters                    = new List<string>(),
                character_start_times_seconds = new List<float>(),
                character_end_times_seconds   = new List<float>()
            };

            foreach (var ts in ttsResult.timestamps)
            {
                jsonTimestamps.characters.Add(ts.Character.ToString());
                jsonTimestamps.character_start_times_seconds.Add(ts.StartTime);
                jsonTimestamps.character_end_times_seconds.Add(ts.EndTime);
            }
        }
        else if (!string.IsNullOrEmpty(ttsResult.alignmentJson))
        {
            // Fallback if timestamps list is not populated but raw JSON is available.
            try
            {
                jsonTimestamps = JsonConvert.DeserializeObject<TtsTimestampsJson>(ttsResult.alignmentJson);
            }
            catch (System.Exception ex)
            {
                PolySyncDebug.LogWarning($"[PolySync] Failed to parse alignment JSON for shuffling: {ex.Message}");
            }
        }

        var shuffleWindows = visemeShuffling.CalculateWordWindows(originalTaggedWords, alignedPhonemes, jsonTimestamps);
        visemeShuffling.PlayShuffledWindows(shuffleWindows, audioSource);
    }

    if (audioSource != null && ttsResult.clip != null)
    {
        audioSource.clip = ttsResult.clip;
    }

   if (latencyInMs > 0)
    {
        // CAS 1 : Latence Positive

        PluginProfiler.BeginStep("4. Animator");

        float anticipationSec = latencyInMs / 1000f;

        blendShapeAnimator.PlayQueue(alignedPhonemes, currentLanguage, audioSource, anticipationSec);
        
        if (enablePhonemeVisualizer)
        {
            visualizer?.PlayQueue(reply.written_text, alignedPhonemes, audioSource);
        }
        PluginProfiler.EndStep();
    }
    else if (latencyInMs == 0)
    {
        // CAS 2 : Latence Zéro (Synchro parfaite)
       PluginProfiler.BeginStep("4. Animator");
        
        blendShapeAnimator.PlayQueue(alignedPhonemes, currentLanguage, audioSource);

        if (enablePhonemeVisualizer)
        {
            visualizer?.PlayQueue(reply.written_text, alignedPhonemes, audioSource);
        }
        PluginProfiler.EndStep();
    }
    else
    {
        // CAS 3 : Latence Négative (Anticipation visuelle)
       PluginProfiler.BeginStep("4. Animator");
        
        float anticipationSec = (-latencyInMs) / 1000f;
        
        // Ici, l'animateur prend la main sur l'audioSource pour gérer le retard du son en interne
        blendShapeAnimator.PlayQueue(alignedPhonemes, currentLanguage, audioSource, anticipationSec);

        if (enablePhonemeVisualizer)
        {
            visualizer?.PlayQueue(reply.written_text, alignedPhonemes, audioSource);
        }
        PluginProfiler.EndStep();
    }
    PluginProfiler.EndModuleAndPrint();
}

private void ResolveTTSProviderReferences()
{
    if (!autoDetectTTSProviders)
        return;

    AbstractTTSProvider[] providers = GetComponents<AbstractTTSProvider>();

    foreach (AbstractTTSProvider provider in providers)
    {
        if (provider == null)
            continue;

        if (provider.Kind == TTSProviderKind.Live && liveTTSProvider == null)
        {
            liveTTSProvider = provider;
        }

        if (provider.Kind == TTSProviderKind.Replay && replayTTSProvider == null)
        {
            // Casting the class because it can only be the TTS Provider
            replayTTSProvider = (ReplayTTSProvider) provider;
        }
    }

    PolySyncDebug.Log(
        $"[PolySyncPipeline] TTS providers resolved | " +
        $"Online: {(liveTTSProvider != null ? liveTTSProvider.providerName : "None")} | " +
        $"Offline: {(replayTTSProvider != null ? replayTTSProvider.providerName : "None")}"
    );
}


}

[System.Serializable]
public class TtsTimestampsJson
{
    public List<string> characters;
    public List<float> character_start_times_seconds;
    public List<float> character_end_times_seconds;
}

