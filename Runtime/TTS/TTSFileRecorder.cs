using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

public class TTSFileRecorder
{
    /// <summary>
    /// Default method: starts saving in background and immediately returns the expected file record.
    /// Use this during real-time playback to avoid adding latency before animation/audio starts.
    /// </summary>
    public TTSFileRecord SaveInGenerated(TTSResult result, Language lang)
    {
        if (result == null)
        {
            PolySyncDebug.LogWarning("[TTSFileRecorder] Cannot save null TTSResult.");
            return null;
        }

        TTSFileSaveJob job = BuildSaveJob(result, lang);

        // Fire-and-forget, but observed so exceptions are logged.
        _ = SaveAndObserveAsync(job);

        return job.record;
    }


    private TTSFileSaveJob BuildSaveJob(TTSResult result, Language lang)
    {
        DateTime now = DateTime.Now;

        string date = now.ToString("yyyy-MM-dd");
        string time = now.ToString("HH-mm-ss");
        string uniqueId = Guid.NewGuid().ToString("N").Substring(0, 8);

        // We could use the language from the result but it is not as reliable as the language used by PolySync
        Language language = lang;

        // Resolve all paths on the main thread.
        // Do not call Unity/Application-dependent path logic inside Task.Run.
        string dir = PolySyncPaths.GetTTSGeneratedFolder(language, now);

        string baseName = $"tts_{date}_{time}_{uniqueId}";

        string audioPath = null;
        string jsonPath = null;
        string metadataPath = Path.Combine(dir, $"{baseName}_metadata.json");

        if (result.audioBytes != null && result.audioBytes.Length > 0)
        {
            string extension = string.IsNullOrWhiteSpace(result.audioExtension)
                ? "mp3"
                : result.audioExtension.TrimStart('.');

            audioPath = Path.Combine(dir, $"{baseName}.{extension}");
        }
        else
        {
            PolySyncDebug.LogWarning(
                "[TTSFileRecorder] No audioBytes found in TTSResult. " +
                "Only metadata/timestamps will be saved. " +
                "Make sure your live TTS provider fills result.audioBytes."
            );
        }

        if (!string.IsNullOrWhiteSpace(result.alignmentJson))
        {
            jsonPath = Path.Combine(dir, $"{baseName}.json");
        }

        TTSMetadata metadata = new TTSMetadata
        {
            text = result.text,
            language = result.language.ToString(),
            providerName = result.providerName,
            voiceId = result.voiceId,
            modelId = result.modelId,
            audioPath = audioPath,
            jsonPath = jsonPath,
            createdAt = now.ToString("o")
        };

        // JsonUtility is a Unity API, so serialize metadata before going to background thread.
        string metadataJson = JsonUtility.ToJson(metadata, true);

        TTSFileRecord record = new TTSFileRecord
        {
            folderPath = dir,
            audioPath = audioPath,
            jsonPath = jsonPath,
            metadataPath = metadataPath
        };

        return new TTSFileSaveJob
        {
            directory = dir,
            audioPath = audioPath,
            jsonPath = jsonPath,
            metadataPath = metadataPath,

            audioBytes = result.audioBytes,
            alignmentJson = result.alignmentJson,
            metadataJson = metadataJson,

            record = record
        };
    }

    private async Task SaveAndObserveAsync(TTSFileSaveJob job)
    {
        try
        {
            await WriteFilesInBackgroundAsync(job);

            PolySyncDebug.Log($"[TTSFileRecorder] Saved generated TTS files in background: {job.directory}");
        }
        catch (Exception e)
        {
            PolySyncDebug.LogError($"[TTSFileRecorder] Background save failed: {e}");
        }
    }

    private static Task WriteFilesInBackgroundAsync(TTSFileSaveJob job)
    {
        return Task.Run(() =>
        {
            Directory.CreateDirectory(job.directory);

            if (!string.IsNullOrWhiteSpace(job.audioPath) &&
                job.audioBytes != null &&
                job.audioBytes.Length > 0)
            {
                File.WriteAllBytes(job.audioPath, job.audioBytes);
            }

            if (!string.IsNullOrWhiteSpace(job.jsonPath) &&
                !string.IsNullOrWhiteSpace(job.alignmentJson))
            {
                File.WriteAllText(job.jsonPath, job.alignmentJson);
            }

            if (!string.IsNullOrWhiteSpace(job.metadataPath) &&
                !string.IsNullOrWhiteSpace(job.metadataJson))
            {
                File.WriteAllText(job.metadataPath, job.metadataJson);
            }
        });
    }

    private class TTSFileSaveJob
    {
        public string directory;

        public string audioPath;
        public string jsonPath;
        public string metadataPath;

        public byte[] audioBytes;
        public string alignmentJson;
        public string metadataJson;

        public TTSFileRecord record;
    }
}

[Serializable]
public class TTSMetadata
{
    public string text;
    public string language;
    public string providerName;
    public string voiceId;
    public string modelId;
    public string audioPath;
    public string jsonPath;
    public string createdAt;
}

public class TTSFileRecord
{
    public string folderPath;
    public string audioPath;
    public string jsonPath;
    public string metadataPath;
}