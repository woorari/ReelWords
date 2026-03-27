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
    ///
    /// Animation: when reelAnimator is wired in the Inspector, valid word
    /// submissions trigger a slot-machine spin on changed reels; input is
    /// disabled during animation and re-enabled via OnAnimationComplete.
    /// If reelAnimator is null the game falls back to instant display updates.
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

        [Tooltip("Optional: when wired, valid submissions play a slot-machine spin animation.")]
        [SerializeField] private ReelAnimator reelAnimator;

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
        /// On success, if reelAnimator is wired, plays the spin animation and
        /// defers UpdateReelDisplay to the animation's onComplete callback;
        /// otherwise updates the display immediately.
        /// </summary>
        private void OnWordSubmitted(string word)
        {
            if (gameManager == null) return;

            ClearError();

            // Capture the letters currently shown BEFORE advancing the reel state.
            char[] oldLetters = gameManager.GetCurrentReelLetters();

            var (success, errorMessage, wordScore) = gameManager.TrySubmitWord(word);

            if (success)
            {
                char[] newLetters = gameManager.GetCurrentReelLetters();

                // Score and turns update immediately — HUD reflects new state right away.
                UpdateScore(gameManager.Score);
                UpdateTurns(gameManager.TurnsRemaining);

                if (reelAnimator != null)
                {
                    // Compute which reels actually changed letter after the word was accepted.
                    bool[] reelsToAnimate = new bool[oldLetters.Length];
                    for (int i = 0; i < oldLetters.Length; i++)
                        reelsToAnimate[i] = newLetters != null
                                            && i < newLetters.Length
                                            && oldLetters[i] != newLetters[i];

                    // Disable input during animation.
                    if (inputField != null)
                        inputField.interactable = false;

                    reelAnimator.PlaySpinAnimation(reelsToAnimate, oldLetters, newLetters, OnAnimationComplete);
                }
                else
                {
                    // Fallback: no animator wired — update display instantly.
                    UpdateReelDisplay(newLetters);
                }
            }
            else
            {
                ShowError(errorMessage);
            }

            // Clear input text regardless of outcome.
            // (Focus is restored either immediately below or via OnAnimationComplete.)
            if (inputField != null)
                inputField.text = "";

            // Restore focus immediately only when not waiting for animation.
            if (success && reelAnimator != null) return;

            if (inputField != null)
                inputField.ActivateInputField();
        }

        // ── Animation callback ────────────────────────────────────────────────────

        /// <summary>
        /// Invoked by ReelAnimator when all animated reels have finished spinning.
        /// Re-enables the input field and restores keyboard focus.
        /// </summary>
        private void OnAnimationComplete()
        {
            if (inputField != null)
            {
                inputField.interactable = true;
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

        // ── Game-over panel (fields and full implementation added in T02/T03) ─────

        /// <summary>
        /// Shows the game-over overlay with final score and high score.
        /// Full implementation (panel activation, text) is wired in T02.
        /// </summary>
        public void ShowGameOver(int score, int highScore)
        {
            // Stub — panel fields and body implemented in T02.
            Debug.Log($"[UIManager] ShowGameOver — score {score}, highScore {highScore}");
        }

        /// <summary>
        /// Hides the game-over overlay and re-enables input.
        /// Full implementation wired in T02.
        /// </summary>
        public void HideGameOver()
        {
            // Stub — implemented in T02.
            Debug.Log("[UIManager] HideGameOver");
        }

        /// <summary>
        /// Updates the countdown timer display.
        /// Full implementation (timerText field) wired in T02.
        /// </summary>
        public void UpdateTimer(float seconds)
        {
            // Stub — implemented in T02.
        }

        /// <summary>
        /// Enables or disables the word-input field.
        /// </summary>
        public void SetInputInteractable(bool interactable)
        {
            if (inputField != null)
                inputField.interactable = interactable;
        }
    }
}
