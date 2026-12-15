using UnityEngine;

namespace Rush.Player
{
    /// <summary>
    /// Overrides footstep sounds for this collider and its children, e.g. metal walkways or gravel.
    /// Surfaces without one use the player's default sound set.
    /// </summary>
    [DisallowMultipleComponent]
    public class FootstepSurface : MonoBehaviour
    {
        [SerializeField] private FootstepSoundSet sounds;

        public FootstepSoundSet Sounds => sounds;
    }
}
