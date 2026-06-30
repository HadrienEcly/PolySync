using System;
using UnityEngine;

public static class PolySyncApiKeys
{
    private static IApiKeyProvider provider = new EnvVarApiKeyProvider("POLYSYNC_");

    public static void SetProvider(IApiKeyProvider customProvider)
    {
        provider = customProvider ?? throw new ArgumentNullException(nameof(customProvider));
    }

    public static void UseEnvironmentVariables(string prefix = "POLYSYNC_")
    {
        provider = new EnvVarApiKeyProvider(prefix);
    }

    public static string GetKey(string serviceName, bool throwIfMissing = false)
    {
        if (provider == null)
        {
            if (throwIfMissing)
                throw new Exception($"No API key provider configured for '{serviceName}'.");

            return null;
        }

        string key = provider.GetApiKey(serviceName);

        if (string.IsNullOrWhiteSpace(key))
        {
            if (throwIfMissing)
                throw new Exception($"Missing API key for service '{serviceName}'.");

            PolySyncDebug.LogWarning($"[PolySyncApiKeys] Missing API key for service '{serviceName}'.");
            return null;
        }

        return key;
    }
}