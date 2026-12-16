using UnityEngine;

namespace SlotGame.Audio
{
    /// <summary>
    /// Centralized audio playback controller for slot SFX and looping reel spin sound.
    /// Designed to be WebGL-friendly (resumes audio cleanly on first user interaction).
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Audio Sources")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource spinLoopSource;

        [Header("Sound Clips")]
        [SerializeField] private AudioClip buttonClickClip;
        [SerializeField] private AudioClip leverPullClip;
        [SerializeField] private AudioClip reelSpinLoopClip;
        [SerializeField] private AudioClip reelStopClip;
        [SerializeField] private AudioClip winSmallClip;
        [SerializeField] private AudioClip winJackpotClip;
        [SerializeField] private AudioClip bonusTriggerClip;
        [SerializeField] private AudioClip noCreditsClip;

        private const string MutePrefKey = "SlotGame_Muted";
        public bool IsMuted { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            EnsureSources();
            IsMuted = PlayerPrefs.GetInt(MutePrefKey, 0) == 1;
            ApplyMuteState();
        }

        private void EnsureSources()
        {
            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
            }

            if (spinLoopSource == null)
            {
                spinLoopSource = gameObject.AddComponent<AudioSource>();
                spinLoopSource.playOnAwake = false;
                spinLoopSource.loop = true;
                spinLoopSource.volume = 0.45f;
            }
        }

        public void SetClips(
            AudioClip click,
            AudioClip lever,
            AudioClip spinLoop,
            AudioClip reelStop,
            AudioClip winSmall,
            AudioClip winJackpot,
            AudioClip bonus,
            AudioClip noCredits)
        {
            buttonClickClip = click;
            leverPullClip = lever;
            reelSpinLoopClip = spinLoop;
            reelStopClip = reelStop;
            winSmallClip = winSmall;
            winJackpotClip = winJackpot;
            bonusTriggerClip = bonus;
            noCreditsClip = noCredits;
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            PlayerPrefs.SetInt(MutePrefKey, IsMuted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyMuteState();
        }

        private void ApplyMuteState()
        {
            if (sfxSource != null) sfxSource.mute = IsMuted;
            if (spinLoopSource != null) spinLoopSource.mute = IsMuted;
        }

        public void PlayButtonClick() => PlayOneShot(buttonClickClip, 0.7f);
        public void PlayLeverPull() => PlayOneShot(leverPullClip, 0.85f);
        public void PlayReelStop(int reelIndex)
        {
            if (sfxSource == null || reelStopClip == null || IsMuted) return;
            // Slightly ascending pitch across reels 0 -> 1 -> 2 for satisfying cadence.
            sfxSource.pitch = 0.94f + reelIndex * 0.06f;
            sfxSource.PlayOneShot(reelStopClip, 0.85f);
        }

        public void PlayWin(bool isJackpotOrBig)
        {
            AudioClip clip = isJackpotOrBig ? winJackpotClip : winSmallClip;
            PlayOneShot(clip, 0.95f);
        }

        public void PlayBonusTrigger() => PlayOneShot(bonusTriggerClip, 0.9f);
        public void PlayNoCredits() => PlayOneShot(noCreditsClip, 0.8f);

        public void StartSpinLoop()
        {
            if (spinLoopSource == null || reelSpinLoopClip == null) return;
            spinLoopSource.clip = reelSpinLoopClip;
            spinLoopSource.pitch = 1.0f;
            if (!spinLoopSource.isPlaying)
            {
                spinLoopSource.Play();
            }
        }

        public void SetSpinLoopSuspense(bool suspense)
        {
            if (spinLoopSource != null && spinLoopSource.isPlaying)
            {
                spinLoopSource.pitch = suspense ? 1.18f : 1.0f;
            }
        }

        public void StopSpinLoop()
        {
            if (spinLoopSource != null && spinLoopSource.isPlaying)
            {
                spinLoopSource.Stop();
            }
        }

        private void PlayOneShot(AudioClip clip, float volume)
        {
            if (sfxSource == null || clip == null || IsMuted) return;
            sfxSource.pitch = 1.0f;
            sfxSource.PlayOneShot(clip, volume);
        }
    }
}
