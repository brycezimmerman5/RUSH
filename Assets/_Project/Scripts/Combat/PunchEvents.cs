using UnityEngine;

namespace Rush.Combat
{
    /// <summary>
    /// Receives animation events on the StrongMan body and forwards them to <see cref="PlayerMelee"/>.
    /// The Animator and this component have to be on the same object for Unity to call the events.
    /// </summary>
    [DisallowMultipleComponent]
    public class PunchEvents : MonoBehaviour
    {
        [SerializeField] private PlayerMelee melee;

        public void OnPunchHit()
        {
            if (melee != null)
                melee.OnPunchHit();
        }

        public void OnPunchFinished()
        {
            if (melee != null)
                melee.OnPunchFinished();
        }
    }
}
