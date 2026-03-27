using System;
using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace ReelWords.UI
{
    /// <summary>
    /// Orchestrates per-reel slot-machine spin animation using DOTween.
    ///
    /// Each reel slot contains two TextMeshProUGUI children stacked vertically
    /// inside a RectMask2D clip window:
    ///   OutgoingLabel — currently visible letter (anchoredPosition Y = 0)
    ///   IncomingLabel — next letter, starts below the window (Y = -slotHeight)
    ///
    /// When <see cref="PlaySpinAnimation"/> is called, each reel whose flag is set
    /// scrolls both labels upward: the outgoing label exits the top of the clip
    /// window while the incoming label scrolls into the center. Reels start with
    /// a small cascade delay for the classic slot-machine feel.
    ///
    /// Observability: logs [ReelAnimator] Spin start reel {i} and
    ///                     [ReelAnimator] All reels done to the Console.
    /// </summary>
    public class ReelAnimator : MonoBehaviour
    {
        // ── Configuration ─────────────────────────────────────────────────────────

        [Tooltip("Height of each reel's clip window in pixels (must match slot RectTransform height).")]
        [SerializeField] private float slotHeight = 80f;

        [Tooltip("Duration of a single reel scroll animation in seconds.")]
        [SerializeField] private float spinDuration = 0.35f;

        [Tooltip("Delay between each successive reel starting its spin (cascade effect).")]
        [SerializeField] private float staggerDelay = 0.08f;

        [Tooltip("Easing applied to the scroll tween.")]
        [SerializeField] private Ease spinEase = Ease.OutCubic;

        // ── Wired fields (set via Inspector or SetupGameUI editor script) ──────────

        [Tooltip("The outgoing (currently-visible) labels, one per reel (6 elements).")]
        [SerializeField] private TextMeshProUGUI[] outgoingLabels;

        [Tooltip("The incoming (next) labels, one per reel (6 elements).")]
        [SerializeField] private TextMeshProUGUI[] incomingLabels;

        [Tooltip("The RectTransform of each reel slot's clip container (6 elements).")]
        [SerializeField] private RectTransform[] slotRects;

        // ── Internal state ────────────────────────────────────────────────────────

        private Coroutine _activeAnimation;

        // ── Public API ────────────────────────────────────────────────────────────

        /// <summary>
        /// Triggers the slot-machine spin animation for any reel whose
        /// <paramref name="reelsToAnimate"/> flag is <c>true</c>.
        ///
        /// <paramref name="oldLetters"/> are the letters currently shown (outgoing).
        /// <paramref name="newLetters"/> are the letters to show after the spin (incoming).
        /// <paramref name="onComplete"/> is invoked once all animated reels have finished.
        /// If no reels are flagged, <paramref name="onComplete"/> is called immediately.
        /// </summary>
        public void PlaySpinAnimation(
            bool[] reelsToAnimate,
            char[] oldLetters,
            char[] newLetters,
            Action onComplete)
        {
            if (_activeAnimation != null)
                StopCoroutine(_activeAnimation);

            _activeAnimation = StartCoroutine(
                SpinCoroutine(reelsToAnimate, oldLetters, newLetters, onComplete));
        }

        // ── Internal coroutine ────────────────────────────────────────────────────

        private IEnumerator SpinCoroutine(
            bool[] reelsToAnimate,
            char[] oldLetters,
            char[] newLetters,
            Action onComplete)
        {
            int reelCount = Mathf.Min(
                outgoingLabels != null ? outgoingLabels.Length : 0,
                incomingLabels != null ? incomingLabels.Length : 0);

            // Count how many reels will actually animate so we know when all are done.
            int activeReels = 0;
            for (int i = 0; i < reelCount; i++)
            {
                if (reelsToAnimate != null && i < reelsToAnimate.Length && reelsToAnimate[i])
                    activeReels++;
            }

            if (activeReels == 0)
            {
                onComplete?.Invoke();
                yield break;
            }

            // Prepare labels and launch tweens with staggered start times.
            int completedReels = 0;
            int staggerIndex = 0;

            for (int i = 0; i < reelCount; i++)
            {
                if (reelsToAnimate == null || i >= reelsToAnimate.Length || !reelsToAnimate[i])
                    continue;

                TextMeshProUGUI outgoing = outgoingLabels != null && i < outgoingLabels.Length
                    ? outgoingLabels[i] : null;
                TextMeshProUGUI incoming = incomingLabels != null && i < incomingLabels.Length
                    ? incomingLabels[i] : null;

                if (outgoing == null || incoming == null)
                {
                    completedReels++;
                    if (completedReels >= activeReels)
                    {
                        Debug.Log("[ReelAnimator] All reels done");
                        onComplete?.Invoke();
                    }
                    staggerIndex++;
                    continue;
                }

                // Set outgoing label to old letter, reset its position to center.
                if (oldLetters != null && i < oldLetters.Length)
                    outgoing.text = oldLetters[i].ToString().ToUpper();

                RectTransform outRT = outgoing.rectTransform;
                RectTransform inRT = incoming.rectTransform;

                outRT.anchoredPosition = new Vector2(outRT.anchoredPosition.x, 0f);

                // Incoming label starts below the clip window.
                if (newLetters != null && i < newLetters.Length)
                    incoming.text = newLetters[i].ToString().ToUpper();

                inRT.anchoredPosition = new Vector2(inRT.anchoredPosition.x, -slotHeight);

                float delay = staggerIndex * staggerDelay;
                int capturedIndex = i;

                Debug.Log($"[ReelAnimator] Spin start reel {i}");

                // Outgoing scrolls UP and exits the clip window.
                Vector2 outTarget = new Vector2(outRT.anchoredPosition.x, slotHeight);
                DOTween.To(
                    () => outRT.anchoredPosition,
                    pos => outRT.anchoredPosition = pos,
                    outTarget,
                    spinDuration)
                    .SetDelay(delay)
                    .SetEase(spinEase);

                // Incoming scrolls UP from below into the center (Y = 0).
                Vector2 inTarget = new Vector2(inRT.anchoredPosition.x, 0f);
                DOTween.To(
                    () => inRT.anchoredPosition,
                    pos => inRT.anchoredPosition = pos,
                    inTarget,
                    spinDuration)
                    .SetDelay(delay)
                    .SetEase(spinEase)
                    .OnComplete(() =>
                    {
                        // After incoming lands, promote it to the outgoing position so
                        // subsequent spins start from a clean state.
                        if (outgoing != null && incoming != null)
                        {
                            outgoing.text = incoming.text;
                            outgoing.rectTransform.anchoredPosition =
                                new Vector2(outgoing.rectTransform.anchoredPosition.x, 0f);
                            incoming.rectTransform.anchoredPosition =
                                new Vector2(incoming.rectTransform.anchoredPosition.x, -slotHeight);
                        }

                        completedReels++;
                        if (completedReels >= activeReels)
                        {
                            Debug.Log("[ReelAnimator] All reels done");
                            onComplete?.Invoke();
                        }
                    });

                staggerIndex++;
            }

            // Yield until onComplete fires (tracked via completedReels counter).
            float timeout = spinDuration + staggerDelay * reelCount + 1f;
            float elapsed = 0f;
            while (completedReels < activeReels && elapsed < timeout)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            _activeAnimation = null;
        }
    }
}
