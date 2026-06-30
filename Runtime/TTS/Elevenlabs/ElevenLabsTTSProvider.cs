using UnityEngine;
using System.Threading.Tasks;
using UnityEngine.Networking;
using System.Collections.Generic;
using System.Text;
using System.IO;
using System;
using Newtonsoft.Json;

public class ElevenLabsTTSProvider : AbstractTTSProvider
{   
    private Language language;
    private string apiKey;
    private string voiceId;

    [Header("ElevenLabs Voice")]
    [SerializeField] private ELVoiceEntry voiceEntry;

    [Header("ElevenLabs API")]
    [SerializeField] private string apiKeyServiceName = ApiKeyServiceNames.ElevenLabs;

    [Tooltip("Base endpoint without the voice id.")]
    [SerializeField] private string baseUrl = "https://api.elevenlabs.io/v1/text-to-speech";

    [Header("ElevenLabs Model")]
    [SerializeField] private string modelId = "eleven_flash_v2_5";

    // The provider kind is always Live for ElevenLabs.
    public override TTSProviderKind Kind => TTSProviderKind.Live;

    private const string defaultBaseUrl = "https://api.elevenlabs.io/v1/text-to-speech";

    // Persistent temp path reused every call — no accumulation of files.
    private string tempMp3Path;
    private void Awake()
    {
        // On initialise le nom ET le chemin réseau ici, là où Unity l'autorise !
        providerName = "ElevenLabs Live";
        
        tempMp3Path = Path.Combine(
            Application.temporaryCachePath,
            $"polysync_tts_temp_{Guid.NewGuid():N}.mp3"
        );
    }

    private class TTSRequest
    {
        public string text;
        public string model_id;
    }

    private class TTSResponse
    {
        public string audio_base64 { get; set; }
        public Alignment alignment { get; set; }
    }

    private class Alignment
    {
        public List<string> characters { get; set; }
        public List<float> character_start_times_seconds { get; set; }
        public List<float> character_end_times_seconds { get; set; }
    }

    public override async Task<TTSResult> SynthesizeAsync(string text)
    {

        apiKey = PolySyncApiKeys.GetKey(apiKeyServiceName);

        if (string.IsNullOrEmpty(apiKey) || string.IsNullOrEmpty(voiceEntry.voiceId))
        {
            PolySyncDebug.LogError("ElevenLabsTTSProvider: API key or voice ID is missing.");
            return null;
        }

        // ── Step 1 : HTTP call to ElevenLabs ─────────────────────────────────

        string url = $"{baseUrl}/{voiceEntry.voiceId}/with-timestamps";
        string jsonRequest = JsonConvert.SerializeObject(new TTSRequest
        {
            text = text,
            model_id = modelId
        });

        using var request = new UnityWebRequest(url, "POST");
        request.uploadHandler   = new UploadHandlerRaw(Encoding.UTF8.GetBytes(jsonRequest));
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("xi-api-key", apiKey);

        var operation = request.SendWebRequest();
        while (!operation.isDone)
            await Task.Yield();


        if (request.responseCode == 429)
        {
            PolySyncDebug.LogError("ElevenLabsTTSProvider: Rate limit reached (HTTP 429).");
            return null;
        }

        if (request.result != UnityWebRequest.Result.Success)
        {
            PolySyncDebug.LogError(
                $"ElevenLabsTTSProvider: Request failed: {request.error}\n" +
                request.downloadHandler.text);
            return null;
        }

        // ── Step 2 : Parse JSON ───────────────────────────────────────────────

        TTSResponse response = JsonConvert.DeserializeObject<TTSResponse>(
            request.downloadHandler.text);

        if (response == null || string.IsNullOrEmpty(response.audio_base64))
        {
            PolySyncDebug.LogError("ElevenLabsTTSProvider: Response was empty or malformed.");
            return null;
        }

        byte[] audioBytes = Convert.FromBase64String(response.audio_base64);


        // ── Step 3 : Write MP3 to temp file (blocking but minimal — just bytes)
        // Unity has no in-memory MP3 decoder. The file write is ~1-3ms for a
        // typical TTS clip and cannot be avoided. It reuses the same temp file
        // every call so no disk accumulation occurs.

        await Task.Run(() => File.WriteAllBytes(tempMp3Path, audioBytes));


        // ── Step 4 : Load MP3 from disk into AudioClip ────────────────────────

        string uri = "file://" + tempMp3Path.Replace("\\", "/");
        using var audioReq = UnityWebRequestMultimedia.GetAudioClip(uri, AudioType.MPEG);

        var audioOp = audioReq.SendWebRequest();
        while (!audioOp.isDone)
            await Task.Yield();

        if (audioReq.result != UnityWebRequest.Result.Success)
        {
            PolySyncDebug.LogError(
                $"ElevenLabsTTSProvider: Failed to load audio clip: {audioReq.error}");
            return null;
        }

        AudioClip clip = DownloadHandlerAudioClip.GetContent(audioReq);

        // ── Step 5 : Build CharacterTimestamp list ────────────────────────────

        var timestamps = new List<CharacterTimestamp>();
        Alignment a = response.alignment;
        if (a?.characters != null)
        {
            for (int i = 0; i < a.characters.Count; i++)
            {
                char c = a.characters[i].Length > 0 ? a.characters[i][0] : ' ';
                timestamps.Add(new CharacterTimestamp(
                    c,
                    a.character_start_times_seconds[i],
                    a.character_end_times_seconds[i]
                ));
            }
        }

        return new TTSResult
        {
            clip = clip,
            text = text,
            timestamps = timestamps,

            audioBytes = audioBytes,
            audioExtension = "mp3",
            alignmentJson = JsonConvert.SerializeObject(a, Formatting.Indented),

            language = voiceEntry != null ? voiceEntry.language : Language.English,
            providerName = "ElevenLabs",
            voiceId = voiceEntry != null ? voiceEntry.voiceId : "",
            modelId = modelId
        };
    }
}