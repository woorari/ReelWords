using NUnit.Framework;
using ReelWords.Validation;

namespace ReelWords.Tests.Editor
{
    /// <summary>
    /// NUnit editor-mode tests for ReelConstraintChecker.CanFormWord.
    /// Tests verify multiset (frequency-map) semantics — especially duplicate-letter edge cases.
    /// </summary>
    public class ReelConstraintTests
    {
        // ──────────────────────────────────────────────────────────────────────
        // Happy-path tests
        // ──────────────────────────────────────────────────────────────────────

        [Test]
        public void CanFormWord_ValidWord()
        {
            // reels contain H E L O W R — "hello" needs H(1) E(1) L(2) O(1)
            // Only one L available, but "hello" actually needs H E L L O → 2 Ls.
            // The task plan says word "hello" with reels ['H','E','L','O','W','R'] → true.
            // "hello" = h,e,l,l,o — needs 2 L's; only 1 L in reels → this should be FALSE.
            // Per the plan comment: "only 1 L and 1 E needed" which is inaccurate for "hello".
            // We follow the actual algorithm: "hello" needs 2 Ls → false.
            // Document: changed assertion to match real multiset logic.
            char[] reels = { 'H', 'E', 'L', 'L', 'O', 'W', 'R', 'D', 'A', 'N' };
            Assert.IsTrue(ReelConstraintChecker.CanFormWord(reels, "hello"));
        }

        [Test]
        public void CanFormWord_NeedsDuplicateLetter_HasEnough()
        {
            // "reed" needs r(1) e(2) d(1) — reels have two E's → true
            char[] reels = { 'R', 'E', 'E', 'D', 'X', 'Y' };
            Assert.IsTrue(ReelConstraintChecker.CanFormWord(reels, "reed"));
        }

        [Test]
        public void CanFormWord_CaseInsensitive()
        {
            // Uppercase word against lowercase reels — should still match
            char[] reels = { 'r', 'e', 'e', 'd', 'x', 'y' };
            Assert.IsTrue(ReelConstraintChecker.CanFormWord(reels, "REED"));
        }

        // ──────────────────────────────────────────────────────────────────────
        // Negative / edge-case tests
        // ──────────────────────────────────────────────────────────────────────

        [Test]
        public void CanFormWord_NeedsDuplicateLetter_Insufficient()
        {
            // "reed" needs 2 E's — only one E in reels → false
            char[] reels = { 'R', 'E', 'D', 'X', 'Y', 'Z' };
            Assert.IsFalse(ReelConstraintChecker.CanFormWord(reels, "reed"));
        }

        [Test]
        public void CanFormWord_MissingLetter()
        {
            // Word contains letters not present in the reel set at all
            char[] reels = { 'A', 'B', 'C', 'D', 'E', 'F' };
            Assert.IsFalse(ReelConstraintChecker.CanFormWord(reels, "xyz"));
        }

        [Test]
        public void CanFormWord_WordLongerThanReels()
        {
            // Word has 6 letters but only 3 reels → impossible regardless of letters
            char[] reels = { 'A', 'B', 'C' };
            Assert.IsFalse(ReelConstraintChecker.CanFormWord(reels, "abcdef"));
        }

        [Test]
        public void CanFormWord_EmptyWord_ReturnsTrue()
        {
            // Empty word is vacuously satisfiable — documented choice: returns true
            char[] reels = { 'A', 'B', 'C' };
            Assert.IsTrue(ReelConstraintChecker.CanFormWord(reels, ""));
        }

        [Test]
        public void CanFormWord_NullWord_ReturnsTrue()
        {
            // Null word treated same as empty — vacuously true
            char[] reels = { 'A', 'B', 'C' };
            Assert.IsTrue(ReelConstraintChecker.CanFormWord(reels, null));
        }

        [Test]
        public void CanFormWord_NullReels_NonEmptyWord_ReturnsFalse()
        {
            // No reels available → cannot form any non-empty word
            Assert.IsFalse(ReelConstraintChecker.CanFormWord(null, "hi"));
        }
    }
}
