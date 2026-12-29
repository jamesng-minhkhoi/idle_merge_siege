using System;
using System.Collections.Generic;
using UnityEngine;

namespace IMS.View
{
    public enum MusicTrack
    {
        None = 0,
        Hub = 1,   // M01
        Field = 2, // M02
        Siege = 3  // M03
    }

    public enum SfxCue
    {
        S01_Drop = 0,
        S02_Merge = 1,
        S03_Refused = 2,
        S04_Hit = 3,
        S05_Seal = 4,
        S06_SealOpen = 5,
        S07_Coins = 6,
        S08_Unlock = 7,
        S09_Press = 8,
        S10_Recruit = 9,
        S11_SquadOut = 10,
        S12_ClothOpen = 11,
        S13_Strap = 12,
        S14_Star = 13
    }

    public sealed class AudioService : MonoBehaviour
    {
        public const int SfxPoolSize = 12;
        public const float CrossfadeSeconds = 0.40f;
        private const float DuckFactor4Db = 0.6309573f; // 10^(-4/20)

        private struct CueSpec
        {
            public string[] ResourcePaths;
            public int MaxConcurrent;
            public float MinGapSeconds;
            public float VolumeScale;
        }

        private sealed class CueRuntime
        {
            public AudioClip[] Clips;
            public int MaxConcurrent;
            public float MinGapSeconds;
            public float VolumeScale;
            public float LastPlayTime;
            public int LastVariant;
        }

        private sealed class SfxSlot
        {
            public AudioSource Source;
            public int CueIndex;
            public float EndTime;
        }

        private static AudioService _instance;
        public static AudioService Instance { get { return _instance; } }

        private SettingsStore _settings;
        private float _masterVolume = 1.0f;
        private float _musicVolume = 0.55f;
        private float _sfxVolume = 0.85f;

        private AudioSource _musicA;
        private AudioSource _musicB;
        private AudioSource _stingSource;
        private bool _usingA = true;
        private float _fadeTimer = CrossfadeSeconds;
        private float _stingRemaining;
        private float _duckLevel = 1f;
        private bool _hasFocus = true;
        private bool _isPaused;
        private MusicTrack _currentTrack = MusicTrack.None;

        private AudioClip _hubClip;
        private AudioClip _fieldClip;
        private AudioClip _siegeClip;
        private AudioClip _winStingClip;
        private AudioClip _lossStingClip;

        private readonly SfxSlot[] _sfxPool = new SfxSlot[SfxPoolSize];
        private readonly CueRuntime[] _cues = new CueRuntime[14];
        private bool _initialized;

        public MusicTrack CurrentTrack { get { return _currentTrack; } }
        public float MasterVolume { get { return _masterVolume; } set { _masterVolume = Mathf.Clamp01(value); UpdateMusicVolumes(); } }
        public float MusicVolume { get { return _musicVolume; } set { _musicVolume = Mathf.Clamp01(value); UpdateMusicVolumes(); } }
        public float SfxVolume { get { return _sfxVolume; } set { _sfxVolume = Mathf.Clamp01(value); } }

        private static readonly CueSpec[] Specs = new CueSpec[]
        {
            new CueSpec { ResourcePaths = new[] { "Audio/S01_drop_1", "Audio/S01_drop_2", "Audio/S01_drop_3", "Audio/S01_drop_4" }, MaxConcurrent = 4, MinGapSeconds = 0.10f, VolumeScale = 0.90f },
            new CueSpec { ResourcePaths = new[] { "Audio/S02_merge_1", "Audio/S02_merge_2", "Audio/S02_merge_3", "Audio/S02_merge_4" }, MaxConcurrent = 4, MinGapSeconds = 0.10f, VolumeScale = 1.00f },
            new CueSpec { ResourcePaths = new[] { "Audio/S03_refused_1", "Audio/S03_refused_2" }, MaxConcurrent = 4, MinGapSeconds = 0.10f, VolumeScale = 0.80f },
            new CueSpec { ResourcePaths = new[] { "Audio/S04_hit_1", "Audio/S04_hit_2", "Audio/S04_hit_3", "Audio/S04_hit_4", "Audio/S04_hit_5" }, MaxConcurrent = 4, MinGapSeconds = 0.08f, VolumeScale = 0.85f },
            new CueSpec { ResourcePaths = new[] { "Audio/S05_seal_1", "Audio/S05_seal_2", "Audio/S05_seal_3", "Audio/S05_seal_4" }, MaxConcurrent = 4, MinGapSeconds = 0.10f, VolumeScale = 0.85f },
            new CueSpec { ResourcePaths = new[] { "Audio/S06_seal_open_1" }, MaxConcurrent = 4, MinGapSeconds = 0.10f, VolumeScale = 1.00f },
            new CueSpec { ResourcePaths = new[] { "Audio/S07_coins_1", "Audio/S07_coins_2", "Audio/S07_coins_3", "Audio/S07_coins_4" }, MaxConcurrent = 4, MinGapSeconds = 0.10f, VolumeScale = 0.90f },
            new CueSpec { ResourcePaths = new[] { "Audio/S08_unlock_1" }, MaxConcurrent = 4, MinGapSeconds = 0.10f, VolumeScale = 0.95f },
            new CueSpec { ResourcePaths = new[] { "Audio/S09_press_1", "Audio/S09_press_2", "Audio/S09_press_3", "Audio/S09_press_4" }, MaxConcurrent = 4, MinGapSeconds = 0.06f, VolumeScale = 0.70f },
            new CueSpec { ResourcePaths = new[] { "Audio/S10_recruit_1", "Audio/S10_recruit_2" }, MaxConcurrent = 4, MinGapSeconds = 0.10f, VolumeScale = 0.90f },
            new CueSpec { ResourcePaths = new[] { "Audio/S11_squad_out_1", "Audio/S11_squad_out_2" }, MaxConcurrent = 4, MinGapSeconds = 0.10f, VolumeScale = 0.85f },
            new CueSpec { ResourcePaths = new[] { "Audio/S12_cloth_open_1", "Audio/S12_cloth_open_2" }, MaxConcurrent = 4, MinGapSeconds = 0.10f, VolumeScale = 0.75f },
            new CueSpec { ResourcePaths = new[] { "Audio/S13_strap_1", "Audio/S13_strap_2" }, MaxConcurrent = 4, MinGapSeconds = 0.08f, VolumeScale = 0.75f },
            new CueSpec { ResourcePaths = new[] { "Audio/S14_star_1", "Audio/S14_star_2", "Audio/S14_star_3" }, MaxConcurrent = 4, MinGapSeconds = 0.08f, VolumeScale = 0.95f }
        };

        public static string[] AllRequiredResourcePaths()
        {
            var list = new List<string>
            {
                "Audio/M01_hub",
                "Audio/M02_field",
                "Audio/M03_siege",
                "Audio/M04_win",
                "Audio/M05_loss"
            };
            for (int i = 0; i < Specs.Length; i++)
            {
                list.AddRange(Specs[i].ResourcePaths);
            }
            return list.ToArray();
        }

        public void Initialize(SettingsStore settings)
        {
            _settings = settings;
            if (_initialized)
            {
                ApplySettings();
                return;
            }
            _initialized = true;
            _instance = this;

            _musicA = CreateSource("MusicA", loop: true);
            _musicB = CreateSource("MusicB", loop: true);
            _stingSource = CreateSource("MusicSting", loop: false);

            for (int i = 0; i < SfxPoolSize; i++)
            {
                _sfxPool[i] = new SfxSlot
                {
                    Source = CreateSource("Sfx_" + i, loop: false),
                    CueIndex = -1,
                    EndTime = -1f
                };
            }

            _hubClip = Resources.Load<AudioClip>("Audio/M01_hub");
            _fieldClip = Resources.Load<AudioClip>("Audio/M02_field");
            _siegeClip = Resources.Load<AudioClip>("Audio/M03_siege");
            _winStingClip = Resources.Load<AudioClip>("Audio/M04_win");
            _lossStingClip = Resources.Load<AudioClip>("Audio/M05_loss");

            for (int i = 0; i < Specs.Length; i++)
            {
                CueSpec spec = Specs[i];
                var clips = new AudioClip[spec.ResourcePaths.Length];
                for (int j = 0; j < spec.ResourcePaths.Length; j++)
                {
                    clips[j] = Resources.Load<AudioClip>(spec.ResourcePaths[j]);
                }
                _cues[i] = new CueRuntime
                {
                    Clips = clips,
                    MaxConcurrent = spec.MaxConcurrent,
                    MinGapSeconds = spec.MinGapSeconds,
                    VolumeScale = spec.VolumeScale,
                    LastPlayTime = -10f,
                    LastVariant = -1
                };
            }

            ApplySettings();
        }

        public bool HasAllRequiredClips(out string missing)
        {
            if (!_initialized)
            {
                Initialize(_settings);
            }
            if (_hubClip == null) { missing = "Audio/M01_hub"; return false; }
            if (_fieldClip == null) { missing = "Audio/M02_field"; return false; }
            if (_siegeClip == null) { missing = "Audio/M03_siege"; return false; }
            if (_winStingClip == null) { missing = "Audio/M04_win"; return false; }
            if (_lossStingClip == null) { missing = "Audio/M05_loss"; return false; }

            for (int i = 0; i < Specs.Length; i++)
            {
                for (int j = 0; j < Specs[i].ResourcePaths.Length; j++)
                {
                    if (_cues[i] == null || _cues[i].Clips == null || _cues[i].Clips[j] == null)
                    {
                        missing = Specs[i].ResourcePaths[j];
                        return false;
                    }
                }
            }
            missing = null;
            return true;
        }

        public void ApplySettings()
        {
            bool musicOn = _settings == null || _settings.MusicOn;
            bool soundOn = _settings == null || _settings.SoundOn;

            if (!musicOn)
            {
                if (_musicA != null) _musicA.volume = 0f;
                if (_musicB != null) _musicB.volume = 0f;
                if (_stingSource != null) _stingSource.volume = 0f;
            }
            if (!soundOn)
            {
                for (int i = 0; i < SfxPoolSize; i++)
                {
                    if (_sfxPool[i] != null && _sfxPool[i].Source != null)
                    {
                        _sfxPool[i].Source.Stop();
                    }
                }
            }
            UpdateMusicVolumes();
        }

        public void SetMusicTrack(MusicTrack track)
        {
            if (!_initialized || track == _currentTrack)
            {
                return;
            }
            _currentTrack = track;

            AudioClip nextClip = GetTrackClip(track);
            if (nextClip == null)
            {
                return;
            }

            AudioSource incoming = _usingA ? _musicB : _musicA;
            _usingA = !_usingA;
            _fadeTimer = 0f;

            incoming.clip = nextClip;
            incoming.volume = 0f;
            if (_hasFocus && !_isPaused)
            {
                incoming.Play();
            }
        }

        public void PlayWinSting()
        {
            PlaySting(_winStingClip);
        }

        public void PlayLossSting()
        {
            PlaySting(_lossStingClip);
        }

        private void PlaySting(AudioClip clip)
        {
            if (!_initialized || clip == null || !_hasFocus || _isPaused)
            {
                return;
            }
            if (_settings != null && !_settings.MusicOn)
            {
                return;
            }
            _stingSource.clip = clip;
            _stingSource.pitch = 1f;
            _stingSource.volume = _masterVolume * _musicVolume;
            _stingSource.Play();
            _stingRemaining = clip.length;
        }

        public void PlaySfx(SfxCue cue, int forcedVariant = -1)
        {
            if (!_initialized || !_hasFocus || _isPaused)
            {
                return;
            }
            if (_settings != null && !_settings.SoundOn)
            {
                return;
            }

            int idx = (int)cue;
            if (idx < 0 || idx >= _cues.Length)
            {
                return;
            }
            CueRuntime rt = _cues[idx];
            if (rt == null || rt.Clips == null || rt.Clips.Length == 0)
            {
                return;
            }

            float now = Time.unscaledTime;
            if (now - rt.LastPlayTime < rt.MinGapSeconds)
            {
                return;
            }

            // Enforce per-cue concurrency limit.
            int activeForCue = 0;
            SfxSlot freeSlot = null;
            for (int i = 0; i < SfxPoolSize; i++)
            {
                SfxSlot slot = _sfxPool[i];
                if (slot.Source.isPlaying && now < slot.EndTime)
                {
                    if (slot.CueIndex == idx)
                    {
                        activeForCue++;
                    }
                }
                else if (freeSlot == null)
                {
                    freeSlot = slot;
                }
            }

            if (activeForCue >= rt.MaxConcurrent || freeSlot == null)
            {
                return;
            }

            int variant = PickVariant(rt, forcedVariant);
            if (variant < 0 || rt.Clips[variant] == null)
            {
                return;
            }

            AudioClip clip = rt.Clips[variant];
            float pitch = forcedVariant >= 0 ? 1f : UnityEngine.Random.Range(0.97f, 1.03f);
            freeSlot.CueIndex = idx;
            freeSlot.EndTime = now + (clip.length / Mathf.Max(0.5f, pitch));
            freeSlot.Source.clip = clip;
            freeSlot.Source.pitch = pitch;
            freeSlot.Source.volume = _masterVolume * _sfxVolume * rt.VolumeScale;
            freeSlot.Source.Play();

            rt.LastPlayTime = now;
            rt.LastVariant = variant;
        }

        private static int PickVariant(CueRuntime rt, int forcedVariant)
        {
            int count = rt.Clips.Length;
            if (count == 0)
            {
                return -1;
            }
            if (forcedVariant >= 0)
            {
                return Mathf.Clamp(forcedVariant, 0, count - 1);
            }
            if (count == 1)
            {
                return 0;
            }
            int pick = UnityEngine.Random.Range(0, count);
            if (pick == rt.LastVariant)
            {
                pick = (pick + 1 + UnityEngine.Random.Range(0, count - 1)) % count;
            }
            return pick;
        }

        private AudioClip GetTrackClip(MusicTrack track)
        {
            switch (track)
            {
                case MusicTrack.Hub: return _hubClip;
                case MusicTrack.Field: return _fieldClip;
                case MusicTrack.Siege: return _siegeClip;
                default: return null;
            }
        }

        private AudioSource CreateSource(string name, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            AudioSource src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;
            src.dopplerLevel = 0f;
            src.volume = 0f;
            return src;
        }

        private void Update()
        {
            if (!_initialized)
            {
                return;
            }
            float dt = Time.unscaledDeltaTime;

            if (_fadeTimer < CrossfadeSeconds)
            {
                _fadeTimer = Mathf.Min(CrossfadeSeconds, _fadeTimer + dt);
                if (_fadeTimer >= CrossfadeSeconds)
                {
                    AudioSource outgoing = _usingA ? _musicB : _musicA;
                    if (outgoing != null && outgoing.isPlaying)
                    {
                        outgoing.Stop();
                    }
                }
            }

            if (_stingRemaining > 0f)
            {
                _stingRemaining -= dt;
                if (_stingRemaining <= 0f)
                {
                    _stingRemaining = 0f;
                }
            }

            float targetDuck = _stingRemaining > 0f ? DuckFactor4Db : 1f;
            _duckLevel = Mathf.MoveTowards(_duckLevel, targetDuck, dt * 6f);
            UpdateMusicVolumes();
        }

        private void UpdateMusicVolumes()
        {
            if (!_initialized)
            {
                return;
            }
            bool musicOn = _settings == null || _settings.MusicOn;
            float baseVol = (musicOn && _hasFocus && !_isPaused) ? (_masterVolume * _musicVolume * _duckLevel) : 0f;
            float t = CrossfadeSeconds > 0f ? Mathf.Clamp01(_fadeTimer / CrossfadeSeconds) : 1f;

            AudioSource incoming = _usingA ? _musicA : _musicB;
            AudioSource outgoing = _usingA ? _musicB : _musicA;

            if (incoming != null) incoming.volume = baseVol * t;
            if (outgoing != null) outgoing.volume = baseVol * (1f - t);
            if (_stingSource != null && (!musicOn || !_hasFocus || _isPaused))
            {
                _stingSource.volume = 0f;
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            _hasFocus = hasFocus;
            SyncPlaybackForLifecycle();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            _isPaused = pauseStatus;
            SyncPlaybackForLifecycle();
        }

        private void SyncPlaybackForLifecycle()
        {
            if (!_initialized)
            {
                return;
            }
            bool shouldPlay = _hasFocus && !_isPaused;
            if (!shouldPlay)
            {
                if (_musicA != null && _musicA.isPlaying) _musicA.Pause();
                if (_musicB != null && _musicB.isPlaying) _musicB.Pause();
                if (_stingSource != null && _stingSource.isPlaying) _stingSource.Pause();
            }
            else
            {
                AudioSource active = _usingA ? _musicA : _musicB;
                if (active != null && active.clip != null && !active.isPlaying)
                {
                    active.UnPause();
                    if (!active.isPlaying) active.Play();
                }
                UpdateMusicVolumes();
            }
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }
    }
}
