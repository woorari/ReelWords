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
        // Six 10-character reel sequences — varied consonant/vowel mixes for playability.
        private static readonly char[][] ReelSequences = new char[][]
        {
            new char[] { 'A', 'E', 'I', 'O', 'U', 'R', 'S', 'T', 'N', 'L' },
            new char[] { 'B', 'C', 'D', 'F', 'G', 'A', 'E', 'I', 'O', 'U' },
            new char[] { 'H', 'K', 'M', 'P', 'W', 'E', 'A', 'R', 'T', 'S' },
            new char[] { 'V', 'X', 'Y', 'Z', 'Q', 'U', 'I', 'N', 'G', 'O' },
            new char[] { 'L', 'N', 'R', 'S', 'T', 'A', 'E', 'C', 'D', 'M' },
            new char[] { 'F', 'G', 'H', 'J', 'P', 'O', 'U', 'E', 'I', 'A' },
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
