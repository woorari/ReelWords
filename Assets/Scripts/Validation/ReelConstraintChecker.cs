using System.Collections.Generic;

namespace ReelWords.Validation
{
    /// <summary>
    /// Checks whether a set of reel letters can form the requested word,
    /// using multiset (frequency-map) matching so duplicate letters are handled correctly.
    /// Example: "reed" requires two E-entries in reelLetters.
    /// </summary>
    public static class ReelConstraintChecker
    {
        /// <summary>
        /// Returns true iff every character in <paramref name="word"/> can be satisfied
        /// by the available letters in <paramref name="reelLetters"/> (multiset).
        /// Comparison is case-insensitive.
        /// Returns true for an empty/null word (vacuously satisfied).
        /// Returns false for a null or empty reel array when word is non-empty.
        /// </summary>
        public static bool CanFormWord(char[] reelLetters, string word)
        {
            // Empty word: vacuously satisfiable.
            if (string.IsNullOrEmpty(word)) return true;

            // Build frequency map from available reel letters.
            // letterCount maps lowercase char → available count
            var letterCount = new Dictionary<char, int>();
            if (reelLetters != null)
            {
                foreach (char c in reelLetters)
                {
                    char lower = char.ToLowerInvariant(c);
                    if (letterCount.TryGetValue(lower, out int existing))
                        letterCount[lower] = existing + 1;
                    else
                        letterCount[lower] = 1;
                }
            }

            // Consume one count per character needed by the word.
            foreach (char c in word)
            {
                char lower = char.ToLowerInvariant(c);
                if (!letterCount.TryGetValue(lower, out int count) || count <= 0)
                    return false;
                letterCount[lower] = count - 1;
            }

            return true;
        }
    }
}
