using System.Collections.Generic;
using UnityEngine;

namespace MidnightScratch
{
    public class AudioManager : MonoBehaviour
    {
        private AudioSource _bgmSource;
        private AudioSource _sfxSource;
        private AudioSource _scratchLoopSource;
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private SettingsManager _settings;
        private string _currentBgm = "";
        private float _scratchTargetVol = 0f;

        /// <summary>Trailer recorder: when set, every sound is logged as CSV against <see cref="RecFrame"/>.</summary>
        public static System.Text.StringBuilder RecLog;
        public static int RecFrame;
        static void Log(string kind, string key, float vol, float pitch)
        {
            RecLog?.Append(kind).Append(',').Append(RecFrame).Append(',').Append(key).Append(',')
                .Append(vol.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)).Append(',')
                .Append(pitch.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)).Append('\n');
        }

        public void Init(SettingsManager settings)
        {
            _settings = settings;
            _bgmSource = gameObject.AddComponent<AudioSource>();
            _bgmSource.loop = true;
            _bgmSource.playOnAwake = false;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.loop = false;
            _sfxSource.playOnAwake = false;

            _scratchLoopSource = gameObject.AddComponent<AudioSource>();
            _scratchLoopSource.loop = true;
            _scratchLoopSource.playOnAwake = false;
            _scratchLoopSource.volume = 0f;

            PreloadClips();
            if (_settings != null)
                _settings.OnSettingsChanged += RefreshVolumes;
            RefreshVolumes();
            PlayBgm("bgm_station_chill");
        }

        private void PreloadClips()
        {
            var all = Resources.LoadAll<AudioClip>("Audio");
            foreach (var c in all)
            {
                if (c != null) _clips[c.name] = c;
            }
            if (_clips.TryGetValue("sfx_scratch_loop", out var sc))
            {
                _scratchLoopSource.clip = sc;
                _scratchLoopSource.Play();
            }
        }

        private void RefreshVolumes()
        {
            if (_settings == null) return;
            if (_bgmSource != null) _bgmSource.volume = _settings.EffectiveMusicVolume * 0.65f;
        }

        public void PlayBgm(string clipName)
        {
            if (_currentBgm == clipName) return;
            if (_clips.TryGetValue(clipName, out var clip) && _bgmSource != null)
            {
                _currentBgm = clipName;
                _bgmSource.clip = clip;
                _bgmSource.volume = _settings != null ? _settings.EffectiveMusicVolume * 0.65f : 0.5f;
                _bgmSource.Play();
                Log("bgm", clipName, _bgmSource.volume, 1f);
            }
        }

        public void UpdateBgmForAct(int act)
        {
            PlayBgm(act >= 4 ? "bgm_highroller" : "bgm_station_chill");
        }

        public void PlaySfx(string clipName, float volumeScale = 1f, float pitchJitter = 0.06f)
        {
            if (_sfxSource == null || !_clips.TryGetValue(clipName, out var clip)) return;
            float vol = (_settings != null ? _settings.EffectiveSfxVolume : 0.8f) * volumeScale;
            if (vol <= 0.001f) return;
            _sfxSource.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            _sfxSource.PlayOneShot(clip, vol);
            Log("sfx", clipName, vol, _sfxSource.pitch);
        }

        /// <summary>One-shot at an exact pitch (for rising runs like coin counters).</summary>
        public void PlaySfxPitched(string key, float volumeScale, float pitch)
        {
            if (_sfxSource == null || !_clips.TryGetValue(key, out var clip)) return;
            float vol = (_settings != null ? _settings.EffectiveSfxVolume : 0.8f) * volumeScale;
            if (vol <= 0.001f) return;
            // PlayOneShot uses the source pitch; use a dedicated source so we don't disturb other SFX
            if (_pitchedSource == null)
            {
                _pitchedSource = gameObject.AddComponent<AudioSource>();
                _pitchedSource.playOnAwake = false;
            }
            _pitchedSource.pitch = pitch;
            _pitchedSource.PlayOneShot(clip, vol);
            Log("sfx", key, vol, pitch);
        }
        private AudioSource _pitchedSource;

        public void PlayVoiceBlip(string portraitKey)
        {
            string key = portraitKey switch
            {
                "sal" => "sfx_blip_sal",
                "player" => "sfx_blip_player",
                "brenda" => "sfx_blip_brenda",
                "vinnie" => "sfx_blip_vinnie",
                "sterling" => "sfx_blip_sterling",
                "coyote" => "sfx_blip_coyote",
                _ => "sfx_blip_sal"
            };
            if (_sfxSource == null || !_clips.TryGetValue(key, out var clip)) return;
            float vol = (_settings != null ? _settings.EffectiveDialogueVolume : 0.7f) * 0.65f;
            if (vol <= 0.001f) return;
            _sfxSource.pitch = 1f + Random.Range(-0.08f, 0.08f);
            _sfxSource.PlayOneShot(clip, vol);
            Log("sfx", key, vol, _sfxSource.pitch);
        }

        public void SetScratchActivity(float intensity01)
        {
            _scratchTargetVol = Mathf.Clamp01(intensity01);
        }

        private void Update()
        {
            if (_scratchLoopSource != null)
            {
                float maxVol = (_settings != null ? _settings.EffectiveSfxVolume : 0.8f) * 0.55f;
                float target = _scratchTargetVol * maxVol;
                _scratchLoopSource.volume = Mathf.MoveTowards(_scratchLoopSource.volume, target, Time.unscaledDeltaTime * 8f);
                _scratchLoopSource.pitch = 0.92f + _scratchTargetVol * 0.25f;
                if (RecLog != null && _scratchLoopSource.volume > 0.002f) Log("scr", "loop", _scratchLoopSource.volume, _scratchLoopSource.pitch);
            }
            _scratchTargetVol = Mathf.MoveTowards(_scratchTargetVol, 0f, Time.unscaledDeltaTime * 6f);
        }
    }
}
