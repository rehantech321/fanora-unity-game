using UnityEngine;

namespace PenaltyShootout
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        public AudioSource ambienceSource;
        public AudioSource sfxSource;

        public AudioClip crowdAmbience;
        public AudioClip crowdCheer;
        public AudioClip crowdGroan;
        public AudioClip kickSound;
        public AudioClip ballBounce;
        public AudioClip postHit;
        public AudioClip netRustle;
        public AudioClip goalkeeperDive;
        public AudioClip uiClick;
        public AudioClip whistle;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            if (ambienceSource != null && crowdAmbience != null)
            {
                ambienceSource.clip = crowdAmbience;
                ambienceSource.loop = true;
                ambienceSource.Play();
            }
        }

        public void SetVolumes(float master, float sfx)
        {
            if (ambienceSource != null) ambienceSource.volume = master;
            if (sfxSource != null) sfxSource.volume = master * sfx;
        }

        private void PlayOneShot(AudioClip clip)
        {
            if (clip != null && sfxSource != null) sfxSource.PlayOneShot(clip);
        }

        public void PlayKick() => PlayOneShot(kickSound);
        public void PlayBounce() => PlayOneShot(ballBounce);
        public void PlayPostHit() => PlayOneShot(postHit);
        public void PlayNetRustle() => PlayOneShot(netRustle);
        public void PlayGoalkeeperDive() => PlayOneShot(goalkeeperDive);
        public void PlayUIClick() => PlayOneShot(uiClick);
        public void PlayWhistle() => PlayOneShot(whistle);

        public void PlayCrowdReaction(ShotResult result)
        {
            PlayOneShot(result == ShotResult.Goal ? crowdCheer : crowdGroan);
        }
    }
}
