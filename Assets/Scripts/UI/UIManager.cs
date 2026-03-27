using TMPro;
using UnityEngine;

namespace ReelWords.UI
{
    /// <summary>
    /// Drives the in-game HUD: reel letter displays, score/turn counters,
    /// word input field, and error feedback.
    ///
    /// Depends on GameManager for word submission. All field wiring is done
    /// in the Inspector (or via SetupGameUI editor script).
    ///
    /// Observability: ShowError / UpdateReelDisplay / UpdateScore / UpdateTurns
    /// are each single-line setters — their effects are immediately visible in
    /// the scene Inspector during Play mode.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        // ── Serialised fields ─────────────────────────────────────────────────────
        [SerializeField] private GameManager gameManager;
        [SerializeField] private TMP_InputField inputField;
        [SerializeField] private TextMeshProUGUI[] reelLabels;   // exactly 6 elements
        [SerializeField] private TextMeshProUGUI scoreText;
        [SerializeField] private TextMeshProUGUI turnsText;
        [SerializeField] private TextMeshProUGUI errorText;

        // ── Lifecycle ─────────────────────────────────────────────────────────────

        private void Start()
        {
            if (inputField != null)
            {
                inputField.onSubmit.AddListener(OnWordSubmitted);
                inputField.ActivateInputField();
            }

            // Sync displays to initial GameManager state
            if (gameManager != null)
            {
                UpdateReelDisplay(gameManager.GetCurrentReelLetters());
                UpdateScore(gameManager.Score);
                UpdateTurns(gameManager.TurnsRemaining);
            }

            ClearError();
        }

        // ── Event handler ─────────────────────────────────────────────────────────

        /// <summary>
        /// Called when the player presses Enter in the TMP_InputField.
        /// Delegates to GameManager, then updates all HUD elements.
        /// </summary>
        private void OnWordSubmitted(string word)
        {
            if (gameManager == null) return;

            ClearError();

            var (success, errorMessage, wordScore) = gameManager.TrySubmitWord(word);

            if (success)
            {
                UpdateReelDisplay(gameManager.GetCurrentReelLetters());
                UpdateScore(gameManager.Score);
                UpdateTurns(gameManager.TurnsRemaining);
            }
            else
            {
                ShowError(errorMessage);
            }

            // Clear input and restore focus regardless of outcome
            if (inputField != null)
            {
                inputField.text = "";
                inputField.ActivateInputField();
            }
        }

        // ── Display updaters ──────────────────────────────────────────────────────

        /// <summary>Sets each reel label to its current face letter (upper-case).</summary>
        public void UpdateReelDisplay(char[] letters)
        {
            if (reelLabels == null || letters == null) return;
            int count = Mathf.Min(reelLabels.Length, letters.Length);
            for (int i = 0; i < count; i++)
            {
                if (reelLabels[i] != null)
                    reelLabels[i].text = letters[i].ToString().ToUpper();
            }
        }

        /// <summary>Updates the score counter label.</summary>
        public void UpdateScore(int score)
        {
            if (scoreText != null)
                scoreText.text = $"Score: {score}";
        }

        /// <summary>Updates the turns-remaining label.</summary>
        public void UpdateTurns(int turns)
        {
            if (turnsText != null)
                turnsText.text = $"Turns: {turns}";
        }

        /// <summary>Shows a validation error in red.</summary>
        public void ShowError(string message)
        {
            if (errorText != null)
                errorText.text = message;
        }

        /// <summary>Clears any displayed error message.</summary>
        public void ClearError()
        {
            if (errorText != null)
                errorText.text = "";
        }
    }
}
