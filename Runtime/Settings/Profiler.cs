using System.Collections.Generic;
using System.IO;
using System;
using UnityEngine;

/// <summary>
/// Lightweight profiler that measures named steps inside a named module.
/// Prints a report to the console and appends a row to a CSV file for team analysis.
/// To enable: add PLUGIN_PROFILING to Player Settings > Scripting Define Symbols.
/// CSV is saved to: Assets/Generated/Profiling/profiling_log.csv
/// </summary>
public static class PluginProfiler
{
    
#if PLUGIN_PROFILING

    private class Step
    {
        public string name;
        public float startMs;
        public float endMs;
        public float DurationMs => endMs - startMs;
    }

    private class Module
    {
        public string name;
        public float startMs;
        public float endMs;
        public float TotalMs => endMs - startMs;
        public int characterCount = 0;
        public List<Step> steps = new List<Step>();
    }

    private static readonly Dictionary<string, Module> modules = new Dictionary<string, Module>();
    private static Module currentModule;
    private static Step currentStep;
    // Ordered set of all step names seen this session, used to keep CSV columns consistent.
    private static readonly List<string> allKnownStepNames = new List<string>();

    private static readonly string CsvPath = Path.Combine(
        Application.dataPath, "Generated", "Profiling", "profiling_log.csv");

    private static bool csvHeaderWritten = false;

    /// <summary>
    /// Starts timing a named module. Clears any previous steps for that module.
    /// </summary>
   public static void BeginModule(string moduleName)
    {

    if (!modules.TryGetValue(moduleName, out var m))
    {
        m = new Module { name = moduleName };
        modules[moduleName] = m;
    }
    m.steps.Clear();
    m.characterCount = 0;
    m.startMs = Time.realtimeSinceStartup * 1000f;
    currentModule = m;
    }

    /// <summary>
    /// Sets the character count for the current module.
    /// Call this after receiving the text that was sent to TTS so the CSV
    /// records how many characters influenced the request time.
    /// </summary>
    public static void SetCharacterCount(int count)
    {
        if (currentModule == null) return;
        currentModule.characterCount = count;
    }

    /// <summary>Starts timing a named step inside the current module.</summary>
    public static void BeginStep(string stepName)
    {
        if (currentModule == null) return;
        currentStep = new Step
        {
            name = stepName,
            startMs = Time.realtimeSinceStartup * 1000f
        };
    }

    /// <summary>Ends the current step and records its duration.</summary>
    public static void EndStep()
    {
        if (currentStep == null || currentModule == null) return;
        currentStep.endMs = Time.realtimeSinceStartup * 1000f;
        currentModule.steps.Add(currentStep);
        currentStep = null;
    }

    /// <summary>Ends the current module, prints the report, and appends a CSV row.</summary>
    public static void EndModuleAndPrint(bool writeToCSV = false)
{
    if (currentModule == null) return;
    currentModule.endMs = Time.realtimeSinceStartup * 1000f;

    Print(currentModule.name);

    if (writeToCSV)
        AppendToCsv(currentModule);

    PrintProfiledTime();
    currentModule = null;
}

    /// <summary>Prints the formatted report for a module to the Unity console.</summary>
    public static void Print(string moduleName)
    {
        if (!modules.TryGetValue(moduleName, out var m)) return;

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("----------------------------------");
        sb.AppendLine($"Module     : {m.name}");
        sb.AppendLine($"Characters : {m.characterCount}");
        sb.AppendLine($"Total      : {m.TotalMs:F1} ms");

        foreach (var step in m.steps)
            sb.AppendLine($"  {step.name,-35} {step.DurationMs:F1} ms");

        sb.Append("----------------------------------");
        PolySyncDebug.Log(sb.ToString());
    }

    /// <summary>
    /// Appends one row per module call to the CSV file.
    /// Each step becomes its own column so time series graphs are easy to build.
    /// The file is created with a header row on first write.
    /// Runs on a background thread so it never blocks the main thread.
    /// </summary>
    private static void AppendToCsv(Module m)
{
    // Capture all step names ever seen across all modules for consistent columns.
    // This set grows over time and is persisted in memory for the session.
    foreach (var s in m.steps)
        {
        if (!allKnownStepNames.Contains(s.name))
            allKnownStepNames.Add(s.name);
        }

    string moduleName = m.name;
    int    charCount  = m.characterCount;
    float  totalMs    = m.TotalMs;
    string timestamp  = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

    // Build a name→duration lookup for this module's steps.
    var stepMap = new Dictionary<string, float>();
    foreach (var s in m.steps)
        stepMap[s.name] = s.DurationMs;

    _ = System.Threading.Tasks.Task.Run(() =>
    {
        try
        {
            string dir = Path.GetDirectoryName(CsvPath);
            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            bool fileExists = File.Exists(CsvPath);

            if (fileExists) 
            {
                csvHeaderWritten = true;
            }


            using var writer = new StreamWriter(CsvPath, append: true,
                encoding: System.Text.Encoding.UTF8);

            if (!fileExists && !csvHeaderWritten)
            {
                var header = new System.Text.StringBuilder();
                header.Append("Timestamp,Module,Characters,Total (ms)");
                foreach (var name in allKnownStepNames)
                    header.Append($",{EscapeCsv(name)} (ms)");
                writer.WriteLine(header.ToString());
                csvHeaderWritten = true;
            }

            var row = new System.Text.StringBuilder();
            string totalMsStr = totalMs.ToString("F1", System.Globalization.CultureInfo.InvariantCulture);
            row.Append($"{timestamp},{EscapeCsv(moduleName)},{charCount},{totalMsStr}");

            // Write each known step by name — empty string if this run didn't have it.
            foreach (var name in allKnownStepNames)
            {
                float dur = stepMap.TryGetValue(name, out float d) ? d : 0f;
                string durStr = dur.ToString("F1", System.Globalization.CultureInfo.InvariantCulture);
                row.Append($",{durStr}");
            }

            writer.WriteLine(row.ToString());
        }
        catch (Exception e)
        {
            Console.WriteLine($"[PluginProfiler] CSV write failed: {e.Message}");
        }
    });
}

    /// <summary> Wraps a cell value in quotes if it contains a comma or quote.</summary>
    private static string EscapeCsv(string value)
    {
        if (value.Contains(",") || value.Contains("\""))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }

    /// <summary>
    /// Reads the CSV file and prints average and median times for each step across all runs.
    /// </summary>
    public static void PrintProfiledTime()
    {
        if (!File.Exists(CsvPath))
        {
            PolySyncDebug.Log($"[PluginProfiler] No CSV found at {CsvPath}");
            return;
        }

        try
        {
           string[] lines;
            using (var fs = new FileStream(CsvPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = new StreamReader(fs, System.Text.Encoding.UTF8))
            {
                string content = reader.ReadToEnd();
                lines = content.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
            }

            if (lines.Length <= 1)
            {
                PolySyncDebug.Log("[PluginProfiler] CSV is empty or has only a header.");
                return;
            }

            var headers = ParseCsvLine(lines[0]);
            // 0: Timestamp, 1: Module, 2: Characters, 3: Total (ms)
            int timeColStartIndex = 3; 

            var columnValues = new Dictionary<string, List<float>>();
            for (int i = timeColStartIndex; i < headers.Length; i++)
            {
                columnValues[headers[i]] = new List<float>();
            }

            for (int r = 1; r < lines.Length; r++)
            {
                if (string.IsNullOrWhiteSpace(lines[r])) continue;

                var cols = ParseCsvLine(lines[r]);
                for (int c = timeColStartIndex; c < cols.Length && c < headers.Length; c++)
                {
                    if (float.TryParse(cols[c], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float val))
                    {
                        // On ignore 0f car cela correspond aux colonnes vides d'étapes non appelées dans un module
                        if (val > 0f)
                        {
                            columnValues[headers[c]].Add(val);
                        }
                    }
                }
            }

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("=== Profiling Stats (Average & Median) ===");

            foreach (var kvp in columnValues)
            {
                string colName = kvp.Key;
                var values = kvp.Value;
                
                if (values.Count == 0) continue;

                values.Sort();
                
                float sum = 0f;
                foreach (var v in values) sum += v;
                float mean = sum / values.Count;

                float median;
                int mid = values.Count / 2;
                if (values.Count % 2 == 0)
                    median = (values[mid - 1] + values[mid]) / 2f;
                else
                    median = values[mid];

                sb.AppendLine($"{colName,-30} | Avg: {mean,8:F1} ms | Median: {median,8:F1} ms | Samples: {values.Count}");
            }
            sb.AppendLine("==========================================");
            
            PolySyncDebug.Log(sb.ToString());
        }
        catch (Exception e)
        {
            PolySyncDebug.LogError($"[PluginProfiler] Error parsing CSV: {e.Message}");
        }
    }

    /// <summary>
    /// Parse a CSV line into columns, handling quoted values with commas and escaped quotes.
    /// </summary>
    private static string[] ParseCsvLine(string line)
    {
        var result = new List<string>();
        bool inQuotes = false;
        var currentToken = new System.Text.StringBuilder();

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (inQuotes)
            {
                if (c == '\"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '\"')
                    {
                        currentToken.Append('\"');
                        i++; // Ignore le guillemet échappé
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    currentToken.Append(c);
                }
            }
            else
            {
                if (c == '\"')
                {
                    inQuotes = true;
                }
                else if (c == ',')
                {
                    result.Add(currentToken.ToString());
                    currentToken.Clear();
                }
                else
                {
                    currentToken.Append(c);
                }
            }
        }
        result.Add(currentToken.ToString());
        return result.ToArray();
    }

#else
    public static void BeginModule(string moduleName) {}
    public static void SetCharacterCount(int count) {}
    public static void BeginStep(string stepName) {}
    public static void EndStep() {}
    public static void EndModuleAndPrint(bool writeToCSV = false) {PolySyncDebug.Log("Profiling not set, go to Player>Scripting Defining Symbol and add PLUGIN_PROFILING");}
    public static void Print(string moduleName) {}
#endif
}