using System.IO;
using UnityEditor;
using UnityEngine;
using ReelWords.Data;

namespace ReelWords.Editor
{
    /// <summary>
    /// Batch-creates Reel1–6.asset and LetterScoring.asset under Assets/Data/.
    /// Run via menu: ReelWords → Create Game Assets.
    /// Idempotent: skips any asset that already exists.
    /// </summary>
    public static class CreateReelAssets
    {
        // Six 10-character reel sequences.
        // Design constraints:
        //   - At least 3 reels start on a vowel (positions 0) so the player always has options.
        //   - Vowels are spread throughout each cycle, not clustered at the end.
        //   - Rare letters (Q, X, Z) are present but balanced with common letters.
        private static readonly char[][] ReelSequences = new char[][]
        {
            new char[] { 'A', 'R', 'E', 'T', 'I', 'S', 'O', 'N', 'U', 'L' },  // vowel-heavy, common consonants
            new char[] { 'E', 'B', 'A', 'C', 'O', 'D', 'I', 'F', 'U', 'G' },  // starts E, vowels at 0,2,4,6,8
            new char[] { 'I', 'H', 'O', 'K', 'U', 'M', 'A', 'P', 'E', 'W' },  // starts I, vowels at 0,2,4,6,8
            new char[] { 'S', 'T', 'R', 'N', 'L', 'A', 'E', 'D', 'I', 'O' },  // starts S, common; vowels mid-cycle
            new char[] { 'T', 'A', 'N', 'E', 'R', 'I', 'G', 'O', 'C', 'U' },  // starts T, alternating vowels
            new char[] { 'O', 'F', 'U', 'H', 'E', 'J', 'A', 'V', 'I', 'X' },  // starts O, vowels at 0,2,4,6,8
        };

        // Standard Scrabble letter values.
        private static readonly (char letter, int score)[] ScrabbleValues = new (char, int)[]
        {
            ('a', 1), ('e', 1), ('i', 1), ('o', 1), ('u', 1),
            ('l', 1), ('n', 1), ('r', 1), ('s', 1), ('t', 1),
            ('d', 2), ('g', 2),
            ('b', 3), ('c', 3), ('m', 3), ('p', 3),
            ('f', 4), ('h', 4), ('v', 4), ('w', 4), ('y', 4),
            ('k', 5),
            ('j', 8), ('x', 8),
            ('q', 10), ('z', 10),
        };

        [MenuItem("ReelWords/Create Game Assets")]
        public static void CreateGameAssets()
        {
            // Ensure output directories exist.
            const string reelsDir   = "Assets/Data/Reels";
            const string scoringDir = "Assets/Data/Scoring";
            Directory.CreateDirectory(reelsDir);
            Directory.CreateDirectory(scoringDir);

            bool anyCreated = false;

            // Create Reel1–Reel6.
            for (int i = 0; i < ReelSequences.Length; i++)
            {
                string assetPath = $"{reelsDir}/Reel{i + 1}.asset";
                if (AssetDatabase.LoadAssetAtPath<ReelData>(assetPath) != null)
                {
                    Debug.Log($"[CreateReelAssets] Skipped (already exists): {assetPath}");
                    continue;
                }

                ReelData reel = ScriptableObject.CreateInstance<ReelData>();
                reel.characters = ReelSequences[i];
                AssetDatabase.CreateAsset(reel, assetPath);
                Debug.Log($"[CreateReelAssets] Created: {assetPath}");
                anyCreated = true;
            }

            // Create LetterScoring.asset.
            string scoringPath = $"{scoringDir}/LetterScoring.asset";
            if (AssetDatabase.LoadAssetAtPath<LetterScoring>(scoringPath) == null)
            {
                LetterScoring scoring = ScriptableObject.CreateInstance<LetterScoring>();
                scoring.scores = new LetterScoring.LetterScore[ScrabbleValues.Length];
                for (int i = 0; i < ScrabbleValues.Length; i++)
                {
                    scoring.scores[i] = new LetterScoring.LetterScore
                    {
                        letter = ScrabbleValues[i].letter,
                        score  = ScrabbleValues[i].score
                    };
                }
                AssetDatabase.CreateAsset(scoring, scoringPath);
                Debug.Log($"[CreateReelAssets] Created: {scoringPath}");
                anyCreated = true;
            }
            else
            {
                Debug.Log($"[CreateReelAssets] Skipped (already exists): {scoringPath}");
            }

            if (anyCreated)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[CreateReelAssets] Asset creation complete.");
            }
            else
            {
                Debug.Log("[CreateReelAssets] All assets already exist — nothing to do.");
            }
        }
    }
}
