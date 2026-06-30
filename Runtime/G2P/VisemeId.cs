/// <summary>
/// Stable, language-agnostic visual mouth targets.
/// 
/// Important:
/// This enum is NOT a phoneme list.
/// It is the shared visual layer used by all languages.
/// 
/// Phone / ARPABET / IPA / Japanese phone codes
///     -> PhoneToVisemeNormalizer
///     -> VisemeId
///     -> VisemeProfile
///     -> VisemePose
/// </summary>
public enum VisemeId
{
    SIL,

    // Vowels
    A_OPEN,
    E_WIDE,
    I_CLOSE,
    O_ROUND,
    U_ROUND,
    U_UNROUNDED,

    // Consonants
    MBP,
    FV,
    TH,
    TDN,
    KG,
    SZ,
    SH_CH,
    L_R,
    W,
    Y,

    // Nasal / language-specific soft target.
    // Useful for French nasal vowels and Japanese moraic nasal.
    NASAL
}