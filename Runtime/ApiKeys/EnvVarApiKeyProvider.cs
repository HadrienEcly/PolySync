using System;
using System.Text;

public class EnvVarApiKeyProvider : IApiKeyProvider
{
    private readonly string prefix;

    public EnvVarApiKeyProvider(string prefix = "POLYSYNC_")
    {
        this.prefix = prefix;
    }

    public string GetApiKey(string serviceName)
    {
        string variableName = ToEnvironmentVariableName(serviceName);
        return Environment.GetEnvironmentVariable(variableName);
    }

    public string ToEnvironmentVariableName(string serviceName)
    {
        return prefix + Normalize(serviceName);
    }

    public static string Normalize(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "";

        StringBuilder builder = new StringBuilder();

        foreach (char c in value.Trim())
        {
            if (char.IsLetterOrDigit(c))
                builder.Append(char.ToUpperInvariant(c));
            else
                builder.Append('_');
        }

        return builder.ToString();
    }
}