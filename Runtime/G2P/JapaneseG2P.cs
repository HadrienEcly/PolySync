    using System.Collections.Generic;
    using UnityEngine;

    public class JapaneseG2P : IG2PEngine
    {
        public string Language => "ja";

        private readonly float consonantRatio;
        private readonly float fallbackVowelDuration;
        private readonly float fallbackConsonantDuration;
        private readonly float fallbackSilDuration;

        private static readonly Dictionary<string, string[]> MoraMap = new Dictionary<string, string[]>()
        {
            // Single-phoneme moras
            {"あ", new[]{"AA"}}, {"ア", new[]{"AA"}},
            {"い", new[]{"IY"}}, {"イ", new[]{"IY"}},
            {"う", new[]{"UW"}}, {"ウ", new[]{"UW"}},
            {"え", new[]{"EH"}}, {"エ", new[]{"EH"}},
            {"お", new[]{"OW"}}, {"オ", new[]{"OW"}},
            // Japanese moraic nasal. Use a distinct internal code to avoid conflict with English ARPABET N.
            {"ん", new[]{"N_JA"}}, {"ン", new[]{"N_JA"}},
            // Punctuation mapped to silence
            {"、", new[]{"SIL"}}, {"。", new[]{"SIL"}}, {"，", new[]{"SIL"}}, {"．", new[]{"SIL"}},

            // Two-phoneme moras
            {"か", new[]{"K","AA"}}, {"カ", new[]{"K","AA"}}, {"き", new[]{"K","IY"}}, {"キ", new[]{"K","IY"}}, {"く", new[]{"K","UW"}}, {"ク", new[]{"K","UW"}}, {"け", new[]{"K","EH"}}, {"ケ", new[]{"K","EH"}}, {"こ", new[]{"K","OW"}}, {"コ", new[]{"K","OW"}},
            {"さ", new[]{"S","AA"}}, {"サ", new[]{"S","AA"}}, {"し", new[]{"SH","IY"}}, {"シ", new[]{"SH","IY"}}, {"す", new[]{"S","UW"}}, {"ス", new[]{"S","UW"}}, {"せ", new[]{"S","EH"}}, {"セ", new[]{"S","EH"}}, {"そ", new[]{"S","OW"}}, {"ソ", new[]{"S","OW"}},
            {"た", new[]{"T","AA"}}, {"タ", new[]{"T","AA"}}, {"ち", new[]{"CH","IY"}}, {"チ", new[]{"CH","IY"}}, {"つ", new[]{"TS","UW"}}, {"ツ", new[]{"TS","UW"}}, {"て", new[]{"T","EH"}}, {"テ", new[]{"T","EH"}}, {"と", new[]{"T","OW"}}, {"ト", new[]{"T","OW"}},
            {"な", new[]{"N","AA"}}, {"ナ", new[]{"N","AA"}}, {"に", new[]{"N","IY"}}, {"ニ", new[]{"N","IY"}}, {"ぬ", new[]{"N","UW"}}, {"ヌ", new[]{"N","UW"}}, {"ね", new[]{"N","EH"}}, {"ネ", new[]{"N","EH"}}, {"の", new[]{"N","OW"}}, {"ノ", new[]{"N","OW"}},
            {"は", new[]{"HH","AA"}}, {"ハ", new[]{"HH","AA"}}, {"ひ", new[]{"HH","IY"}}, {"ヒ", new[]{"HH","IY"}}, {"ふ", new[]{"F","UW"}}, {"フ", new[]{"F","UW"}}, {"へ", new[]{"HH","EH"}}, {"ヘ", new[]{"HH","EH"}}, {"ほ", new[]{"HH","OW"}}, {"ホ", new[]{"HH","OW"}},
            {"ま", new[]{"M","AA"}}, {"マ", new[]{"M","AA"}}, {"み", new[]{"M","IY"}}, {"ミ", new[]{"M","IY"}}, {"む", new[]{"M","UW"}}, {"ム", new[]{"M","UW"}}, {"め", new[]{"M","EH"}}, {"メ", new[]{"M","EH"}}, {"も", new[]{"M","OW"}}, {"モ", new[]{"M","OW"}},
            {"や", new[]{"Y","AA"}}, {"ヤ", new[]{"Y","AA"}}, {"ゆ", new[]{"Y","UW"}}, {"ユ", new[]{"Y","UW"}}, {"よ", new[]{"Y","OW"}}, {"ヨ", new[]{"Y","OW"}},
            {"ら", new[]{"R","AA"}}, {"ラ", new[]{"R","AA"}}, {"り", new[]{"R","IY"}}, {"リ", new[]{"R","IY"}}, {"る", new[]{"R","UW"}}, {"ル", new[]{"R","UW"}}, {"れ", new[]{"R","EH"}}, {"レ", new[]{"R","EH"}}, {"ろ", new[]{"R","OW"}}, {"ロ", new[]{"R","OW"}},
            {"わ", new[]{"W","AA"}}, {"ワ", new[]{"W","AA"}}, {"を", new[]{"OW"}}, {"ヲ", new[]{"OW"}},
            {"が", new[]{"G","AA"}}, {"ガ", new[]{"G","AA"}}, {"ぎ", new[]{"G","IY"}}, {"ギ", new[]{"G","IY"}}, {"ぐ", new[]{"G","UW"}}, {"グ", new[]{"G","UW"}}, {"げ", new[]{"G","EH"}}, {"ゲ", new[]{"G","EH"}}, {"ご", new[]{"G","OW"}}, {"ゴ", new[]{"G","OW"}},
            {"ざ", new[]{"Z","AA"}}, {"ザ", new[]{"Z","AA"}}, {"じ", new[]{"ZH","IY"}}, {"ジ", new[]{"ZH","IY"}}, {"ず", new[]{"Z","UW"}}, {"ズ", new[]{"Z","UW"}}, {"ぜ", new[]{"Z","EH"}}, {"ゼ", new[]{"Z","EH"}}, {"ぞ", new[]{"Z","OW"}}, {"ゾ", new[]{"Z","OW"}},
            {"だ", new[]{"D","AA"}}, {"ダ", new[]{"D","AA"}}, {"ぢ", new[]{"ZH","IY"}}, {"ヂ", new[]{"ZH","IY"}}, {"づ", new[]{"Z","UW"}}, {"ヅ", new[]{"Z","UW"}}, {"で", new[]{"D","EH"}}, {"デ", new[]{"D","EH"}}, {"ど", new[]{"D","OW"}}, {"ド", new[]{"D","OW"}},
            {"ば", new[]{"B","AA"}}, {"バ", new[]{"B","AA"}}, {"び", new[]{"B","IY"}}, {"ビ", new[]{"B","IY"}}, {"ぶ", new[]{"B","UW"}}, {"ブ", new[]{"B","UW"}}, {"べ", new[]{"B","EH"}}, {"ベ", new[]{"B","EH"}}, {"ぼ", new[]{"B","OW"}}, {"ボ", new[]{"B","OW"}},
            {"ぱ", new[]{"P","AA"}}, {"パ", new[]{"P","AA"}}, {"ぴ", new[]{"P","IY"}}, {"ピ", new[]{"P","IY"}}, {"ぷ", new[]{"P","UW"}}, {"プ", new[]{"P","UW"}}, {"ぺ", new[]{"P","EH"}}, {"ペ", new[]{"P","EH"}}, {"ぽ", new[]{"P","OW"}}, {"ポ", new[]{"P","OW"}}
        };

        private static readonly Dictionary<string, string> SmallKanaMap = new Dictionary<string, string>()
        {
            {"ゃ", "AA"}, {"ャ", "AA"},
            {"ゅ", "UW"}, {"ュ", "UW"},
            {"ょ", "OW"}, {"ョ", "OW"},
            {"ぁ", "AA"}, {"ァ", "AA"},
            {"ぃ", "IY"}, {"ィ", "IY"},
            {"ぅ", "UW"}, {"ゥ", "UW"},
            {"ぇ", "EH"}, {"ェ", "EH"},
            {"ぉ", "OW"}, {"ォ", "OW"}
        };

        public JapaneseG2P(float consonantRatio = 0.35f,
                        float fallbackVowelDuration = 0.10f,
                        float fallbackConsonantDuration = 0.04f,
                        float fallbackSilDuration = 0.06f)
        {
            this.consonantRatio = consonantRatio;
            this.fallbackVowelDuration = fallbackVowelDuration;
            this.fallbackConsonantDuration = fallbackConsonantDuration;
            this.fallbackSilDuration = fallbackSilDuration;
        }

        public PhonemeQueue ConvertToPhonemes(string text, List<CharacterTimestamp> timestamps = null)
        {
            PhonemeQueue queue = new PhonemeQueue();
            if (string.IsNullOrEmpty(text))
                return queue;

            for (int i = 0; i < text.Length; i++)
            {
                string charStr = text[i].ToString();
                float charDuration = timestamps != null && i < timestamps.Count ? timestamps[i].Duration : -1f;

                // 1. Check if small kana -> compound handling
                if (SmallKanaMap.TryGetValue(charStr, out string smallVowel))
                {
                    if (queue.Count > 0)
                    {
                        Phoneme lastPhoneme = queue[queue.Count - 1];
                        lastPhoneme.arpabet = smallVowel;
                        lastPhoneme.duration += charDuration >= 0f ? charDuration : 0f;
                    }
                    continue;
                }

                // 2. Check if ー -> long vowel extension
                if (charStr == "ー")
                {
                    if (queue.Count > 0)
                    {
                        float dur = charDuration >= 0f ? charDuration : 0.08f;
                        queue[queue.Count - 1].duration += dur;
                    }
                    continue;
                }

                // 3. Check if っ/ッ -> gemination / held consonant.
                // it pre-holds the next consonant shape when possible.
                if (charStr == "っ" || charStr == "ッ")
                {
                    float dur = charDuration >= 0f ? charDuration : 0.04f;

                    if (TryGetFirstPhoneOfNextMora(text, i + 1, out string heldPhone))
                    {
                        queue.Enqueue(new Phoneme
                        {
                            arpabet = heldPhone,
                            duration = dur,
                            amplitude = 0.65f
                        });
                    }
                    else
                    {
                        queue.Enqueue(new Phoneme
                        {
                            arpabet = "SIL",
                            duration = dur,
                            amplitude = 0.0f
                        });
                    }

                    continue;
                }

                // 4 & 5 & 6. Punctuation -> emit SIL, Look up in mora dictionary -> emit 1 or 2 phonemes, Not found -> warning
                if (MoraMap.TryGetValue(charStr, out string[] phonemes))
                {
                    if (phonemes.Length == 1)
                    {
                        string arp = phonemes[0];
                        float dur;
                        if (charDuration >= 0f)
                        {
                            dur = charDuration;
                        }
                        else
                        {
                            dur = arp == "SIL" ? fallbackSilDuration : (arp == "N" ? fallbackVowelDuration : fallbackVowelDuration); // N treated as vowel dur
                        }
                        float amp = arp == "SIL" ? 0.0f : 1.0f;
                        queue.Enqueue(new Phoneme { arpabet = arp, duration = dur, amplitude = amp });
                    }
                    else if (phonemes.Length == 2)
                    {
                        float cDur, vDur;
                        if (charDuration >= 0f)
                        {
                            cDur = charDuration * consonantRatio;
                            vDur = charDuration * (1f - consonantRatio);
                        }
                        else
                        {
                            cDur = fallbackConsonantDuration;
                            vDur = fallbackVowelDuration;
                        }

                        queue.Enqueue(new Phoneme { arpabet = phonemes[0], duration = cDur, amplitude = 1.0f });
                        queue.Enqueue(new Phoneme { arpabet = phonemes[1], duration = vDur, amplitude = 1.0f });
                    }
                }
                else
                {
                    // Skip spaces entirely as requested by mapping 'space->[SIL]' in earlier instructions, but wasn't in the provided snippet above. Assuming it falls here or is added to map.
                    if (charStr == " " || charStr == "　")
                    {
                        float dur = charDuration >= 0f ? charDuration : fallbackSilDuration;
                        queue.Enqueue(new Phoneme { arpabet = "SIL", duration = dur, amplitude = 0.0f });
                    }
                    else
                    {
                        PolySyncDebug.LogWarning($"JapaneseG2P: Unrecognized character '{charStr}' skipped.");
                    }
                }
            }
            return queue;
        }
        /// <summary>
/// Looks ahead after a small tsu to find the next mora's first phone.
/// Used to represent gemination as a held consonant instead of a neutral silence.
/// </summary>
private static bool TryGetFirstPhoneOfNextMora(string text, int startIndex, out string phone)
{
    phone = null;

    if (string.IsNullOrEmpty(text))
        return false;

    for (int i = startIndex; i < text.Length; i++)
    {
        string charStr = text[i].ToString();

        // Skip long vowel marks and small kana during lookahead.
        if (charStr == "ー" || SmallKanaMap.ContainsKey(charStr))
            continue;

        if (MoraMap.TryGetValue(charStr, out string[] phones) && phones != null && phones.Length > 0)
        {
            string candidate = phones[0];

            if (!string.IsNullOrWhiteSpace(candidate) && candidate != "SIL")
            {
                phone = candidate;
                return true;
            }
        }

        // Stop at punctuation or unknown symbols.
        return false;
    }

    return false;
}
    }
