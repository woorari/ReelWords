using UnityEngine;
using ReelWords.Data;
using ReelWords.UI;
using ReelWords.Validation;

namespace ReelWords
{
    /// <summary>
    /// Orchestrates the core game loop: word validation, reel advancement, scoring,
    /// turn tracking, session-end detection, high-score persistence, and the
    /// optional per-turn countdown timer.
    ///
    /// Contains no direct UI dependencies — all state is exposed via properties
    /// and a return-value API so UIManager can drive the display.
    ///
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

        // ── High-score state ──────────────────────────────────────────────────────
        private int highScore;

        // ── Timer state ───────────────────────────────────────────────────────────
        private bool timerEnabled = false;
        private float timerDuration = 30f;
        private float timeRemaining;

        // ── Public read-only accessors ────────────────────────────────────────────
        public int TurnsRemaining => turnsRemaining;
        public int Score => score;
        public int ReelCount => reels?.Length ?? 0;
        public bool IsGameOver => turnsRemaining <= 0;
        public int HighScore => highScore;
        public float TimeRemaining => timeRemaining;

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

            // Randomise starting positions so each session begins with a different set of letters.
            RandomiseReelIndices();

            // Load persisted high score
            highScore = PlayerPrefs.GetInt("HighScore", 0);

            // Initialise timer
            timeRemaining = timerDuration;

            if (uiManager != null)
            {
                uiManager.UpdateReelDisplay(GetCurrentReelLetters());
                uiManager.UpdateScore(score);
                uiManager.UpdateTurns(turnsRemaining);
            }

            Debug.Log($"[GameManager] game started — {turnsRemaining} turns, {reels?.Length ?? 0} reels, highScore {highScore}");
        }

        private void Update()
        {
            TickTimer(Time.deltaTime);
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
        ///   0. IsGameOver → immediate rejection, no turn consumed.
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
            // (0) Game-over guard
            if (IsGameOver)
            {
                Debug.Log($"[GameManager] TrySubmitWord '{word}': REJECTED — game already over");
                return (false, "Game over", 0);
            }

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

            // Reset timer on successful submission so each new turn gets a full window
            timeRemaining = timerDuration;

            Debug.Log($"[GameManager] TrySubmitWord '{word}': SUCCESS — score +{wordScore} (total {score}), turns left {turnsRemaining}");

            // Check for game-over after consuming the turn
            if (IsGameOver)
            {
                if (score > highScore)
                {
                    highScore = score;
                    PlayerPrefs.SetInt("HighScore", highScore);
                    PlayerPrefs.Save();
                    Debug.Log($"[GameManager] New high score: {highScore}");
                }
                uiManager?.ShowGameOver(score, highScore);
                uiManager?.SetInputInteractable(false);
            }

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

        /// <summary>Resets all reel indices, score, and turns to their initial values.
        /// Timer enabled state is preserved (player preference).</summary>
        public void ResetGame()
        {
            if (reelIndices != null)
                System.Array.Clear(reelIndices, 0, reelIndices.Length);
            RandomiseReelIndices();
            score = 0;
            turnsRemaining = 10;
            timeRemaining = timerDuration;
            // timerEnabled intentionally not reset — preserve player preference

            // Reload persisted high score so the next game-over shows the latest value
            highScore = PlayerPrefs.GetInt("HighScore", 0);

            // Refresh all HUD displays
            uiManager?.HideGameOver();
            uiManager?.UpdateScore(0);
            uiManager?.UpdateTurns(turnsRemaining);
            uiManager?.UpdateReelDisplay(GetCurrentReelLetters());
            uiManager?.UpdateTimer(timeRemaining);

            Debug.Log("[GameManager] ResetGame called — state restored to initial.");
        }

        /// <summary>
        /// Consumes one turn and returns a hint string of the form
        /// "N letter word starting with X", or "No words found" if the trie
        /// finds nothing from the current reel faces.
        /// Returns (false, "Game over") without consuming a turn when IsGameOver.
        /// </summary>
        public (bool success, string hint) GetHint()
        {
            if (IsGameOver)
                return (false, "Game over");

            // Find all words formable from the current reel faces.
            var candidates = new System.Collections.Generic.List<string>();
            if (validator != null)
                validator.Trie.FindWordsFromLetters(GetCurrentReelLetters(), candidates);

            // Consume the turn regardless of whether a word was found.
            turnsRemaining--;
            timeRemaining = timerDuration;

            uiManager?.UpdateTurns(turnsRemaining);

            if (IsGameOver)
            {
                if (score > highScore)
                {
                    highScore = score;
                    PlayerPrefs.SetInt("HighScore", highScore);
                    PlayerPrefs.Save();
                }
                uiManager?.SetInputInteractable(false);
                uiManager?.ShowGameOver(score, highScore);
                return (true, "No words found");
            }

            if (candidates.Count == 0)
            {
                Debug.Log("[GameManager] GetHint: no words found from current letters");
                return (true, "No words found");
            }

            // Pick a random candidate and reveal only length + first letter.
            string word = candidates[Random.Range(0, candidates.Count)];
            string hint = $"{word.Length} letter word starting with '{char.ToUpper(word[0])}'";
            Debug.Log($"[GameManager] GetHint: '{word}' → hint '{hint}'");
            return (true, hint);
        }

        /// <summary>
        /// Enables or disables the per-turn countdown timer.
        /// Resets <see cref="TimeRemaining"/> to <c>timerDuration</c> immediately.
        /// </summary>
        public void SetTimerEnabled(bool enabled)
        {
            timerEnabled = enabled;
            timeRemaining = timerDuration;
            Debug.Log($"[GameManager] Timer {(enabled ? "enabled" : "disabled")}");
        }

        /// <summary>
        /// Advances the countdown by <paramref name="dt"/> seconds.
        /// Called every frame from Update (and directly by editor tests).
        /// No-ops when timer is disabled or game is over.
        /// </summary>
        internal void TickTimer(float dt)
        {
            if (!timerEnabled || IsGameOver) return;

            timeRemaining -= dt;
            uiManager?.UpdateTimer(Mathf.Max(0f, timeRemaining));

            if (timeRemaining <= 0)
            {
                ConsumeTimerTurn();
            }
        }

        /// <summary>
        /// Consumes one turn due to timer expiry. Adds zero score.
        /// Updates UI and, if the game just ended, saves high score and shows game-over panel.
        /// </summary>
        internal void ConsumeTimerTurn()
        {
            turnsRemaining = Mathf.Max(0, turnsRemaining - 1);
            timeRemaining = timerDuration;

            Debug.Log($"[GameManager] ConsumeTimerTurn — turn expired, turns left {turnsRemaining}");

            if (IsGameOver && score > highScore)
            {
                highScore = score;
                PlayerPrefs.SetInt("HighScore", highScore);
                PlayerPrefs.Save();
                Debug.Log($"[GameManager] New high score (timer expiry): {highScore}");
            }

            uiManager?.UpdateTurns(turnsRemaining);

            if (IsGameOver)
            {
                uiManager?.SetInputInteractable(false);
                uiManager?.ShowGameOver(score, highScore);
            }
            else
            {
                // Reset the timer display for the next turn.
                uiManager?.UpdateTimer(timeRemaining);
            }
        }

        // ── Test-only internal helpers ────────────────────────────────────────────

        private void RandomiseReelIndices()
        {
            if (reels == null || reelIndices == null) return;

            const string Vowels = "aeiouAEIOU";

            // Randomise all reels freely first.
            for (int i = 0; i < reelIndices.Length; i++)
            {
                if (reels[i] != null && reels[i].Length > 0)
                    reelIndices[i] = Random.Range(0, reels[i].Length);
            }

            // Count how many reels are currently showing a vowel.
            int vowelCount = 0;
            for (int i = 0; i < reelIndices.Length; i++)
            {
                if (reels[i] != null && reels[i].Length > 0
                    && Vowels.IndexOf(reels[i].characters[reelIndices[i]]) >= 0)
                    vowelCount++;
            }

            // ── Too few vowels (0): force one reel onto a vowel ───────────────────
            if (vowelCount == 0)
            {
                for (int i = 0; i < reelIndices.Length; i++)
                {
                    if (reels[i] == null || reels[i].Length == 0) continue;
                    for (int j = 0; j < reels[i].Length; j++)
                    {
                        if (Vowels.IndexOf(reels[i].characters[j]) >= 0)
                        {
                            reelIndices[i] = j;
                            return;
                        }
                    }
                }
                return;
            }

            // ── Too many vowels (> 3): flip excess vowel-reels to consonants ──────
            if (vowelCount > 3)
            {
                int excess = vowelCount - 3;
                for (int i = 0; i < reelIndices.Length && excess > 0; i++)
                {
                    if (reels[i] == null || reels[i].Length == 0) continue;
                    if (Vowels.IndexOf(reels[i].characters[reelIndices[i]]) < 0) continue;

                    // Find a consonant position on this reel.
                    for (int j = 0; j < reels[i].Length; j++)
                    {
                        if (Vowels.IndexOf(reels[i].characters[j]) < 0)
                        {
                            reelIndices[i] = j;
                            excess--;
                            break;
                        }
                    }
                }
            }
        }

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

        /// <summary>Exposes timerDuration to editor tests (for timer-expiry assertions).</summary>
        internal float GetTimerDurationForTesting() => timerDuration;
    }
}
