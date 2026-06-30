using UnityEngine;

// Structured response — usually comes from an LLM or a stub
// Modify in Assets/CloneReply.cs if you want to change the format of the response used

[System.Serializable]
public class CloneReply
{
    // Written text is the text that will be displayed in the UI, while spoken_text is what will be sent to the TTS. 
    // They can be the same, but this allows for flexibility
    // Use written text if you want to display a more human-friendly text in the UI,
    public string written_text;
    // Spoken text is the text that will be sent to the TTS. 
    // It is the written form of the speech. (1 = one, 私 = わたち) 
    // Using spoken text provide more control over the TTS output, and can help with pronunciation, especially for names, acronyms, or non-standard words.
    public string spoken_text; 
    
    // Not implemented yet, but you can use emotion and intensity to drive emotional blendshapes if your rig supports it.
    public string emotion;
    // Multiply the viseme amplitude, allowing to have more or less intense facial expressions.
    public float intensity;
}
