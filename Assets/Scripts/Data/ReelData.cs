using UnityEngine;

namespace ReelWords.Data
{
    /// <summary>
    /// Stores the fixed character sequence for a single reel.
    /// Runtime spin-state (currentIndex) lives in game-session logic, not here.
    /// </summary>
    [CreateAssetMenu(fileName = "NewReelData", menuName = "ReelWords/Reel Data")]
    public class ReelData : ScriptableObject
    {
        [Tooltip("The fixed sequence of characters on this reel.")]
        public char[] characters;

        /// <summary>Number of characters on this reel (0 if unset).</summary>
        public int Length => characters?.Length ?? 0;
    }
}
