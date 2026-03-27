using NUnit.Framework;
using ReelWords.Validation;

namespace ReelWords.Tests.Editor
{
    [TestFixture]
    public class TrieTests
    {
        // ------------------------------------------------------------------ helpers

        private static Trie BuildWith(params string[] words)
        {
            var trie = new Trie();
            trie.Build(words);
            return trie;
        }

        // ------------------------------------------------------------------ happy-path

        [Test]
        public void Build_and_Search_ValidWord()
        {
            var trie = BuildWith("hello", "world");
            Assert.IsTrue(trie.Search("hello"), "Expected 'hello' to be found");
            Assert.IsTrue(trie.Search("world"), "Expected 'world' to be found");
        }

        [Test]
        public void Search_InvalidWord()
        {
            var trie = BuildWith("hello", "world");
            Assert.IsFalse(trie.Search("xyz"), "Word not in trie should return false");
        }

        // ------------------------------------------------------------------ boundary

        [Test]
        public void Search_EmptyString()
        {
            var trie = BuildWith("hello");
            Assert.IsFalse(trie.Search(""), "Empty string should return false");
        }

        [Test]
        public void Search_SingleCharWord()
        {
            var trie = BuildWith("a");
            Assert.IsTrue(trie.Search("a"), "Single-char word 'a' should be found");
        }

        [Test]
        public void Search_CaseSensitive()
        {
            // Trie is case-sensitive; normalisation is WordValidator's responsibility.
            var trie = BuildWith("hello");
            Assert.IsFalse(trie.Search("Hello"), "'Hello' (capital) should NOT match lowercase 'hello' entry");
        }

        [Test]
        public void Search_PrefixOnly()
        {
            // "care" is in the trie but "car" is not — prefix must not match.
            var trie = BuildWith("care");
            Assert.IsFalse(trie.Search("car"), "Prefix 'car' should not match when only 'care' was inserted");
            Assert.IsTrue(trie.Search("care"), "'care' should still be found");
        }

        // ------------------------------------------------------------------ negative / malformed

        [Test]
        public void Search_NullWord_DoesNotThrow()
        {
            // Contract: null input returns false without throwing.
            var trie = BuildWith("hello");
            bool result = false;
            Assert.DoesNotThrow(() => result = trie.Search(null),
                "Search(null) must not throw an exception");
            Assert.IsFalse(result, "Search(null) must return false");
        }

        [Test]
        public void Build_IgnoresNullOrEmptyWords()
        {
            // Null/empty entries in the words array must not corrupt the trie.
            Assert.DoesNotThrow(() =>
            {
                var trie = new Trie();
                trie.Build(new string[] { null, "", "valid" });
                Assert.IsTrue(trie.Search("valid"));
                Assert.IsFalse(trie.Search(""));
            });
        }

        [Test]
        public void Build_WithNullArray_DoesNotThrow()
        {
            Assert.DoesNotThrow(() =>
            {
                var trie = new Trie();
                trie.Build(null);
            });
        }
    }
}
