using UnityEngine;
using System.Collections.Generic;

public class PolySyncTagParser
{
    public class TaggedWord
    {
        public string content;
        public string tag;       // "r" for randomize, extensible later
        public float strength;   // default 1.0
    }

    public string CleanText;
    public List<TaggedWord> TaggedWords = new List<TaggedWord>();

    /// <summary>
    /// Parses "<r Pizza />" or "<r strength=0.5 Pizza />" from input.
    /// Returns a parser result with CleanText (sent to TTS) and TaggedWords.
    /// </summary>
    public static PolySyncTagParser Parse(string input)
    {
        var result = new PolySyncTagParser();
        var clean  = new System.Text.StringBuilder();

        // Regex: <tagName [strength=X] word />
      var regex = new System.Text.RegularExpressions.Regex(
        @"<(\w+)(?:\s+strength=([\d.]+))?\s+(.+?)\s*/>",
        System.Text.RegularExpressions.RegexOptions.Singleline);

        int lastIndex = 0;
        foreach (System.Text.RegularExpressions.Match match in regex.Matches(input))
        {
            // Append everything before this tag as-is
            clean.Append(input, lastIndex, match.Index - lastIndex);

            string tag      = match.Groups[1].Value;
            float  strength = match.Groups[2].Success
                ? float.Parse(match.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture)
                : 1f;
            string content     = match.Groups[3].Value;

            // Append the clean word (no tag) to the clean text
            clean.Append(content);

            result.TaggedWords.Add(new TaggedWord
            {
                content     = content,
                tag      = tag,
                strength = strength
            });

            lastIndex = match.Index + match.Length;
        }

        // Append remainder
        clean.Append(input, lastIndex, input.Length - lastIndex);
        result.CleanText = clean.ToString();

        return result;
    }
}