using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Aligns a PhonemeQueue to real audio timing using character-level timestamps
/// returned by ElevenLabs (online mode), or falls back to proportional scaling
/// when timestamps are unavailable (offline mode).
///
/// Online alignment is language-aware:
///   - Japanese : character-level, nearly 1-to-1.  Each source character maps
///                to 1 or 2 phoneme slots whose combined duration is pinned to
///                the real timestamp window.  Gaps between windows become SIL.
///   - English  : Create word windows from consecutive character timestamps, then distribute each
///                word's phonemes proportionally within its window.  
///   - French   : TODO — proportional scaling used until word-boundary logic is
///                implemented.
/// </summary>
public static class SyncMerger
{
    // =========================================================================
    // Public entry point
    // =========================================================================

    /// <param name="queue">Phonemes produced by the language-specific G2P engine.</param>
    /// <param name="ttsResult">Audio clip + optional ElevenLabs timestamps.</param>
    /// <param name="language">Which language strategy to use for online alignment.</param>
    public static List<Phoneme> Align(PhonemeQueue queue, TTSResult ttsResult, Language language = Language.English)
    {
        bool hasTimestamps = ttsResult.timestamps != null
                          && ttsResult.timestamps.Count > 0
                          && !string.IsNullOrEmpty(ttsResult.text);

        if (hasTimestamps)
        {
            float clipLength = ttsResult.clip != null ? ttsResult.clip.length : -1f;

            switch (language)
            {
                case Language.Japanese:
                    return AlignJapanese(queue, ttsResult.text, ttsResult.timestamps, clipLength);
                case Language.English:
                    return AlignEnglish(queue, ttsResult.text, ttsResult.timestamps, clipLength);
                case Language.French:
                    return AlignFrench(queue, ttsResult.text, ttsResult.timestamps, clipLength);
                default:
                    PolySyncDebug.LogWarning("SyncMerger: No alignment strategy for language " + language + " – falling back to proportional scaling.");
                    float realDuration = ttsResult.timestamps[ttsResult.timestamps.Count - 1].EndTime;
                    return AlignProportional(queue, realDuration);
                    
            }
        }
        else if (ttsResult.clip != null)
        {
            // Offline mode — no timestamps; scale everything to clip length.
            return AlignProportional(queue, ttsResult.clip.length);
        }

        // Nothing to align against; return a plain copy.
        return CopyQueue(queue);
    }

    // =========================================================================
    // Japanese — character-level alignment
    // =========================================================================
    //
    // JapaneseG2P walks the source text character by character and emits phoneme
    // slots according to the following rules (mirrored here so we know how many
    // slots to consume per character):
    //
    //   っ / ッ        →  1 SIL   (geminate / glottal stop)
    //   ー             →  0 slots (extends the previous phoneme's duration)
    //   Small kana     →  0 slots (mutates previous phoneme's arpabet & duration)
    //   Single-phoneme mora (あ/ん/SIL punctuation …)  →  1 slot
    //   CV mora (か/さ/た … voiced/semi-voiced rows)    →  2 slots
    //   Space / 　     →  1 SIL slot
    //   Unrecognised   →  0 slots (G2P logs a warning and skips)
    //
    // For each character we consume the matching number of slots from `queue`,
    // replace their durations with the real timestamp window, and write them into
    // the output list.  Gaps between consecutive timestamp windows (pauses, breath
    // groups) become injected SIL phonemes so the face stops moving naturally.
    // =========================================================================

    private static List<Phoneme> AlignJapanese(
        PhonemeQueue            queue,
        string                  text,
        List<CharacterTimestamp> timestamps,
        float                   clipLength)
    {
        List<Phoneme>          result = new List<Phoneme>();
        IReadOnlyList<Phoneme> src    = queue.AsReadOnlyList();
        int queueCursor = 0;
        int tsIndex     = 0;

        for (int textIndex = 0; textIndex < text.Length && tsIndex < timestamps.Count; textIndex++)
        {
            string             ch = text[textIndex].ToString();
            CharacterTimestamp ts = timestamps[tsIndex];

            // ── Inject SIL for gaps before the timestamp window (including initial silence). ─────
            float prevEnd = tsIndex > 0 ? timestamps[tsIndex - 1].EndTime : 0f;
            float gap     = ts.StartTime - prevEnd;
            if (gap > 0.01f)
            {
                result.Add(new Phoneme { arpabet = "SIL", duration = gap, amplitude = 0f });
            }

            // ── ー : long-vowel extender — no new queue slot ──────────────────
            if (ch == "ー")
            {
                if (result.Count > 0)
                    result[result.Count - 1].duration += ts.Duration;
                tsIndex++;
                continue;
            }

            // ── Small kana : compound-vowel correction — no new queue slot ────
            if (IsSmallKana(ch))
            {
                if (result.Count > 0)
                {
                    result[result.Count - 1].arpabet   = SmallKanaToVowel(ch);
                    result[result.Count - 1].duration += ts.Duration;
                }
                tsIndex++;
                continue;
            }

            // ── っ / ッ : geminate stop → 1 SIL slot ──────────────────────────
            if (ch == "っ" || ch == "ッ")
            {
                ConsumeSrc(src, ref queueCursor); // discard the slot G2P emitted
                result.Add(new Phoneme { arpabet = "SIL", duration = ts.Duration, amplitude = 0f });
                tsIndex++;
                continue;
            }

            // ── Space → 1 SIL slot ────────────────────────────────────────────
            if (ch == " " || ch == "\u3000")
            {
                ConsumeSrc(src, ref queueCursor);
                result.Add(new Phoneme { arpabet = "SIL", duration = ts.Duration, amplitude = 0f });
                tsIndex++;
                continue;
            }

            // ── Standard mora look-up ─────────────────────────────────────────
            int slots = JapanesePhonemesForChar(ch);

            switch (slots)
            {
                case 0:
                    // Unrecognised character — G2P emitted nothing; skip timestamp.
                    tsIndex++;
                    break;

                case 1:
                {
                    Phoneme p = ConsumeSrc(src, ref queueCursor);
                    if (p != null)
                    {
                        result.Add(new Phoneme
                        {
                            arpabet   = p.arpabet,
                            duration  = ts.Duration,
                            amplitude = p.amplitude
                        });
                    }
                    tsIndex++;
                    break;
                }

                case 2:
                {
                    // Consonant + vowel.  Use the same ratio JapaneseG2P uses by
                    // default (0.35 / 0.65).  If you made it configurable, thread
                    // it in here as well.
                    const float kConsonantRatio = 0.35f;

                    Phoneme consonant = ConsumeSrc(src, ref queueCursor);
                    Phoneme vowel     = ConsumeSrc(src, ref queueCursor);

                    if (consonant != null)
                    {
                        float cDur = ts.Duration * kConsonantRatio;
                        float vDur = ts.Duration * (1f - kConsonantRatio);

                        result.Add(new Phoneme
                        {
                            arpabet   = consonant.arpabet,
                            duration  = cDur,
                            amplitude = consonant.amplitude
                        });

                        // If the vowel slot was somehow missing from the queue,
                        // still emit it with the remaining duration.
                        string vowelArp = vowel?.arpabet ?? "AA";
                        float  vowelAmp = vowel?.amplitude ?? 1f;
                        result.Add(new Phoneme
                        {
                            arpabet   = vowelArp,
                            duration  = vDur,
                            amplitude = vowelAmp
                        });
                    }

                    tsIndex++;
                    break;
                }
            }
        }

        // ── Trailing SIL after the last spoken character ──────────────────────
        // If the AudioClip is longer than the last timestamp's EndTime (e.g. a
        // moment of room-tone at the end), fill the remainder with SIL so the
        // face settles back to neutral cleanly.
        if (timestamps.Count > 0 && clipLength > 0f)
        {
            float lastEnd    = timestamps[timestamps.Count - 1].EndTime;
            float trailingGap = clipLength - lastEnd;
            if (trailingGap > 0.01f)
            {
                result.Add(new Phoneme { arpabet = "SIL", duration = trailingGap, amplitude = 0f });
            }
        }

        return result;
    }
    // =========================================================================
    // English Alignment
    // =========================================================================
    //
    // Strategy:
    //   1. Group ElevenLabs character timestamps into word windows by splitting
    //      on space characters. Each word gets a start time and end time.
    //   2. For each word, consume the phonemes that EnglishG2P produced for it
    //      from the PhonemeQueue. Distribute them within the word's time window
    //      proportionally using their theoretical durations as weights — so a
    //      long vowel still gets more time than a stop consonant within the word.
    //   3. Gaps between word windows (pauses) become SIL phonemes.
    //   4. Punctuation tokens (. , ! ?) produce no phonemes in EnglishG2P, so
    //      they are skipped during word grouping.
    //
    // =========================================================================

    private static List<Phoneme> AlignEnglish(
        PhonemeQueue             queue,
        string                   text,
        List<CharacterTimestamp> timestamps,
        float                    clipLength)
    {
        // ── Step 1 : Build word windows from character timestamps ─────────────
        // A word window is the contiguous span of non-space characters, with
        // its start time = first character start, end time = last character end.
        var wordWindows = BuildEnglishWordWindows(text, timestamps);

        // ── Step 2 : Build a word → phoneme list map from the G2P queue ───────
        // EnglishG2P processes the text word by word in the same order as the
        // tokenizer. We replay that tokenization here to know how many phonemes
        // belong to each word, then consume them from the queue in order.
        char[] separators = { ' ', '\t', '\n', '\r', '.', ',', ';', '!', '?', ':', '(', ')', '"', '\'' };
        string[] words = text.Split(separators, System.StringSplitOptions.RemoveEmptyEntries);

        IReadOnlyList<Phoneme> src = queue.AsReadOnlyList();
        int queueCursor = 0;

        // Pre-group phonemes per word by consuming the queue in order.
        // The queue was built by EnglishG2P in the same word order.
        var phonemesPerWord = new List<List<Phoneme>>();

        if (queue.WordPhonemeCounts != null && queue.WordPhonemeCounts.Count > 0)
        {
            int wordIdx = 0;
            foreach (string word in words)
            {
                var group = new List<Phoneme>();
                int expectedCount = wordIdx < queue.WordPhonemeCounts.Count ? queue.WordPhonemeCounts[wordIdx] : 0;
                
                for (int i = 0; i < expectedCount && queueCursor < src.Count; i++)
                    group.Add(src[queueCursor++]);

                phonemesPerWord.Add(group);
                wordIdx++;
            }
        }
        else
        {
            foreach (string word in words)
            {
                var group = new List<Phoneme>();

                // Consume phonemes that belong to this word.
                // EnglishG2P adds phonemes until the word is exhausted, then adds
                // an inter-word duration extension to the last phoneme (not a SIL slot).
                // We consume until we hit the next word boundary by tracking how many
                // phonemes CMUdict would produce for this word.
                int expectedCount = CountPhonemesForWord(word, src, queueCursor);
                for (int i = 0; i < expectedCount && queueCursor < src.Count; i++)
                    group.Add(src[queueCursor++]);

                phonemesPerWord.Add(group);
            }
        }

        // ── Step 3 : Align each word's phonemes to its time window ───────────
        List<Phoneme> result = new List<Phoneme>();
        int wordIndex = 0;

        foreach (var window in wordWindows)
        {
            // Inject SIL for gaps before the window (including initial silence).
            float prevEnd = result.Count > 0 ? GetResultEndTime(result) : 0f;
            float gap = window.startTime - prevEnd;
            if (gap > 0.01f)
            {
                result.Add(new Phoneme { arpabet = "SIL", duration = gap, amplitude = 0f });
            }

            if (wordIndex >= phonemesPerWord.Count)
                break;

            List<Phoneme> wordPhonemes = phonemesPerWord[wordIndex];
            wordIndex++;

            if (wordPhonemes.Count == 0)
                continue;

            float wordDuration = window.endTime - window.startTime;

            if (wordPhonemes.Count == 1)
            {
                // Single phoneme word — give it the full window.
                result.Add(new Phoneme
                {
                    arpabet   = wordPhonemes[0].arpabet,
                    duration  = wordDuration,
                    amplitude = wordPhonemes[0].amplitude
                });
            }
            else
            {
                // Multiple phonemes distribute proportionally using theoretical
                // durations as weights so phoneme class ratios are preserved.
                float totalTheoreticalDuration = 0f;
                foreach (var p in wordPhonemes)
                    totalTheoreticalDuration += p.duration;

                // Fallback: If total is 0, evenly distribute them
                bool useFallback = totalTheoreticalDuration <= 0f;
                if (useFallback)
                    totalTheoreticalDuration = wordPhonemes.Count;

                float totalWeight = 0f;
                foreach (var p in wordPhonemes)
                {
                    totalWeight += GetEnglishTimingWeight(p.arpabet);
                }

                if (totalWeight <= 0f)
                    totalWeight = wordPhonemes.Count;

                foreach (var p in wordPhonemes)
                {
                    float weight = GetEnglishTimingWeight(p.arpabet) / totalWeight;

                    result.Add(new Phoneme
                    {
                        arpabet = p.arpabet,
                        duration = wordDuration * weight,
                        amplitude = p.amplitude
                    });
                }
            }
        }

        // ── Step 4 : Trailing SIL to fill to clip length ──────────────────────
        if (timestamps.Count > 0 && clipLength > 0f)
        {
            float lastEnd     = timestamps[timestamps.Count - 1].EndTime;
            float trailingGap = clipLength - lastEnd;
            if (trailingGap > 0.01f)
                result.Add(new Phoneme { arpabet = "SIL", duration = trailingGap, amplitude = 0f });
        }
        
        return result;
    }
    // =========================================================================
    // French Alignment
    // =========================================================================
    // Same Strategy as English for now
    // As the french and English language are similar, we can use the same alignment strategy for now.

    private static List<Phoneme> AlignFrench(
        PhonemeQueue queue,
        string text,
        List<CharacterTimestamp> timestamps,
        float clipLength)
    {
        return AlignEnglish(queue, text, timestamps, clipLength);
    }
    // ── Word window data structure ────────────────────────────────────────────

    private struct WordWindow
    {
        public string text;
        public float  startTime;
        public float  endTime;
    }

    /// <summary>
    /// Groups consecutive non-space character timestamps into word windows.
    /// Space characters are treated as separators and their duration becomes
    /// a gap that AlignEnglish converts into a SIL phoneme.
    /// </summary>
    private static List<WordWindow> BuildEnglishWordWindows(
        string                   text,
        List<CharacterTimestamp> timestamps)
    {
        var windows = new List<WordWindow>();

        bool inWord     = false;
        int  wordStart  = -1;
        var  wordChars  = new System.Text.StringBuilder();

        for (int i = 0; i < timestamps.Count; i++)
        {
            char c = timestamps[i].Character;

            bool isSeparator = c == ' ' || c == '\t' || c == '\n' || c == '\r'
                            || c == '.' || c == ',' || c == ';' || c == '!'
                            || c == '?' || c == ':' || c == '(' || c == ')'
                            || c == '"' || c == '\'';

            if (!isSeparator)
            {
                if (!inWord)
                {
                    inWord    = true;
                    wordStart = i;
                    wordChars.Clear();
                }
                wordChars.Append(c);
            }
            else
            {
                if (inWord)
                {
                    windows.Add(new WordWindow
                    {
                        text      = wordChars.ToString(),
                        startTime = timestamps[wordStart].StartTime,
                        endTime   = timestamps[i - 1].EndTime
                    });
                    inWord = false;
                }
            }
        }

        // Flush the last word if text ends without a trailing separator.
        if (inWord && wordStart >= 0)
        {
            windows.Add(new WordWindow
            {
                text      = wordChars.ToString(),
                startTime = timestamps[wordStart].StartTime,
                endTime   = timestamps[timestamps.Count - 1].EndTime
            });
        }

        return windows;
    }

    /// <summary>
    /// Counts how many phonemes are in the queue starting at cursor for the given word.
    /// This replays the same CMUdict logic EnglishG2P uses so we know exactly how
    /// many queue slots to consume per word without re-running the G2P engine.
    /// </summary>
    private static int CountPhonemesForWord(
        string                 word,
        IReadOnlyList<Phoneme> src,
        int                    cursor)
    {
        // Walk forward from cursor, counting phonemes that are not SIL,
        // until we find a natural break. Since EnglishG2P never emits SIL
        // mid-word (only extends the last phoneme duration), every phoneme
        // from cursor until the next word's first phoneme belongs to this word.
        //
        // The safest heuristic without re-running CMUdict: count phonemes
        // greedily until the accumulated theoretical duration exceeds a word-
        // length estimate, or until we reach the queue end.
        //
        // A cleaner approach: re-lookup the word in CMUdict here. Since we
        // don't have access to the lexicon from SyncMerger, we estimate by
        // the number of vowel nuclei (syllables) × average phonemes per syllable.
        // For English, average phonemes per word ≈ 3.5. We count consonant
        // clusters around each vowel.

        int count = 0;
        int i     = cursor;

        while (i < src.Count)
        {
            string arp = src[i].arpabet;

            // A SIL in the queue at this position means EnglishG2P used
            // mapSilenceToViseme mode — it marks a word boundary.
            if (arp == "SIL")
            {
                count++; // consume the SIL as part of this word's group
                i++;
                break;
            }

            count++;
            i++;

            // Heuristic word-end detection: stop after a sequence that ends
            // with a vowel or sonorant followed by any consonant — i.e. a
            // closed syllable. For open syllables (vowel-final words like
            // "oh", "yeah") we stop after the final vowel.
            // This is approximate — the proportional distribution within
            // the word window absorbs small errors.
            if (count >= 2 && IsWordBoundaryHeuristic(src, cursor, i))
                break;
        }

        return Mathf.Max(1, count);
    }

    /// <summary>
    /// Simple heuristic: a word boundary is likely after we have consumed
    /// at least one vowel and the next phoneme in the queue appears to start
    /// a new syllable onset (i.e. a consonant after a vowel or after a coda).
    /// This is intentionally loose — the proportional distribution within each
    /// word window tolerates small over/under-consumption.
    /// </summary>
    private static bool IsWordBoundaryHeuristic(
        IReadOnlyList<Phoneme> src,
        int                    wordStart,
        int                    cursor)
    {
        if (cursor >= src.Count) return true;
        if (cursor - wordStart > 8) return true; // safety cap — no English word has >8 phonemes

        bool seenVowel = false;
        for (int i = wordStart; i < cursor; i++)
        {
            if (IsVowelArpabet(src[i].arpabet))
            {
                seenVowel = true;
                break;
            }
        }

        return seenVowel && IsConsonantArpabet(src[cursor].arpabet);
    }

    private static bool IsVowelArpabet(string arp)
    {
        return arp is "AA" or "AE" or "AH" or "AO" or "AW" or "AY"
                or "EH" or "ER" or "EY" or "IH" or "IY"
                or "OW" or "OY" or "UH" or "UW";
    }

    private static bool IsConsonantArpabet(string arp)
    {
        return !IsVowelArpabet(arp) && arp != "SIL";
    }

    private static float GetResultEndTime(List<Phoneme> result)
    {
        float t = 0f;
        foreach (var p in result)
            t += p.duration;
        return t;
    }

    private static float GetLastEndTime(List<Phoneme> result)
    {
        return GetResultEndTime(result);
    }
        // =========================================================================
        // Proportional scaling — offline fallback and temporary English / French path
        // =========================================================================

        private static List<Phoneme> AlignProportional(PhonemeQueue queue, float targetDuration)
        {
            List<Phoneme> result = CopyQueue(queue);
            ScaleProportionally(result, targetDuration);
            return result;
        }

        private static void ScaleProportionally(List<Phoneme> phonemes, float targetDuration)
        {
            float total = 0f;
            for (int i = 0; i < phonemes.Count; i++)
                total += phonemes[i].duration;

            if (total <= 0f) return;

            float scale = targetDuration / total;
            for (int i = 0; i < phonemes.Count; i++)
                phonemes[i].duration *= scale;
        }

    // =========================================================================
    // Shared utilities
    // =========================================================================

    /// <summary>
    /// Returns how many PhonemeQueue slots JapaneseG2P would emit for <paramref name="ch"/>.
    /// Characters handled specially before reaching this method (っ, ー, small kana,
    /// spaces) must NOT be passed here.
    /// </summary>
    private static int JapanesePhonemesForChar(string ch)
    {
        if (ch.Length != 1) return 0;
        char c = ch[0];

        // Punctuation mapped to SIL in MoraMap → 1 slot.
        if (c == '、' || c == '。' || c == '，' || c == '．') return 1;

        // Single-phoneme pure-vowel / nasal moras.
        if (c == 'あ' || c == 'ア' ||
            c == 'い' || c == 'イ' ||
            c == 'う' || c == 'ウ' ||
            c == 'え' || c == 'エ' ||
            c == 'お' || c == 'オ' ||
            c == 'ん' || c == 'ン' ||
            c == 'を' || c == 'ヲ') return 1;

        // Any remaining hiragana (U+3041–U+3096) or katakana (U+30A1–U+30F6)
        // in the standard size — these are all CV moras → 2 slots.
        bool isHiragana = c >= '\u3041' && c <= '\u3096';
        bool isKatakana = c >= '\u30A1' && c <= '\u30F6';
        if (isHiragana || isKatakana) return 2;

        // ASCII or other characters not in MoraMap → 0.
        return 0;
    }

    private static bool IsSmallKana(string ch)
    {
        return ch == "ゃ" || ch == "ャ" ||
               ch == "ゅ" || ch == "ュ" ||
               ch == "ょ" || ch == "ョ" ||
               ch == "ぁ" || ch == "ァ" ||
               ch == "ぃ" || ch == "ィ" ||
               ch == "ぅ" || ch == "ゥ" ||
               ch == "ぇ" || ch == "ェ" ||
               ch == "ぉ" || ch == "ォ";
    }

    private static string SmallKanaToVowel(string ch)
    {
        return ch switch
        {
            "ゃ" or "ャ" or "ぁ" or "ァ" => "AA",
            "ゅ" or "ュ" or "ぅ" or "ゥ" => "UW",
            "ょ" or "ョ" or "ぉ" or "ォ" => "OW",
            "ぃ" or "ィ"                  => "IY",
            "ぇ" or "ェ"                  => "EH",
            _                            => "AA"
        };
    }
    private static bool IsBilabialClosure(string arpabet)
{
    return arpabet == "P" || arpabet == "B" || arpabet == "M";
}

    /// <summary>Safe queue consume — returns null (with a warning) when exhausted.</summary>
    private static Phoneme ConsumeSrc(IReadOnlyList<Phoneme> src, ref int cursor)
    {
        if (cursor < src.Count)
            return src[cursor++];

        PolySyncDebug.LogWarning("SyncMerger: PhonemeQueue exhausted before all timestamps were consumed. "
                       + "Check that TTSResult.text matches the text passed to the G2P engine.");
        return null;
    }

    private static List<Phoneme> CopyQueue(PhonemeQueue queue)
    {
        IReadOnlyList<Phoneme> src  = queue.AsReadOnlyList();
        List<Phoneme>          copy = new List<Phoneme>(src.Count);
        for (int i = 0; i < src.Count; i++)
            copy.Add(new Phoneme { arpabet = src[i].arpabet, duration = src[i].duration, amplitude = src[i].amplitude });
        return copy;
    }
    private static float GetEnglishTimingWeight(string arpabet)
{
    if (IsVowelArpabet(arpabet))
        return 2.0f;

    switch (arpabet)
    {
        case "P":
        case "B":
        case "T":
        case "D":
        case "K":
        case "G":
            return 0.55f;

        case "F":
        case "V":
        case "TH":
        case "DH":
        case "S":
        case "Z":
        case "SH":
        case "ZH":
        case "CH":
        case "JH":
            return 0.9f;

        case "M":
        case "N":
        case "NG":
        case "L":
        case "R":
        case "W":
        case "Y":
        case "HH":
            return 1.1f;

        case "SIL":
            return 1.0f;

        default:
            return 1.0f;
    }
}
}