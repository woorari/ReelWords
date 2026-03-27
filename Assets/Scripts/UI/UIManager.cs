using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ReelWords.UI
{
    /// <summary>
    /// Drives the in-game HUD: reel letter displays, score/turn counters,
    /// word input field, error feedback, game-over panel, and timer display.
    ///
    /// Depends on GameManager for word submission and state queries. All field
    /// wiring is done in the Inspector (or via SetupGameUI editor script).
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

        // ── Game-over panel fields ────────────────────────────────────────────────
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private TextMeshProUGUI finalScoreText;
        [SerializeField] private TextMeshProUGUI highScoreText;
        [SerializeField] private Button playAgainButton;

        // ── Timer display fields ──────────────────────────────────────────────────
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private Toggle timerToggle;

        // ── Hint fields ───────────────────────────────────────────────────────────
        [SerializeField] private Button hintButton;
        [SerializeField] private TextMeshProUGUI hintText;

        // ── Lifecycle ─────────────────────────────────────────────────────────────

        private void Start()
        {
            if (inputField != null)
            {
                inputField.onSubmit.AddListener(OnWordSubmitted);
                inputField.ActivateInputField();
            }

            // Wire Play Again, hint, and timer toggle listeners
            playAgainButton?.onClick.AddListener(OnPlayAgain);
            hintButton?.onClick.AddListener(OnHintRequested);
            timerToggle?.onValueChanged.AddListener(OnTimerToggleChanged);

            // Sync displays to initial GameManager state
            if (gameManager != null)
            {
                UpdateReelDisplay(gameManager.GetCurrentReelLetters());
                UpdateScore(gameManager.Score);
                UpdateTurns(gameManager.TurnsRemaining);
            }

            ClearError();

            // Ensure game-over panel and timer text start hidden
            HideGameOver();
            HideTimer();
        }

        private void Update()
        {
            // Safety net: if the game is over (e.g. timer expired) but the panel
            // is not visible yet, show it. This catches any path where ShowGameOver
            // was not called or the call was lost.
            if (gameManager != null && gameManager.IsGameOver
                && gameOverPanel != null && !gameOverPanel.activeSelf)
            {
                ShowGameOver(gameManager.Score, gameManager.HighScore);
            }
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
            ClearHint();

            // Capture the letters currently shown BEFORE advancing the reel state.
            char[] oldLetters = gameManager.GetCurrentReelLetters();

            var (success, errorMessage, wordScore) = gameManager.TrySubmitWord(word);

            if (success)
            {
                char[] newLetters = gameManager.GetCurrentReelLetters();

                // Score and turns update immediately — HUD reflects new state right away.
                UpdateScore(gameManager.Score);
                UpdateTurns(gameManager.TurnsRemaining);

                // Check for game-over after a successful word submission.
                if (gameManager.IsGameOver)
                {
                    ShowGameOver(gameManager.Score, gameManager.HighScore);

                    // Clear input text and return — do not restore focus after game over.
                    if (inputField != null)
                        inputField.text = "";
                    return;
                }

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
            // Don't re-enable input if the game ended while the animation was playing.
            if (gameManager != null && gameManager.IsGameOver) return;

            if (inputField != null)
            {
                inputField.interactable = true;
                inputField.ActivateInputField();
            }
        }

        // ── Button / toggle callbacks ─────────────────────────────────────────────

        private void OnHintRequested()
        {
            if (gameManager == null) return;
            ClearError();
            var (success, hint) = gameManager.GetHint();
            if (success)
            {
                if (hintText != null)
                    hintText.text = hint;
                UpdateTurns(gameManager.TurnsRemaining);
            }
        }

        /// <summary>
        /// Called when the Play Again button is pressed.
        /// GameManager.ResetGame() calls HideGameOver() and refreshes all HUD displays.
        /// </summary>
        private void OnPlayAgain()
        {
            gameManager?.ResetGame();
            ClearHint();
        }

        /// <summary>
        /// Called when the timer toggle changes state.
        /// Notifies GameManager and shows/hides the timer display.
        /// </summary>
        private void OnTimerToggleChanged(bool isOn)
        {
            gameManager?.SetTimerEnabled(isOn);
            if (isOn)
                ShowTimer();
            else
                HideTimer();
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
                scoreText.text = $"SCORE: {score}";
        }

        /// <summary>Updates the turns-remaining label.</summary>
        public void UpdateTurns(int turns)
        {
            if (turnsText != null)
                turnsText.text = $"TURNS: {turns}";
        }

        /// <summary>Shows a validation error in red.</summary>
        public void ShowError(string message)
        {
            if (errorText != null)
                errorText.text = message;
        }

        /// <summary>Clears the hint display.</summary>
        public void ClearHint()
        {
            if (hintText != null)
                hintText.text = "";
        }

        /// <summary>Clears any displayed error message.</summary>
        public void ClearError()
        {
            if (errorText != null)
                errorText.text = "";
        }

        // ── Game-over panel ───────────────────────────────────────────────────────

        /// <summary>
        /// Shows the game-over overlay with final score and high score,
        /// and disables input so the player cannot submit more words.
        /// </summary>
        public void ShowGameOver(int score, int highScore)
        {
            if (gameOverPanel != null)
                gameOverPanel.SetActive(true);

            if (finalScoreText != null)
                finalScoreText.text = $"SCORE: {score}";

            if (highScoreText != null)
                highScoreText.text = $"HIGH SCORE: {highScore}";

            SetInputInteractable(false);

            Debug.Log($"[UIManager] ShowGameOver — score {score}, highScore {highScore}");
        }

        /// <summary>
        /// Hides the game-over overlay, re-enables input, and returns keyboard
        /// focus to the input field so the player can start a new game immediately.
        /// </summary>
        public void HideGameOver()
        {
            if (gameOverPanel != null)
                gameOverPanel.SetActive(false);

            SetInputInteractable(true);
            inputField?.ActivateInputField();

            Debug.Log("[UIManager] HideGameOver");
        }

        // ── Timer display ─────────────────────────────────────────────────────────

        /// <summary>
        /// Updates the countdown timer label to the ceiling of <paramref name="seconds"/>.
        /// No-ops when timerText is not wired.
        /// </summary>
        public void UpdateTimer(float seconds)
        {
            if (timerText != null)
                timerText.text = $"{Mathf.CeilToInt(seconds)}";
        }

        /// <summary>Makes the timer text visible.</summary>
        public void ShowTimer()
        {
            timerText?.gameObject.SetActive(true);
        }

        /// <summary>Hides the timer text (shown only when timer mode is active).</summary>
        public void HideTimer()
        {
            timerText?.gameObject.SetActive(false);
        }

        // ── Input interactability ─────────────────────────────────────────────────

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
