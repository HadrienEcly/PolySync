using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TMPro;

public class PhonemeVisualizer : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("The TextMeshPro component to display the original sentence.")]
    public TMP_Text sourceTextDisplay;
    
    [Tooltip("The TextMeshPro component to display the colored phoneme queue.")]
    public TMP_Text phonemeQueueDisplay;

    private Coroutine currentDisplayRoutine;

    /// <summary>
    /// Starts the visual playback using a read-only list of phonemes.
    /// </summary>
       // Add the durationScale parameter (defaults to 1.0f)
        // Add AudioSource syncSource
    public void PlayQueue(string sourceText, IReadOnlyList<Phoneme> phonemeList, AudioSource syncSource = null)
    {
        if (sourceTextDisplay != null) sourceTextDisplay.text = sourceText;
        if (phonemeQueueDisplay == null) return;

        if (currentDisplayRoutine != null) StopCoroutine(currentDisplayRoutine);

        // Pass down to routine
        currentDisplayRoutine = StartCoroutine(DisplayRoutine(phonemeList, syncSource));
    }

    // Add the float scale parameter here too
        private IEnumerator DisplayRoutine(IReadOnlyList<Phoneme> phonemes, AudioSource audioSource)
    {
        float timelinePosition = 0f;

        for (int i = 0; i < phonemes.Count; i++)
        {
            UpdatePhonemeDisplay(phonemes, i);
            
            // Advance the target end time for this phoneme
            timelinePosition += phonemes[i].duration;

            if (audioSource != null && audioSource.clip != null)
            {
                // Strict audio time tethering
                while (audioSource.isPlaying && audioSource.time < timelinePosition)
                    yield return null;
            }
            else
            {
                // Fallback for silent mode
                float t = Time.time;
                while (Time.time < t + phonemes[i].duration) yield return null;
            }
        }

        UpdatePhonemeDisplay(phonemes, -1);
        currentDisplayRoutine = null;
    }

    /// <summary>
    /// Updates the TextMeshPro display with colored phonemes, highlighting the active one.
    /// Now accepts IReadOnlyList to match the data source.
    /// </summary>
    private void UpdatePhonemeDisplay(IReadOnlyList<Phoneme> phonemes, int activeIndex)
    {
        string fullDisplay = "";

        for (int i = 0; i < phonemes.Count; i++)
        {
            string arpabet = phonemes[i].arpabet;
            
            // Strip stress numbers (e.g., AH0 -> AH) to find the base phoneme for coloring.
            string baseCode = new string(arpabet.Where(c => !char.IsDigit(c)).ToArray());
            
            // Determine the color using TMPro's rich text tags.
            string colorHex = GetColorForPhoneme(baseCode);
            string formattedToken = $"<color={colorHex}>{arpabet}</color>";

            // If this is the currently playing phoneme, add emphasis.
            if (i == activeIndex)
            {
                formattedToken = $"<u><b><size=130%>{formattedToken}</size></b></u>";
            }

            fullDisplay += formattedToken + " ";
        }

        phonemeQueueDisplay.text = fullDisplay.Trim();
    }

    /// <summary>
    /// Returns a hex color code for a given base phoneme.
    /// </summary>
    private string GetColorForPhoneme(string code)
    {
        if (!PhoneToVisemeNormalizer.TryGetViseme(code, out var visemeId))
            return "#FFFFFF";

        return visemeId switch
        {
            VisemeId.SIL => "#888888",

            VisemeId.A_OPEN or
            VisemeId.E_WIDE or
            VisemeId.I_CLOSE or
            VisemeId.O_ROUND or
            VisemeId.U_ROUND or
            VisemeId.U_UNROUNDED => "#FF6B6B",

            VisemeId.NASAL => "#C77DFF",

            _ => "#4ECDC4"
        };
    }
}