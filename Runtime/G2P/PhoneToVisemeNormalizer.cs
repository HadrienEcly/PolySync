using System.Collections.Generic;
using System.Linq;
using System.Text;

/// <summary>
/// Centralized linguistic mapping:
/// phoneCode / ARPABET / IPA / Japanese internal phones -> Universal VisemeId.
///
/// This class is intentionally hardcoded and stable.
/// The model-specific artistic mapping stays in VisemeProfile:
/// VisemeId -> VisemePose.
/// </summary>
public static class PhoneToVisemeNormalizer
{
    private static readonly Dictionary<string, VisemeId> Map = new Dictionary<string, VisemeId>
    {
        // Silence / pauses
        { "SIL", VisemeId.SIL },
        { "PAU", VisemeId.SIL },
        { "SP",  VisemeId.SIL },
        { "_",   VisemeId.SIL },

        // --------------------------------------------------------------------
        // English ARPABET vowels
        // --------------------------------------------------------------------
        { "AA", VisemeId.A_OPEN },
        { "AE", VisemeId.A_OPEN },
        { "AH", VisemeId.A_OPEN },
        { "AW", VisemeId.A_OPEN },
        { "AY", VisemeId.A_OPEN },

        { "EH", VisemeId.E_WIDE },
        { "EY", VisemeId.E_WIDE },

        { "IH", VisemeId.I_CLOSE },
        { "IY", VisemeId.I_CLOSE },

        { "AO", VisemeId.O_ROUND },
        { "OW", VisemeId.O_ROUND },
        { "OY", VisemeId.O_ROUND },

        { "UH", VisemeId.U_ROUND },
        { "UW", VisemeId.U_ROUND },

        // R-colored vowel. Visually closer to R/L than a pure vowel.
        { "ER", VisemeId.L_R },

        // --------------------------------------------------------------------
        // English ARPABET consonants
        // --------------------------------------------------------------------
        { "P",  VisemeId.MBP },
        { "B",  VisemeId.MBP },
        { "M",  VisemeId.MBP },

        { "F",  VisemeId.FV },
        { "V",  VisemeId.FV },

        { "TH", VisemeId.TH },
        { "DH", VisemeId.TH },

        { "T",  VisemeId.TDN },
        { "D",  VisemeId.TDN },
        { "N",  VisemeId.TDN },

        { "K",  VisemeId.KG },
        { "G",  VisemeId.KG },
        { "NG", VisemeId.KG },

        { "S",  VisemeId.SZ },
        { "Z",  VisemeId.SZ },
        { "TS", VisemeId.SZ },

        { "SH", VisemeId.SH_CH },
        { "ZH", VisemeId.SH_CH },
        { "CH", VisemeId.SH_CH },
        { "JH", VisemeId.SH_CH },

        { "L",  VisemeId.L_R },
        { "R",  VisemeId.L_R },

        { "W",  VisemeId.W },
        { "Y",  VisemeId.Y },

        // H is usually weak visually. Keep it near silence.
        { "HH", VisemeId.SIL },

        // --------------------------------------------------------------------
        // IPA vowels
        // --------------------------------------------------------------------
        { "a", VisemeId.A_OPEN },
        { "ɑ", VisemeId.A_OPEN },
        { "æ", VisemeId.A_OPEN },
        { "ɐ", VisemeId.A_OPEN },
        { "ə", VisemeId.A_OPEN },

        { "e", VisemeId.E_WIDE },
        { "ɛ", VisemeId.E_WIDE },

        { "i", VisemeId.I_CLOSE },
        { "ɪ", VisemeId.I_CLOSE },

        { "o", VisemeId.O_ROUND },
        { "ɔ", VisemeId.O_ROUND },

        { "u", VisemeId.U_ROUND },
        { "ʊ", VisemeId.U_ROUND },

        // French rounded front vowels.
        { "y", VisemeId.U_ROUND },
        { "ø", VisemeId.U_ROUND },
        { "œ", VisemeId.U_ROUND },

        // Japanese /u/ is usually [ɯ], visually much less rounded than English /u/.
        { "ɯ", VisemeId.U_UNROUNDED },

        // French nasal vowels.
        { "ɑ̃", VisemeId.NASAL },
        { "ɔ̃", VisemeId.NASAL },
        { "ɛ̃", VisemeId.NASAL },
        { "œ̃", VisemeId.NASAL },

        // --------------------------------------------------------------------
        // IPA consonants
        // --------------------------------------------------------------------
        { "p", VisemeId.MBP },
        { "b", VisemeId.MBP },
        { "m", VisemeId.MBP },

        { "f", VisemeId.FV },
        { "v", VisemeId.FV },
        { "ɸ", VisemeId.FV },

        { "θ", VisemeId.TH },
        { "ð", VisemeId.TH },

        { "t", VisemeId.TDN },
        { "d", VisemeId.TDN },
        { "n", VisemeId.TDN },

        { "k", VisemeId.KG },
        { "g", VisemeId.KG },
        { "ŋ", VisemeId.KG },

        { "s", VisemeId.SZ },
        { "z", VisemeId.SZ },
        { "ts", VisemeId.SZ },

        { "ʃ", VisemeId.SH_CH },
        { "ʒ", VisemeId.SH_CH },
        { "tʃ", VisemeId.SH_CH },
        { "dʒ", VisemeId.SH_CH },
        { "ɕ", VisemeId.SH_CH },
        { "tɕ", VisemeId.SH_CH },

        { "l", VisemeId.L_R },
        { "ɹ", VisemeId.L_R },
        { "ɾ", VisemeId.L_R },
        { "ʁ", VisemeId.L_R },

        { "w", VisemeId.W },
        { "j", VisemeId.Y },

        // Japanese moraic nasal. Do not use plain "N" for this,
        // because English ARPABET "N" already maps to TDN.
        { "N_JA", VisemeId.NASAL },
        { "MORAIC_N", VisemeId.NASAL }
    };

    public static bool TryGetViseme(string phoneCode, out VisemeId visemeId)
    {
        visemeId = VisemeId.SIL;

        string key = NormalizePhoneCode(phoneCode);
        if (string.IsNullOrEmpty(key))
            return false;

        // Exact lookup first. This preserves IPA lowercase symbols like "y".
        if (Map.TryGetValue(key, out visemeId))
            return true;

        // ARPABET fallback.
        string upper = key.ToUpperInvariant();
        if (Map.TryGetValue(upper, out visemeId))
            return true;

        return false;
    }

    public static bool IsSilence(string phoneCode)
    {
        return TryGetViseme(phoneCode, out var visemeId) && visemeId == VisemeId.SIL;
    }

    public static bool IsLikelyConsonant(string phoneCode)
    {
        if (!TryGetViseme(phoneCode, out var visemeId))
            return true;

        return visemeId is not (
            VisemeId.SIL or
            VisemeId.A_OPEN or
            VisemeId.E_WIDE or
            VisemeId.I_CLOSE or
            VisemeId.O_ROUND or
            VisemeId.U_ROUND or
            VisemeId.U_UNROUNDED or
            VisemeId.NASAL
        );
    }

    private static string NormalizePhoneCode(string phoneCode)
    {
        if (string.IsNullOrWhiteSpace(phoneCode))
            return string.Empty;

        // Normalize composed/decomposed IPA diacritics, useful for nasal vowels.
        string normalized = phoneCode.Trim().Normalize(NormalizationForm.FormC);

        // Strip ARPABET stress numbers: AH0 -> AH, EY1 -> EY.
        normalized = new string(normalized.Where(c => !char.IsDigit(c)).ToArray());

        return normalized;
    }
}