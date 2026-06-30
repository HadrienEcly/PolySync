using System.Collections.Generic;

public interface IG2PEngine
{
    PhonemeQueue ConvertToPhonemes(string text, List<CharacterTimestamp> timestamps = null);
}
