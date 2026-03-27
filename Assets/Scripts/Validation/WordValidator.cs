using UnityEngine;
using System.Diagnostics;
using ReelWords.Validation;

// Allow the editor-only test assembly to access internals (e.g. InitialiseFromWords).
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("ReelWords.Tests.Editor")]

namespace ReelWords
{
    /// <summary>
    /// MonoBehaviour that loads the ENABLE word list on Start(), builds the trie,
    /// and exposes <see cref="IsValidWord"/> for runtime validation.
    /// Logs build time to the Unity Console so it is visible in Play mode and
    /// to any editor tool that triggers Start().
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class WordValidator : MonoBehaviour
    {
        internal Trie _trie;

        /// <summary>Exposes the trie for word-finding operations (e.g. hint generation).</summary>
        public Trie Trie => _trie;

        private void Start()
        {
            TextAsset asset = Resources.Load<TextAsset>("WordList");
            if (asset == null)
            {
                UnityEngine.Debug.LogError("WordList TextAsset not found — place WordList.txt in Assets/Resources/");
                return;
            }

            string[] words = asset.text.Split(
                new[] { '\n', '\r' },
                System.StringSplitOptions.RemoveEmptyEntries);

            var sw = Stopwatch.StartNew();
            _trie = new Trie();
            _trie.Build(words);
            sw.Stop();

            UnityEngine.Debug.Log($"Trie built: {words.Length} words in {sw.ElapsedMilliseconds}ms");
        }

        /// <summary>
        /// Initialises the trie directly from an array of words, bypassing Resources.Load.
        /// Intended for use in editor/NUnit tests where TextAssets are not available.
        /// </summary>
        internal void InitialiseFromWords(string[] words)
        {
            _trie = new Trie();
            _trie.Build(words);
        }

        /// <summary>
        /// Returns true if <paramref name="word"/> (case-insensitive) exists in the word list.
        /// Returns false if the trie has not yet been built.
        /// </summary>
        public bool IsValidWord(string word)
        {
            if (_trie == null)
            {
                UnityEngine.Debug.LogWarning("WordValidator: IsValidWord called before Start() completed.");
                return false;
            }

            if (string.IsNullOrEmpty(word)) return false;
            return _trie.Search(word.ToLowerInvariant());
        }
    }
}
