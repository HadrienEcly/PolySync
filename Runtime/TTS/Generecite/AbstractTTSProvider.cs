using UnityEngine;
using System.Threading.Tasks;

public enum TTSProviderKind
{
    Replay,
    Live
}
public abstract class AbstractTTSProvider : MonoBehaviour, ITTSProvider
{
    [HideInInspector]
    public string providerName;
    public abstract TTSProviderKind Kind { get; }
    public abstract Task<TTSResult> SynthesizeAsync(string text);
}
