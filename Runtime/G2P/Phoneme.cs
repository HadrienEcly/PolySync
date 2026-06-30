using UnityEngine;

// Un phonème dans la queue
public class Phoneme
{
    //Copy constructor for easy cloning (useful for speed adjustments)
    public Phoneme(Phoneme phoneme)
    {
        this.arpabet = phoneme.arpabet;
        this.duration = phoneme.duration;
        this.amplitude = phoneme.amplitude;
    }
    public Phoneme(string arpabet, float duration, float amplitude)
    {
        this.arpabet = arpabet;
        this.duration = duration;
        this.amplitude = amplitude;
    }
    public Phoneme() {}

    public string arpabet;       // Legacy name, need to migrate to phoneCode for clarity. This can be ARPABET, IPA, or a custom code depending on the source and language.

    /// <summary>
    /// New semantic name for the same data.
    /// Kept as an alias so the rest of the pipeline can migrate progressively.
    /// </summary>
    public string phoneCode
    {
        get => arpabet;
        set => arpabet = value;
    }
    public float duration;       // en secondes
    public float amplitude;      // modulée par l'émotion
}