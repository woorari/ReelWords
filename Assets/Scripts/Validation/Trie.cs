using System.Collections.Generic;

namespace ReelWords.Validation
{
    /// <summary>
    /// Internal trie node — stores children and end-of-word flag.
    /// </summary>
    internal class TrieNode
    {
        internal readonly Dictionary<char, TrieNode> Children = new Dictionary<char, TrieNode>();
        internal bool isEndOfWord;
    }

    /// <summary>
    /// Pure-C# trie for O(m) word lookup (m = word length).
    /// No Unity dependencies — safe to instantiate in editor tests and play mode alike.
    /// </summary>
    public class Trie
    {
        private readonly TrieNode _root = new TrieNode();

        /// <summary>
        /// Inserts all words into the trie.  Call once at startup.
        /// </summary>
        public void Build(string[] words)
        {
            if (words == null) return;
            foreach (string word in words)
            {
                if (string.IsNullOrEmpty(word)) continue;
                Insert(word);
            }
        }

        private void Insert(string word)
        {
            TrieNode current = _root;
            foreach (char c in word)
            {
                if (!current.Children.TryGetValue(c, out TrieNode next))
                {
                    next = new TrieNode();
                    current.Children[c] = next;
                }
                current = next;
            }
            current.isEndOfWord = true;
        }

        /// <summary>
        /// Returns true iff <paramref name="word"/> was inserted into the trie.
        /// Returns false for null or empty input (no exception thrown).
        /// </summary>
        public bool Search(string word)
        {
            if (string.IsNullOrEmpty(word)) return false;
            TrieNode current = _root;
            foreach (char c in word)
            {
                if (!current.Children.TryGetValue(c, out TrieNode next))
                    return false;
                current = next;
            }
            return current.isEndOfWord;
        }
    }
}
