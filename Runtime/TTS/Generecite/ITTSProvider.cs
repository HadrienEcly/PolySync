using UnityEngine;
using System.Threading.Tasks;

public interface ITTSProvider
{
    // Returns a TTSResult ready to be passed to SyncMerger.
    // audioPath is only used in offline mode, ignored online.
    // Returns a TTSResult ready to be passed to SyncMerger.
    Task<TTSResult> SynthesizeAsync(string text);
}