using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

public class ConversationLogger : MonoBehaviour
{
    [Header("Logging")]
    [SerializeField] private bool enableLogging = true;


    [Tooltip("If true, logs are also printed in the Unity console.")]
    [SerializeField] private bool debugLogEntries = false;

    private string sessionId;
    private string LogDirectory => PolySyncPaths.ConversationLogs;

    private void Awake()
    {
        sessionId = Guid.NewGuid().ToString("N");
        EnsureLogDirectoryExists();

        PolySyncDebug.Log($"ConversationLogger initialized. Logs folder: {LogDirectory}");
    }

    public void LogConversation(
        string userInput,
        string writtenText,
        string spokenText = null,
        string emotion = null,
        float? intensity = null,
        Language? language = null,
        string ttsMode = null,
        string voiceName = null,
        string voiceId = null
    )
    {
        if (!enableLogging)
            return;

        try
        {
            EnsureLogDirectoryExists();

            DateTime now = DateTime.Now;
            string dateString = now.ToString("yyyy-MM-dd");
            string filePath = GetLogFilePath(now);

            ConversationLogFile logFile = LoadOrCreateLogFile(filePath, dateString);

            ConversationLogEntry entry = new ConversationLogEntry
            {
                sessionId = sessionId,

                timestamp = now.ToString("yyyy-MM-ddTHH:mm:ss.fff"),
                date = now.ToString("yyyy-MM-dd"),
                time = now.ToString("HH:mm:ss"),
                hour = now.Hour,
                minute = now.Minute,
                second = now.Second,

                userInput = userInput,
                writtenText = writtenText,
                spokenText = spokenText,

                emotion = emotion,
                intensity = intensity,

                language = language.HasValue ? language.Value.ToString() : null,
                ttsMode = ttsMode,

                voiceName = voiceName,
                voiceId = voiceId
            };

            logFile.entries.Add(entry);

            string json = JsonConvert.SerializeObject(logFile, Formatting.Indented);
            File.WriteAllText(filePath, json);

            if (debugLogEntries)
            {
                PolySyncDebug.Log($"Conversation logged: {entry.time} | User: {userInput} | Response: {writtenText}");
            }
        }
        catch (Exception ex)
        {
            PolySyncDebug.LogError($"Failed to log conversation: {ex.Message}\n{ex}");
        }
    }

    public string GetTodayLogPath()
    {
        return GetLogFilePath(DateTime.Now);
    }

    private string GetLogFilePath(DateTime dateTime)
    {
        string fileName = $"conversations_{dateTime:yyyy-MM-dd}.json";
        return Path.Combine(LogDirectory, fileName);
    }

    private ConversationLogFile LoadOrCreateLogFile(string filePath, string dateString)
    {
        if (!File.Exists(filePath))
        {
            return new ConversationLogFile
            {
                date = dateString,
                entries = new List<ConversationLogEntry>()
            };
        }

        string existingJson = File.ReadAllText(filePath);

        if (string.IsNullOrWhiteSpace(existingJson))
        {
            return new ConversationLogFile
            {
                date = dateString,
                entries = new List<ConversationLogEntry>()
            };
        }

        ConversationLogFile logFile = JsonConvert.DeserializeObject<ConversationLogFile>(existingJson);

        if (logFile == null)
        {
            logFile = new ConversationLogFile();
        }

        if (string.IsNullOrWhiteSpace(logFile.date))
        {
            logFile.date = dateString;
        }

        if (logFile.entries == null)
        {
            logFile.entries = new List<ConversationLogEntry>();
        }

        return logFile;
    }

    private void EnsureLogDirectoryExists()
    {
        PolySyncPaths.EnsureDirectory(LogDirectory);
    }
}

[Serializable]
public class ConversationLogFile
{
    public string date;
    public List<ConversationLogEntry> entries = new List<ConversationLogEntry>();
}

[Serializable]
public class ConversationLogEntry
{
    public string sessionId;

    public string timestamp;
    public string date;
    public string time;

    public int hour;
    public int minute;
    public int second;

    public string userInput;

    public string writtenText;
    public string spokenText;

    public string emotion;
    public float? intensity;

    public string language;
    public string ttsMode;

    public string voiceName;
    public string voiceId;
}