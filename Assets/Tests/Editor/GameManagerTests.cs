using NUnit.Framework;
using UnityEngine;
using ReelWords;
using ReelWords.Data;

namespace ReelWords.Tests.Editor
{
    /// <summary>
    /// NUnit editor-mode tests for <see cref="GameManager"/> core logic.
    /// All tests use [Test] (not [UnityTest]) so they run without entering Play Mode.
    /// GameManager and WordValidator are instantiated via AddComponent on a temporary
    /// GameObject, which is destroyed in TearDown.
    /// </summary>
    [TestFixture]
    public class GameManagerTests
    {
        private GameObject _go;
        private GameManager _gm;
        private WordValidator _validator;

        // ── Reel layouts used across tests ────────────────────────────────────────
        //
        // We define 6 reels whose face letters spell "CATSUN" so that common
        // English words can be formed easily. Each reel has at least 2 characters
        // so AdvanceReels can cycle safely.
        //
        //  Reel 0: C, X  (face = C)
        //  Reel 1: A, X  (face = A)
        //  Reel 2: T, X  (face = T)
        //  Reel 3: S, X  (face = S)
        //  Reel 4: U, X  (face = U)  ← "cats" uses reels 0-3, "sun" uses 3-5 etc.
        //  Reel 5: N, X  (face = N)
        //
        // Valid word "cat"  → uses reels 0,1,2
        // Valid word "cats" → uses reels 0,1,2,3
        // Valid word "can"  → uses reels 0,1,5
        // Valid word "tan"  → uses reels 2,1,5

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("TestGM");

            _validator = _go.AddComponent<WordValidator>();
            // Seed the trie with a small controlled dictionary so tests are fast and deterministic.
            _validator.InitialiseFromWords(new[] { "cat", "cats", "can", "tan", "cans" });

            _gm = _go.AddComponent<GameManager>();
            _gm.SetValidatorForTesting(_validator);
            _gm.SetReelDataForTesting(BuildDefaultReels(), BuildDefaultScoring());
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey("HighScore");
            Object.DestroyImmediate(_go);
        }

        // ── Helpers ───────────────────────────────────────────────────────────────

        /// <summary>Builds 6 reels with faces C,A,T,S,U,N (two chars each).</summary>
        private static ReelData[] BuildDefaultReels()
        {
            char[][] faces = {
                new[] { 'C', 'X' },
                new[] { 'A', 'X' },
                new[] { 'T', 'X' },
                new[] { 'S', 'X' },
                new[] { 'U', 'X' },
                new[] { 'N', 'X' },
            };

            var reels = new ReelData[faces.Length];
            for (int i = 0; i < faces.Length; i++)
            {
                var r = ScriptableObject.CreateInstance<ReelData>();
                r.characters = faces[i];
                reels[i] = r;
            }
            return reels;
        }

        /// <summary>
        /// Builds a LetterScoring where every letter is worth 1 point, making
        /// score assertions trivial (score == word.Length).
        /// </summary>
        private static LetterScoring BuildDefaultScoring()
        {
            var ls = ScriptableObject.CreateInstance<LetterScoring>();
            ls.scores = new LetterScoring.LetterScore[26];
            for (int i = 0; i < 26; i++)
            {
                ls.scores[i] = new LetterScoring.LetterScore
                {
                    letter = (char)('a' + i),
                    score = 1
                };
            }
            return ls;
        }

        /// <summary>
        /// Builds a GameManager pre-wired to play exactly <paramref name="turns"/>
        /// turns (default 10) before game-over, using the two-letter word "ca"
        /// repeated. Each reel holds 12 chars so the index never wraps to an
        /// unavailable position during the test run.
        /// </summary>
        private GameManager BuildGameOverReadyGM(int turns = 10)
        {
            // Two reels, each with 12 chars so "ca" can be submitted 10+ times.
            char[] cReel = new char[12];
            char[] aReel = new char[12];
            for (int i = 0; i < 12; i++) { cReel[i] = 'C'; aReel[i] = 'A'; }

            var reelC = ScriptableObject.CreateInstance<ReelData>();
            reelC.characters = cReel;
            var reelA = ScriptableObject.CreateInstance<ReelData>();
            reelA.characters = aReel;

            var go = new GameObject("TestGM_GO");
            var validator = go.AddComponent<WordValidator>();
            validator.InitialiseFromWords(new[] { "ca" });

            var gm = go.AddComponent<GameManager>();
            gm.SetValidatorForTesting(validator);
            gm.SetReelDataForTesting(new[] { reelC, reelA }, BuildDefaultScoring());
            return gm;
        }

        /// <summary>Submits "ca" exactly <paramref name="times"/> using the supplied manager.</summary>
        private static void SubmitCaTimes(GameManager gm, int times)
        {
            for (int i = 0; i < times; i++)
                gm.TrySubmitWord("ca");
        }

        // ── Tests ─────────────────────────────────────────────────────────────────

        [Test]
        public void TrySubmitWord_TooShort_ReturnsFalseNoTurnConsumed()
        {
            int initialTurns = _gm.TurnsRemaining;

            var (success, error, wordScore) = _gm.TrySubmitWord("c");

            Assert.IsFalse(success, "Single-char word should fail");
            Assert.AreEqual(0, wordScore);
            Assert.AreEqual(initialTurns, _gm.TurnsRemaining, "Turn should not be consumed on failure");
            Assert.IsTrue(error.Length > 0, "Error message should be non-empty");
        }

        [Test]
        public void TrySubmitWord_LettersNotOnReels_ReturnsFalseNoTurnConsumed()
        {
            // "zap" — 'z' and 'p' are not on any reel face
            int initialTurns = _gm.TurnsRemaining;

            var (success, error, wordScore) = _gm.TrySubmitWord("zap");

            Assert.IsFalse(success, "Word with unavailable letters should fail");
            Assert.AreEqual(0, wordScore);
            Assert.AreEqual(initialTurns, _gm.TurnsRemaining, "Turn should not be consumed on reel-constraint failure");
            StringAssert.Contains("Letters not available", error);
        }

        [Test]
        public void TrySubmitWord_InvalidDictionaryWord_ReturnsFalseNoTurnConsumed()
        {
            // "cut" — letters C,U,T are on reels 0,4,2 respectively, but "cut" is not in our test dictionary
            int initialTurns = _gm.TurnsRemaining;

            var (success, error, wordScore) = _gm.TrySubmitWord("cut");

            Assert.IsFalse(success, "Word not in dictionary should fail");
            Assert.AreEqual(0, wordScore);
            Assert.AreEqual(initialTurns, _gm.TurnsRemaining, "Turn should not be consumed on dictionary failure");
            StringAssert.Contains("Not a valid word", error);
        }

        [Test]
        public void TrySubmitWord_ValidWord_ReturnsSuccessScoreAndTurnConsumed()
        {
            // "cat" uses C(reel0), A(reel1), T(reel2) — all in dictionary
            var (success, error, wordScore) = _gm.TrySubmitWord("cat");

            Assert.IsTrue(success, "Valid word should succeed");
            Assert.AreEqual("", error, "Error message should be empty on success");
            Assert.Greater(wordScore, 0, "Word score should be positive");
            Assert.AreEqual(9, _gm.TurnsRemaining, "One turn should be consumed");
        }

        [Test]
        public void TrySubmitWord_ValidWord_ScoreAccumulates()
        {
            // "cat" (3 pts) then "can" (3 pts) — total 6 pts
            // After "cat": reels 0,1,2 advance to 'X', so remaining faces = X,X,X,S,U,N
            // "can" needs C,A,N — but after "cat" those reels show 'X' not C/A
            // So we need to pick two non-overlapping valid words that fit the initial faces.
            //
            // Initial faces: C,A,T,S,U,N
            // "cat" uses C,A,T → reels 0,1,2 advance → new faces: X,X,X,S,U,N
            // For the second word we need something from {S,U,N} — "sun" isn't in our tiny dict.
            //
            // Adjust: use "can" first (C,A,N = reels 0,1,5), then faces = X,X,T,S,U,X
            // Second word: "tan" uses T,A,N — but A(reel1) is now X after first word? No:
            //   "can" consumed reels 0(C),1(A),5(N) → new faces: X,X,T,S,U,X
            // "tan" needs T,A,N — A and N are now 'X', so reel constraint would fail.
            //
            // Simplest: submit the same word twice using reels that have 2 matching chars.
            // Rebuild with two C-reels, two A-reels, two T-reels so "cat" can be played twice.

            // Re-create GameManager with doubled reel set: CC AA TT SS UU NN
            char[][] faces = {
                new[] { 'C', 'X' }, new[] { 'C', 'X' },
                new[] { 'A', 'X' }, new[] { 'A', 'X' },
                new[] { 'T', 'X' }, new[] { 'T', 'X' },
            };
            var reels = new ReelData[faces.Length];
            for (int i = 0; i < faces.Length; i++)
            {
                var r = ScriptableObject.CreateInstance<ReelData>();
                r.characters = faces[i];
                reels[i] = r;
            }
            _gm.SetReelDataForTesting(reels, BuildDefaultScoring());

            var (s1, _, score1) = _gm.TrySubmitWord("cat");
            var (s2, _, score2) = _gm.TrySubmitWord("cat");

            Assert.IsTrue(s1, "First 'cat' should succeed");
            Assert.IsTrue(s2, "Second 'cat' should succeed (uses second set of C/A/T reels)");
            Assert.AreEqual(score1 + score2, _gm.Score, "Accumulated score should equal sum of individual scores");
        }

        [Test]
        public void AdvanceReels_OnlyUsedReelsAdvance()
        {
            // "cat" uses reels 0(C),1(A),2(T). Reels 3,4,5 should remain at index 0.
            _gm.TrySubmitWord("cat");

            int[] indices = _gm.GetReelIndicesForTesting();

            Assert.AreEqual(1, indices[0], "Reel 0 (C) should have advanced to index 1");
            Assert.AreEqual(1, indices[1], "Reel 1 (A) should have advanced to index 1");
            Assert.AreEqual(1, indices[2], "Reel 2 (T) should have advanced to index 1");
            Assert.AreEqual(0, indices[3], "Reel 3 (S) should not have advanced");
            Assert.AreEqual(0, indices[4], "Reel 4 (U) should not have advanced");
            Assert.AreEqual(0, indices[5], "Reel 5 (N) should not have advanced");
        }

        [Test]
        public void AdvanceReels_DuplicateLetter_ConsumesTwoReels()
        {
            // Set up 6 reels where reels 0 and 1 both show 'A', and reels 2/3 show 'T','S'.
            // Submit "aa" (not a real word, but we test AdvanceReels directly).
            // We add "aa" to the validator for this test.
            _validator.InitialiseFromWords(new[] { "aa" });

            char[][] faces = {
                new[] { 'A', 'X' },  // reel 0
                new[] { 'A', 'X' },  // reel 1 — second A
                new[] { 'T', 'X' },
                new[] { 'S', 'X' },
                new[] { 'U', 'X' },
                new[] { 'N', 'X' },
            };
            var reels = new ReelData[faces.Length];
            for (int i = 0; i < faces.Length; i++)
            {
                var r = ScriptableObject.CreateInstance<ReelData>();
                r.characters = faces[i];
                reels[i] = r;
            }
            _gm.SetReelDataForTesting(reels, BuildDefaultScoring());

            // "aa" is 2 chars, both A — should consume reels 0 and 1.
            _gm.TrySubmitWord("aa");

            int[] indices = _gm.GetReelIndicesForTesting();

            Assert.AreEqual(1, indices[0], "Reel 0 (first A) should have advanced");
            Assert.AreEqual(1, indices[1], "Reel 1 (second A) should have advanced");
            Assert.AreEqual(0, indices[2], "Reel 2 should not have advanced");
        }

        [Test]
        public void GetCurrentReelLetters_ReturnsTopFaceSnapshot()
        {
            char[] letters = _gm.GetCurrentReelLetters();

            // Default reels have faces C,A,T,S,U,N at index 0
            Assert.AreEqual(6, letters.Length, "Should return one letter per reel");
            Assert.AreEqual('C', letters[0]);
            Assert.AreEqual('A', letters[1]);
            Assert.AreEqual('T', letters[2]);
            Assert.AreEqual('S', letters[3]);
            Assert.AreEqual('U', letters[4]);
            Assert.AreEqual('N', letters[5]);
        }

        [Test]
        public void ResetGame_ResetsAllState()
        {
            // Play a turn to dirty the state.
            _gm.TrySubmitWord("cat");
            Assert.AreEqual(9, _gm.TurnsRemaining, "Pre-condition: turn consumed");
            Assert.Greater(_gm.Score, 0, "Pre-condition: score accumulated");

            _gm.ResetGame();

            Assert.AreEqual(10, _gm.TurnsRemaining, "Turns should reset to 10");
            Assert.AreEqual(0, _gm.Score, "Score should reset to 0");

            // Reel indices are randomised on reset — verify they are all within valid range
            // rather than checking for a specific value.
            int[] indices = _gm.GetReelIndicesForTesting();
            for (int i = 0; i < indices.Length; i++)
            {
                Assert.GreaterOrEqual(indices[i], 0, $"Reel {i} index should be >= 0");
                Assert.Less(indices[i], 10, $"Reel {i} index should be < reel length (10)");
            }
        }

        // ── New tests: game-over, high-score, and timer ───────────────────────────

        [Test]
        public void GameOver_After10Submissions_IsGameOverTrue()
        {
            GameManager gm = BuildGameOverReadyGM();
            SubmitCaTimes(gm, 10);

            Assert.IsTrue(gm.IsGameOver, "IsGameOver should be true after 10 submissions");
            Assert.AreEqual(0, gm.TurnsRemaining, "TurnsRemaining should be 0");

            Object.DestroyImmediate(gm.gameObject);
        }

        [Test]
        public void GameOver_EleventhSubmission_Rejected()
        {
            GameManager gm = BuildGameOverReadyGM();
            SubmitCaTimes(gm, 10);
            Assert.IsTrue(gm.IsGameOver, "Pre-condition: game is over");

            var (success, errorMessage, wordScore) = gm.TrySubmitWord("ca");

            Assert.IsFalse(success, "11th submission should be rejected");
            Assert.AreEqual("Game over", errorMessage);
            Assert.AreEqual(0, wordScore);
            Assert.AreEqual(0, gm.TurnsRemaining, "Turns should not go below 0");

            Object.DestroyImmediate(gm.gameObject);
        }

        [Test]
        public void HighScore_SavedWhenScoreExceedsPrior()
        {
            // Each "ca" scores 2 points (c=1, a=1); 10 turns = 20 points > 5
            PlayerPrefs.SetInt("HighScore", 5);
            PlayerPrefs.Save();

            GameManager gm = BuildGameOverReadyGM();
            SubmitCaTimes(gm, 10);

            Assert.IsTrue(gm.IsGameOver, "Pre-condition: game over");
            Assert.Greater(PlayerPrefs.GetInt("HighScore"), 5, "High score should be updated beyond the old value of 5");

            Object.DestroyImmediate(gm.gameObject);
        }

        [Test]
        public void HighScore_NotSavedWhenScoreDoesNotExceed()
        {
            PlayerPrefs.SetInt("HighScore", 9999);
            PlayerPrefs.Save();

            GameManager gm = BuildGameOverReadyGM();
            SubmitCaTimes(gm, 10);

            Assert.IsTrue(gm.IsGameOver, "Pre-condition: game over");
            Assert.AreEqual(9999, PlayerPrefs.GetInt("HighScore"), "High score should remain unchanged when current score is lower");

            Object.DestroyImmediate(gm.gameObject);
        }

        [Test]
        public void Timer_TickReducesTimeRemaining()
        {
            _gm.SetTimerEnabled(true);
            float initial = _gm.TimeRemaining;

            _gm.TickTimer(1f);
            _gm.TickTimer(1f);
            _gm.TickTimer(1f);

            Assert.Less(_gm.TimeRemaining, initial, "TimeRemaining should decrease after TickTimer calls");
        }

        [Test]
        public void Timer_ExpiryConsumesTurn()
        {
            _gm.SetTimerEnabled(true);
            int initialTurns = _gm.TurnsRemaining;
            int initialScore = _gm.Score;

            float duration = _gm.GetTimerDurationForTesting();
            _gm.TickTimer(duration + 0.1f);

            Assert.AreEqual(initialTurns - 1, _gm.TurnsRemaining, "One turn should be consumed on timer expiry");
            Assert.AreEqual(initialScore, _gm.Score, "Score should not change on timer expiry");
        }

        [Test]
        public void Timer_DoesNotTickWhenDisabled()
        {
            // Timer is disabled by default — do NOT call SetTimerEnabled(true)
            int initialTurns = _gm.TurnsRemaining;

            _gm.TickTimer(999f);

            Assert.AreEqual(initialTurns, _gm.TurnsRemaining, "Turns should be unchanged when timer is disabled");
        }

        [Test]
        public void ResetGame_ClearsGameOverState()
        {
            GameManager gm = BuildGameOverReadyGM();
            SubmitCaTimes(gm, 10);
            Assert.IsTrue(gm.IsGameOver, "Pre-condition: game is over");

            gm.ResetGame();

            Assert.IsFalse(gm.IsGameOver, "IsGameOver should be false after ResetGame");
            Assert.AreEqual(10, gm.TurnsRemaining, "TurnsRemaining should be 10 after ResetGame");

            Object.DestroyImmediate(gm.gameObject);
        }
    }
}
