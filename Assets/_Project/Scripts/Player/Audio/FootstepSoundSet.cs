using UnityEngine;

namespace Rush.Player
{
    /// <summary>Clips and variation settings for one kind of surface.</summary>
    [CreateAssetMenu(fileName = "FootstepSoundSet", menuName = "RUSH/Audio/Footstep Sound Set")]
    public class FootstepSoundSet : ScriptableObject
    {
        [SerializeField] private AudioClip[] footsteps = new AudioClip[0];
        [SerializeField] private AudioClip[] jumps = new AudioClip[0];
        [SerializeField] private AudioClip[] landings = new AudioClip[0];

        [Header("Variation")]
        [SerializeField, Range(0f, 1f)] private float volume = 1f;
        [SerializeField, Range(0f, 0.5f)] private float volumeVariation = 0.1f;
        [SerializeField] private Vector2 pitchRange = new Vector2(0.92f, 1.08f);

        public AudioClip[] Footsteps => footsteps;
        public AudioClip[] Jumps => jumps;
        public AudioClip[] Landings => landings;

        public float RandomVolume() => volume * (1f - Random.Range(0f, volumeVariation));
        public float RandomPitch() => Random.Range(pitchRange.x, pitchRange.y);

        /// <summary>Picks a random clip, avoiding an immediate repeat of <paramref name="lastIndex"/>.</summary>
        public static AudioClip Pick(AudioClip[] clips, ref int lastIndex)
        {
            if (clips == null || clips.Length == 0)
                return null;
            if (clips.Length == 1)
            {
                lastIndex = 0;
                return clips[0];
            }

            int index;
            if (lastIndex < 0 || lastIndex >= clips.Length)
            {
                index = Random.Range(0, clips.Length);
            }
            else
            {
                index = Random.Range(0, clips.Length - 1);
                if (index >= lastIndex)
                    index++;
            }
            lastIndex = index;
            return clips[index];
        }

        private void OnValidate()
        {
            if (pitchRange.y < pitchRange.x)
                pitchRange.y = pitchRange.x;
        }
    }
}
