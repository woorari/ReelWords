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
        /// Inserts all words into the trie. Call once at startup.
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

        /// <summary>
        /// Finds all valid words (minimum length 2) that can be formed using only
        /// the letters in <paramref name="availableLetters"/> (multiset — each letter
        /// can only be used as many times as it appears in the array).
        ///
        /// Uses a constrained DFS over the trie: at each node only edges whose
        /// character is still available in the frequency map are explored, so entire
        /// subtrees are pruned when letters run out.
        /// </summary>
        /// <param name="availableLetters">Current top-face letters of all reels.</param>
        /// <param name="results">List to populate with found words (lower-case).</param>
        /// <param name="minLength">Minimum word length (default 2).</param>
        public void FindWordsFromLetters(char[] availableLetters, List<string> results, int minLength = 2)
        {
            if (availableLetters == null || availableLetters.Length == 0 || results == null)
                return;

            // Build a frequency map from the available letters (lower-case).
            var freq = new Dictionary<char, int>();
            foreach (char c in availableLetters)
            {
                char lower = char.ToLowerInvariant(c);
                if (lower == '\0') continue;
                freq.TryGetValue(lower, out int count);
                freq[lower] = count + 1;
            }

            // DFS from root, reusing a char buffer for the current path.
            var buffer = new char[availableLetters.Length];
            DFS(_root, freq, buffer, 0, results, minLength);
        }

        private static void DFS(
            TrieNode node,
            Dictionary<char, int> freq,
            char[] buffer,
            int depth,
            List<string> results,
            int minLength)
        {
            if (node.isEndOfWord && depth >= minLength)
                results.Add(new string(buffer, 0, depth));

            foreach (var kv in node.Children)
            {
                char c = kv.Key;
                if (!freq.TryGetValue(c, out int available) || available <= 0)
                    continue;

                // Consume the letter, recurse, then restore.
                freq[c] = available - 1;
                buffer[depth] = c;
                DFS(kv.Value, freq, buffer, depth + 1, results, minLength);
                freq[c] = available;
            }
        }
    }
}
