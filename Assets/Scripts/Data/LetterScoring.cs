using System;
using UnityEngine;

namespace ReelWords.Data
{
    /// <summary>
    /// Maps letters to point values (Scrabble-style).
    /// Populate scores[] in the Inspector or via the CreateReelAssets editor script.
    /// </summary>
    [CreateAssetMenu(fileName = "LetterScoring", menuName = "ReelWords/Letter Scoring")]
    public class LetterScoring : ScriptableObject
    {
        [Serializable]
        public struct LetterScore
        {
            public char letter;
            public int score;
        }

        [Tooltip("Per-letter score table. Case-insensitive lookup via GetScore.")]
        public LetterScore[] scores;

        /// <summary>
        /// Returns the point value for <paramref name="letter"/> (case-insensitive).
        /// Returns 0 if the letter is not found.
        /// </summary>
        public int GetScore(char letter)
        {
            if (scores == null) return 0;
            char lower = char.ToLowerInvariant(letter);
            foreach (LetterScore entry in scores)
            {
                if (char.ToLowerInvariant(entry.letter) == lower)
                    return entry.score;
            }
            return 0;
        }

        /// <summary>
        /// Sums the score of every character in <paramref name="word"/>.
        /// Returns 0 for null or empty input.
        /// </summary>
        public int GetWordScore(string word)
        {
            if (string.IsNullOrEmpty(word)) return 0;
            int total = 0;
            foreach (char c in word)
                total += GetScore(c);
            return total;
        }
    }
}
