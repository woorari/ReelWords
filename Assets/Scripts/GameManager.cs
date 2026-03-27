using UnityEngine;
using ReelWords.Data;
using ReelWords.UI;
using ReelWords.Validation;

namespace ReelWords
{
    /// <summary>
    /// Orchestrates the core game loop: word validation, reel advancement, scoring,
    /// and turn tracking. Contains no UI dependencies — all state is exposed via
    /// properties and a return-value API so UIManager can drive the display.
    /// Execution order 0 (default): runs after WordValidator (-100) builds the trie.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        // ── Serialised fields (wired in Inspector) ────────────────────────────────
        [SerializeField] private ReelData[] reels;
        [SerializeField] private LetterScoring scoring;
        [SerializeField] private WordValidator validator;
        [SerializeField] private UIManager uiManager;

        // ── Runtime state ─────────────────────────────────────────────────────────
        private int[] reelIndices;
        private int turnsRemaining = 10;
        private int score = 0;

        // ── Public read-only accessors ────────────────────────────────────────────
        public int TurnsRemaining => turnsRemaining;
        public int Score => score;
        public int ReelCount => reels?.Length ?? 0;

        // ── Lifecycle ─────────────────────────────────────────────────────────────

        private void Awake()
        {
            if (reels != null)
                reelIndices = new int[reels.Length];
        }

        private void Start()
        {
            // Ensure reelIndices is initialised even if Awake was skipped (e.g. domain reload)
            if (reelIndices == null && reels != null)
                reelIndices = new int[reels.Length];

            if (uiManager != null)
            {
                uiManager.UpdateReelDisplay(GetCurrentReelLetters());
                uiManager.UpdateScore(score);
                uiManager.UpdateTurns(turnsRemaining);
            }

            Debug.Log($"[GameManager] game started — {turnsRemaining} turns, {reels?.Length ?? 0} reels");
        }

        // ── Public API ────────────────────────────────────────────────────────────

        /// <summary>
        /// Returns the letter currently at the top of each reel.
        /// </summary>
        public char[] GetCurrentReelLetters()
        {
            if (reels == null || reels.Length == 0)
                return System.Array.Empty<char>();

            var letters = new char[reels.Length];
            for (int i = 0; i < reels.Length; i++)
            {
                if (reels[i] != null && reels[i].Length > 0)
                    letters[i] = reels[i].characters[reelIndices[i]];
            }
            return letters;
        }

        /// <summary>
        /// Attempts to submit <paramref name="word"/> as the player's guess.
        /// Validation order (per D002):
        ///   1. Length &lt; 2 → failure.
        ///   2. Letters not available on current reel faces → failure.
        ///   3. Not in dictionary → failure.
        ///   4. All checks pass → advance reels, add score, decrement turns.
        /// </summary>
        /// <returns>
        /// A tuple of (success, errorMessage, wordScore).
        /// On failure, wordScore is 0 and turns are NOT consumed.
        /// On success, errorMessage is empty and the game state is updated.
        /// </returns>
        public (bool success, string errorMessage, int wordScore) TrySubmitWord(string word)
        {
            // (a) Length check
            if (string.IsNullOrEmpty(word) || word.Length < 2)
            {
                Debug.Log($"[GameManager] TrySubmitWord '{word}': FAIL — too short");
                return (false, "Word must be at least 2 letters", 0);
            }

            // (b) Reel constraint check
            if (!ReelConstraintChecker.CanFormWord(GetCurrentReelLetters(), word))
            {
                Debug.Log($"[GameManager] TrySubmitWord '{word}': FAIL — letters not available on reels");
                return (false, "Letters not available on reels", 0);
            }

            // (c) Dictionary check
            if (validator == null || !validator.IsValidWord(word))
            {
                Debug.Log($"[GameManager] TrySubmitWord '{word}': FAIL — not a valid word");
                return (false, "Not a valid word", 0);
            }

            // (d) Success path
            int wordScore = scoring != null ? scoring.GetWordScore(word) : 0;
            AdvanceReels(word);
            score += wordScore;
            turnsRemaining--;

            Debug.Log($"[GameManager] TrySubmitWord '{word}': SUCCESS — score +{wordScore} (total {score}), turns left {turnsRemaining}");
            return (true, "", wordScore);
        }

        /// <summary>
        /// For each character in <paramref name="word"/>, advances the first unconsumed
        /// reel whose current face matches that character (case-insensitive).
        /// Each reel can only be consumed once per word.
        /// </summary>
        public void AdvanceReels(string word)
        {
            if (reels == null || string.IsNullOrEmpty(word)) return;

            var used = new bool[reels.Length];

            foreach (char c in word)
            {
                char lower = char.ToLowerInvariant(c);
                for (int i = 0; i < reels.Length; i++)
                {
                    if (used[i]) continue;
                    if (reels[i] == null || reels[i].Length == 0) continue;

                    char reelFace = char.ToLowerInvariant(reels[i].characters[reelIndices[i]]);
                    if (reelFace == lower)
                    {
                        reelIndices[i] = (reelIndices[i] + 1) % reels[i].Length;
                        used[i] = true;
                        break;
                    }
                }
            }
        }

        /// <summary>Resets all reel indices, score, and turns to their initial values.</summary>
        public void ResetGame()
        {
            if (reelIndices != null)
                System.Array.Clear(reelIndices, 0, reelIndices.Length);
            score = 0;
            turnsRemaining = 10;
            Debug.Log("[GameManager] ResetGame called — state restored to initial.");
        }

        // ── Test-only internal helpers ────────────────────────────────────────────

        /// <summary>
        /// Wires a WordValidator directly — used by editor tests where Inspector
        /// serialisation is not available.
        /// </summary>
        internal void SetValidatorForTesting(WordValidator v) => validator = v;

        /// <summary>
        /// Wires reel data and scoring directly — used by editor tests.
        /// Also (re)initialises reelIndices to match the new reel array.
        /// </summary>
        internal void SetReelDataForTesting(ReelData[] r, LetterScoring s)
        {
            reels = r;
            scoring = s;
            reelIndices = r != null ? new int[r.Length] : System.Array.Empty<int>();
        }

        /// <summary>Exposes reelIndices array to editor tests for assertion.</summary>
        internal int[] GetReelIndicesForTesting() => reelIndices;
    }
}
