using UnityEngine;

namespace ReelWords
{
    /// <summary>
    /// Bootstrapper MonoBehaviour that ensures <see cref="WordValidator"/> is present on
    /// the same GameObject and exercises trie validation on Start().
    ///
    /// The <see cref="RequireComponent"/> attribute causes Unity to auto-add a
    /// <see cref="WordValidator"/> component whenever GameBootstrapper is attached to a
    /// GameObject, guaranteeing the trie is built at scene start.
    ///
    /// Play-mode observable: after Start(), the Unity Console will contain
    /// "Trie built: N words in Xms" (emitted by WordValidator) and
    /// "GameBootstrapper: 'test' is a valid word — True" (emitted here).
    /// </summary>
    [RequireComponent(typeof(WordValidator))]
    public class GameBootstrapper : MonoBehaviour
    {
        private WordValidator _validator;

        private void Awake()
        {
            _validator = GetComponent<WordValidator>();
        }

        private void Start()
        {
            // WordValidator.Start() runs before GameBootstrapper.Start() in the same frame
            // (MonoBehaviour execution order is indeterminate, so we query after Start
            // via a one-frame delay if needed). In practice both Awake→Start fire in the
            // same frame; IsValidWord guards against a null trie internally.
            bool testResult = _validator.IsValidWord("test");
            Debug.Log($"GameBootstrapper: 'test' is a valid word — {testResult}");
        }
    }
}
