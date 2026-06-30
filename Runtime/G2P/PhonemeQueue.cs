using System.Collections.Generic;
using System.Linq;

/// <summary>
/// A non-destructive queue of phonemes. Can be safely read by multiple consumers.
/// It internally uses a List to allow for indexed access and non-destructive iteration.
/// </summary>
public class PhonemeQueue
{
    // Use a List internally to allow for non-destructive reading.
    private readonly List<Phoneme> phonemes = new List<Phoneme>();
    private int readPosition = 0; // For traditional Dequeue/Peek operations.

    // --- Properties ---
    public int Count => phonemes.Count;
    public bool IsEmpty => phonemes.Count == 0;
    
    /// <summary>
    /// Optional: Stores the number of phonemes added for each word, allowing exact
    /// word-level alignment later without guessing the boundaries.
    /// </summary>
    public List<int> WordPhonemeCounts { get; } = new List<int>();

    /// <summary>
    /// Allows read-only access to phonemes by index (e.g., queue[i]).
    /// </summary>
    public Phoneme this[int index] => phonemes[index];

    // --- Methods ---

    /// <summary>
    /// Adds a phoneme to the end of the queue.
    /// </summary>
    public void Enqueue(Phoneme phoneme)
    {
        if (phoneme != null && !string.IsNullOrEmpty(phoneme.arpabet))
        {
            phonemes.Add(phoneme);
        }
    }

    /// <summary>
    /// Consumes and returns the next phoneme in the sequence.
    /// This is a destructive read.
    /// </summary>
    public Phoneme Dequeue()
    {
        if (readPosition < phonemes.Count)
        {
            return phonemes[readPosition++];
        }
        return null; // Queue is fully consumed.
    }

    /// <summary>
    /// Returns the next phoneme without consuming it.
    /// </summary>
    public Phoneme Peek()
    {
        if (readPosition < phonemes.Count)
        {
            return phonemes[readPosition];
        }
        return null;
    }

    /// <summary>
    /// Clears all phonemes from the queue and resets its read position.
    /// </summary>
    public void Clear()
    {
        phonemes.Clear();
        readPosition = 0;
    }

    /// <summary>
    /// Resets the read position for Dequeue/Peek operations, allowing the queue to be consumed again.
    /// </summary>
    public void ResetReadPosition()
    {
        readPosition = 0;
    }

    /// <summary>
    /// Returns the internal list for consumers that need a complete, non-destructive snapshot.
    /// </summary>
    public IReadOnlyList<Phoneme> AsReadOnlyList()
    {
        return phonemes.AsReadOnly();
    }

    public override string ToString()
    {
        return string.Join(", ", phonemes.Select(p => p.arpabet));
    }
}