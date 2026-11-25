using UnityEngine;
using XOPlayable.Ads;
using XOPlayable.Core;
using XOPlayable.Visuals;

namespace XOPlayable.UI
{
    /// <summary>
    /// Manages runtime procedural SFX playback, ambient classical BGM looping, and persistent mute state.
    /// </summary>
    public sealed class XOAudioManager
    {
        private const string KeySoundMuted = "XO_SoundMuted";

        private AudioSource _sfxSource;
        private AudioSource _bgmSource;
        private bool _enableBgm;
        private bool _bgmUnlockedOnWebGL;

        public bool IsMuted
        {
            get => XOStorage.GetInt(KeySoundMuted, 0) == 1;
            set
            {
                XOStorage.SetInt(KeySoundMuted, value ? 1 : 0);
                XOStorage.Save();
                ApplyMuteState();
            }
        }

        /// <summary>Initializes SFX and ambient BGM AudioSources on the host GameObject.</summary>
        public void Initialize(GameObject host, bool enableAmbientBgm)
        {
            _enableBgm = enableAmbientBgm;
            _bgmUnlockedOnWebGL = false;

            _sfxSource = host.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;
            _sfxSource.volume = 1.0f;

            _bgmSource = host.AddComponent<AudioSource>();
            _bgmSource.playOnAwake = false;
            _bgmSource.loop = true;
            _bgmSource.spatialBlend = 0f;
            _bgmSource.volume = 0.58f;

            if (_enableBgm)
            {
                _bgmSource.clip = XOProceduralAssets.GetAmbientBgmLoop();
#if !UNITY_WEBGL || UNITY_EDITOR
                if (!IsMuted) _bgmSource.Play();
#endif
            }

            ApplyMuteState();
        }

        /// <summary>Plays a cached procedural sound effect if audio is not muted.</summary>
        public void PlaySfx(string key)
        {
            XOPlayableAdsBridge.Instance?.UnlockAudioFromUserGesture();
            if (IsMuted || _sfxSource == null) return;
            EnsureBgmPlaying();
            AudioClip clip = XOProceduralAssets.GetSound(key);
            if (clip != null) _sfxSource.PlayOneShot(clip);
        }

        /// <summary>Toggles audio mute and plays a click cue when unmuting.</summary>
        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            if (!IsMuted) PlaySfx("click");
        }

        /// <summary>Called once the Web AudioContext or AudioListener resumes so procedural BGM restarts cleanly.</summary>
        public void OnAudioContextResumed(bool forceRestart = true)
        {
            if (IsMuted || !_enableBgm || _bgmSource == null || _bgmSource.clip == null) return;
            _bgmUnlockedOnWebGL = true;
            if (forceRestart || !_bgmSource.isPlaying)
            {
                _bgmSource.Stop();
                _bgmSource.Play();
            }
        }

        /// <summary>Ensures the BGM loop is actively playing after user interaction on WebGL.</summary>
        public void EnsureBgmPlaying()
        {
            XOPlayableAdsBridge.Instance?.UnlockAudioFromUserGesture();
            if (IsMuted || !_enableBgm || _bgmSource == null || _bgmSource.clip == null) return;

            if (!_bgmUnlockedOnWebGL)
            {
                _bgmUnlockedOnWebGL = true;
                _bgmSource.Stop();
                _bgmSource.Play();
                return;
            }

            if (!_bgmSource.isPlaying)
            {
                _bgmSource.Play();
            }
        }

        /// <summary>Applies the persisted mute flag to SFX and ambient music AudioSources.</summary>
        public void ApplyMuteState()
        {
            bool muted = IsMuted;
            if (_sfxSource != null) _sfxSource.mute = muted;
            if (_bgmSource != null)
            {
                _bgmSource.mute = muted;
                if (!muted && _enableBgm && _bgmSource.clip != null && !_bgmSource.isPlaying)
                {
                    _bgmSource.Play();
                }
            }
        }
    }
}

