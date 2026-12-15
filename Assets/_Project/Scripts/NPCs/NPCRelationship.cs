using System;
using UnityEngine;

namespace Rush.NPCs
{
    /// <summary>
    /// How this NPC feels about the player, on a 0 to 5 scale like Schedule 1. 0 is the worst, 5 is the best,
    /// and <see cref="NeutralValue"/> is the middle of the bar. New NPCs start there.
    /// Conversation replies can pass a point change into <see cref="Add"/> later; nothing does that yet.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NPC))]
    public class NPCRelationship : MonoBehaviour
    {
        public const float Minimum = 0f;
        public const float Maximum = 5f;
        public const float NeutralValue = 2.5f;

        [SerializeField, Range(Minimum, Maximum)] private float value = NeutralValue;

        public event Action<NPCRelationship> Changed;

        public float Value => value;

        /// <summary>0 at the worst standing, 1 at the best, 0.5 at neutral.</summary>
        public float Normalized => Mathf.InverseLerp(Minimum, Maximum, value);

        public string Standing
        {
            get
            {
                if (value < 1f) return "Hostile";
                if (value < 2f) return "Unfriendly";
                if (value < 3f) return "Neutral";
                if (value < 4.5f) return "Friendly";
                return "Loyal";
            }
        }

        /// <summary>Moves the relationship by <paramref name="points"/>. Negative values lower it. Clamped to 0–5.</summary>
        public void Add(float points)
        {
            if (points == 0f)
                return;
            Set(value + points);
        }

        public void Set(float newValue)
        {
            float clamped = Mathf.Clamp(newValue, Minimum, Maximum);
            if (Mathf.Approximately(clamped, value))
                return;
            value = clamped;
            Changed?.Invoke(this);
        }
    }
}
