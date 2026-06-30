using System.Threading.Tasks;

public abstract class BackendApiKeyProvider : IApiKeyProvider
{
    public abstract string GetApiKey(string serviceName);

    public virtual Task<string> GetApiKeyAsync(string serviceName)
    {
        return Task.FromResult(GetApiKey(serviceName));
    }
}

