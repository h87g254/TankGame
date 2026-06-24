using UnityEngine;

namespace Boomburrow
{
    /// <summary>Scene audio hub for music, one-shot sounds, and volume settings.</summary>
    public sealed class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Mix")]
        [Range(0f, 1f)] public float masterVolume = 0.85f;
        [Range(0f, 1f)] public float musicVolume = 0.45f;
        [Range(0f, 1f)] public float sfxVolume = 0.9f;

        [Header("Optional clip overrides")]
        public AudioClip fireClip;
        public AudioClip explosionClip;
        public AudioClip impactClip;
        public AudioClip clickClip;
        public AudioClip gameOverClip;
        public AudioClip musicClip;

        private AudioSource _sfx;
        private AudioSource _music;
        private AudioClip _fire, _explosion, _impact, _click, _gameOver, _musicLoop;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            masterVolume = PlayerPrefs.GetFloat("bb_master", masterVolume);
            musicVolume = PlayerPrefs.GetFloat("bb_music", musicVolume);
            sfxVolume = PlayerPrefs.GetFloat("bb_sfx", sfxVolume);

            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx.playOnAwake = false;
            _sfx.spatialBlend = 0f;

            _music = gameObject.AddComponent<AudioSource>();
            _music.playOnAwake = false;
            _music.loop = true;
            _music.spatialBlend = 0f;

            _fire = fireClip ? fireClip : ProceduralAudio.CannonFire();
            _explosion = explosionClip ? explosionClip : ProceduralAudio.Explosion();
            _impact = impactClip ? impactClip : ProceduralAudio.Impact();
            _click = clickClip ? clickClip : ProceduralAudio.Click();
            _gameOver = gameOverClip ? gameOverClip : ProceduralAudio.GameOver();
            _musicLoop = musicClip ? musicClip : ProceduralAudio.MusicLoop();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            if (_musicLoop == null) return;
            _music.clip = _musicLoop;
            _music.volume = masterVolume * musicVolume;
            _music.Play();
        }

        /// <summary>Apply and save the current mix.</summary>
        public void ApplyMix()
        {
            if (_music != null) _music.volume = Mathf.Clamp01(masterVolume * musicVolume);
            PlayerPrefs.SetFloat("bb_master", masterVolume);
            PlayerPrefs.SetFloat("bb_music", musicVolume);
            PlayerPrefs.SetFloat("bb_sfx", sfxVolume);
        }

        public void PlayFire() => Play(_fire, 1f, Random.Range(0.94f, 1.06f));
        public void PlayExplosion(float scale) =>
            Play(_explosion, Mathf.Clamp01(0.6f + scale * 0.1f), Mathf.Clamp(1.15f - scale * 0.06f, 0.7f, 1.2f));
        public void PlayImpact() => Play(_impact, 0.8f, 1f);
        public void PlayClick() => Play(_click, 0.7f, 1f);
        public void PlayGameOver() => Play(_gameOver, 0.95f, 1f);

        private void Play(AudioClip clip, float volume, float pitch)
        {
            if (clip == null || _sfx == null) return;
            _sfx.pitch = pitch;
            _sfx.PlayOneShot(clip, Mathf.Clamp01(volume * sfxVolume * masterVolume));
        }
    }
}
