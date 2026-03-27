using NUnit.Framework;
using UnityEngine;
using ReelWords.Data;

namespace ReelWords.Tests.Editor
{
    /// <summary>
    /// NUnit editor-mode tests for LetterScoring ScriptableObject.
    /// Uses ScriptableObject.CreateInstance so no .asset file is needed at test time.
    /// </summary>
    public class LetterScoringTests
    {
        private LetterScoring _scoring;

        [SetUp]
        public void SetUp()
        {
            _scoring = ScriptableObject.CreateInstance<LetterScoring>();

            // Populate with standard Scrabble values used by the tests below.
            _scoring.scores = new LetterScoring.LetterScore[]
            {
                new LetterScoring.LetterScore { letter = 'a', score = 1  },
                new LetterScoring.LetterScore { letter = 'e', score = 1  },
                new LetterScoring.LetterScore { letter = 'i', score = 1  },
                new LetterScoring.LetterScore { letter = 'o', score = 1  },
                new LetterScoring.LetterScore { letter = 'u', score = 1  },
                new LetterScoring.LetterScore { letter = 'l', score = 1  },
                new LetterScoring.LetterScore { letter = 'n', score = 1  },
                new LetterScoring.LetterScore { letter = 'r', score = 1  },
                new LetterScoring.LetterScore { letter = 's', score = 1  },
                new LetterScoring.LetterScore { letter = 't', score = 1  },
                new LetterScoring.LetterScore { letter = 'd', score = 2  },
                new LetterScoring.LetterScore { letter = 'g', score = 2  },
                new LetterScoring.LetterScore { letter = 'b', score = 3  },
                new LetterScoring.LetterScore { letter = 'c', score = 3  },
                new LetterScoring.LetterScore { letter = 'm', score = 3  },
                new LetterScoring.LetterScore { letter = 'p', score = 3  },
                new LetterScoring.LetterScore { letter = 'f', score = 4  },
                new LetterScoring.LetterScore { letter = 'h', score = 4  },
                new LetterScoring.LetterScore { letter = 'v', score = 4  },
                new LetterScoring.LetterScore { letter = 'w', score = 4  },
                new LetterScoring.LetterScore { letter = 'y', score = 4  },
                new LetterScoring.LetterScore { letter = 'k', score = 5  },
                new LetterScoring.LetterScore { letter = 'j', score = 8  },
                new LetterScoring.LetterScore { letter = 'x', score = 8  },
                new LetterScoring.LetterScore { letter = 'q', score = 10 },
                new LetterScoring.LetterScore { letter = 'z', score = 10 },
            };
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_scoring);
        }

        // ──────────────────────────────────────────────────────────────────────
        // Per-letter score tests
        // ──────────────────────────────────────────────────────────────────────

        [Test]
        public void GetScore_A_Returns1()
        {
            Assert.AreEqual(1, _scoring.GetScore('a'));
        }

        [Test]
        public void GetScore_Q_Returns10()
        {
            Assert.AreEqual(10, _scoring.GetScore('q'));
        }

        [Test]
        public void GetScore_Z_Returns10()
        {
            Assert.AreEqual(10, _scoring.GetScore('z'));
        }

        [Test]
        public void GetScore_CaseInsensitive_UpperA_Returns1()
        {
            // Lookup for 'A' should find entry stored as 'a'
            Assert.AreEqual(1, _scoring.GetScore('A'));
        }

        // ──────────────────────────────────────────────────────────────────────
        // Safe fallback / negative tests
        // ──────────────────────────────────────────────────────────────────────

        [Test]
        public void GetScore_UnknownChar_Returns0()
        {
            // '#' is not in the scoring table → safe fallback to 0
            Assert.AreEqual(0, _scoring.GetScore('#'));
        }

        [Test]
        public void GetScore_NullScoresArray_Returns0()
        {
            // Scoring instance with no table should not throw
            LetterScoring empty = ScriptableObject.CreateInstance<LetterScoring>();
            empty.scores = null;
            Assert.AreEqual(0, empty.GetScore('a'));
            Object.DestroyImmediate(empty);
        }

        // ──────────────────────────────────────────────────────────────────────
        // Word-level scoring tests
        // ──────────────────────────────────────────────────────────────────────

        [Test]
        public void GetWordScore_KnownWord_Quiz()
        {
            // "quiz" = q(10) + u(1) + i(1) + z(10) = 22
            Assert.AreEqual(22, _scoring.GetWordScore("quiz"));
        }

        [Test]
        public void GetWordScore_EmptyString_Returns0()
        {
            Assert.AreEqual(0, _scoring.GetWordScore(""));
        }

        [Test]
        public void GetWordScore_NullString_Returns0()
        {
            Assert.AreEqual(0, _scoring.GetWordScore(null));
        }
    }
}
